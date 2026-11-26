using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Steamworks;
using UnityEngine;

namespace TagOfChaos.Networking
{
    // Steam 위의 감싸는 층(§115.4.11). Steam 타입(CSteamID·콜백·IntPtr 메시지)은 이 파일 밖으로 나가지 않는다.
    // - 방 = Steam 로비(SteamMatchmaking). 로비 주인 = 방장. 로비 데이터에는 작고 드물게 바뀌는 값만(방 이름·net·proto·자리 번호표).
    // - 메시지 = SteamNetworkingMessages(연결 없이 Steam ID로 보내기, Valve 중계 — IP 노출 없음). 보낸 사람은 Steam이 인증한 ID.
    // - 시계 = HostClock(방장 기준), 공유 상태 = ReplicatedState(방장 복제, 기본값) — 서버가 없으므로.
    // - 정수 번호(PlayerSlot): SteamID는 64비트라 상태(int 칸)에 넣지 않는다. 방장이 들어온 순서대로 1, 2, 3…을 나눠 로비 데이터 "net.slots"에 적는다.
    public sealed class SteamBackend : NetBackendBase
    {
        public const uint AppId = 480;              // 개발용 Spacewar. 출시 때 실제 앱 ID로 바꾼다(steam_appid.txt도 같이)
        public const string SlotsKey = "net.slots"; // "steamid=slot;…"
        public const string NameKey = "name";
        private const int MaxMessagesPerPoll = 64;

        private readonly HostClock clock;
        private readonly IntPtr[] inbox = new IntPtr[MaxMessagesPerPoll];
        private readonly List<PlayerId> players = new List<PlayerId>();
        private readonly List<RoomListing> listings = new List<RoomListing>();
        private readonly Dictionary<ulong, int> slotOf = new Dictionary<ulong, int>();
        private readonly Dictionary<int, ulong> idOf = new Dictionary<int, ulong>();
        private readonly bool initialized;
        private CSteamID lobby = CSteamID.Nil;
        private PlayerId lastHost;
        private bool playersDirty = true;
        private string lastSlotsText;
        private RoomSpec pendingSpec;
        private NetProps pendingInitialState;

        // 콜백은 필드로 붙잡아 둔다(가비지 수집되면 더 이상 오지 않는다)
        private readonly Callback<LobbyEnter_t> onLobbyEnter;
        private readonly Callback<LobbyChatUpdate_t> onLobbyChat;
        private readonly Callback<LobbyDataUpdate_t> onLobbyData;
        private readonly Callback<SteamNetworkingMessagesSessionRequest_t> onSessionRequest;
        private readonly CallResult<LobbyCreated_t> onLobbyCreated;
        private readonly CallResult<LobbyMatchList_t> onLobbyList;
        private bool quickJoinPending;

        public SteamBackend()
        {
            if (!SteamAPI.Init()) throw new InvalidOperationException("[Net] Steam is not running or the app ID is not set (steam_appid.txt).");
            initialized = true;
            SteamNetworkingUtils.InitRelayNetworkAccess(); // Valve 중계를 미리 준비해 첫 메시지 지연을 줄인다
            clock = new HostClock(this);
            onLobbyEnter = Callback<LobbyEnter_t>.Create(OnLobbyEnter);
            onLobbyChat = Callback<LobbyChatUpdate_t>.Create(OnLobbyChatUpdate);
            onLobbyData = Callback<LobbyDataUpdate_t>.Create(OnLobbyDataUpdate);
            onSessionRequest = Callback<SteamNetworkingMessagesSessionRequest_t>.Create(OnSessionRequest);
            onLobbyCreated = CallResult<LobbyCreated_t>.Create(OnLobbyCreated);
            onLobbyList = CallResult<LobbyMatchList_t>.Create(OnLobbyList);
        }

        public override string Name => NetModes.Steam;

        // ---------------- 세션 ----------------
        public override bool InRoom => lobby.IsValid();
        public override PlayerId Local => initialized ? new PlayerId(SteamUser.GetSteamID().m_SteamID) : PlayerId.None;
        public override PlayerId Host => InRoom ? new PlayerId(SteamMatchmaking.GetLobbyOwner(lobby).m_SteamID) : PlayerId.None;
        public override NetCapabilities Capabilities => NetCapabilities.FriendInvite;

        public override IReadOnlyList<PlayerId> Players
        {
            get
            {
                if (playersDirty) RebuildPlayers();
                return players;
            }
        }

        public override bool RequestHostTransfer(PlayerId to) =>
            IsHost && to.IsValid && SteamMatchmaking.SetLobbyOwner(lobby, new CSteamID(to.Raw));

        public override int ToSlot(PlayerId player) => player.IsValid && slotOf.TryGetValue(player.Raw, out int slot) ? slot : 0;
        public override PlayerId FromSlot(int slot) => idOf.TryGetValue(slot, out ulong id) ? new PlayerId(id) : PlayerId.None;

        private void RebuildPlayers()
        {
            players.Clear();
            if (InRoom)
            {
                int n = SteamMatchmaking.GetNumLobbyMembers(lobby);
                for (int i = 0; i < n; i++) players.Add(new PlayerId(SteamMatchmaking.GetLobbyMemberByIndex(lobby, i).m_SteamID));
            }
            playersDirty = false;
        }

        private bool IsMember(ulong steamId)
        {
            IReadOnlyList<PlayerId> list = Players;
            for (int i = 0; i < list.Count; i++)
                if (list[i].Raw == steamId) return true;
            return false;
        }

        // ---------------- 자리 번호표(방장이 나눠 주고 로비 데이터에 적는다) ----------------
        private void AssignSlots()
        {
            if (!IsHost) return;
            bool changed = false;
            int nextSlot = 1;
            foreach (int used in idOf.Keys) nextSlot = Math.Max(nextSlot, used + 1);
            IReadOnlyList<PlayerId> list = Players;
            for (int i = 0; i < list.Count; i++)
            {
                if (slotOf.ContainsKey(list[i].Raw)) continue;
                slotOf[list[i].Raw] = nextSlot;
                idOf[nextSlot] = list[i].Raw;
                nextSlot++;
                changed = true;
            }
            if (!changed) return;
            var sb = new System.Text.StringBuilder();
            foreach (KeyValuePair<ulong, int> kv in slotOf) sb.Append(kv.Key).Append('=').Append(kv.Value).Append(';');
            lastSlotsText = sb.ToString();
            SteamMatchmaking.SetLobbyData(lobby, SlotsKey, lastSlotsText);
        }

        private void ReadSlots()
        {
            if (!InRoom) return;
            string text = SteamMatchmaking.GetLobbyData(lobby, SlotsKey);
            if (string.IsNullOrEmpty(text) || text == lastSlotsText) return;
            lastSlotsText = text;
            foreach (string pair in text.Split(';'))
            {
                int eq = pair.IndexOf('=');
                if (eq <= 0 || !ulong.TryParse(pair.Substring(0, eq), out ulong id) || !int.TryParse(pair.Substring(eq + 1), out int slot) || slot <= 0) continue;
                slotOf[id] = slot;
                idOf[slot] = id;
            }
        }

        // ---------------- 시계(방장 기준) ----------------
        public override double Time => clock.Time;
        public override int Stamp => clock.Stamp;
        public override float AgeOf(int stamp) => clock.AgeOf(stamp);
        public override bool Synced => clock.Synced;

        // ---------------- 로비 ----------------
        public override bool IsConnected => initialized && SteamUser.BLoggedOn();

        public override void Connect() => RequestList(false);

        // §115 S7 지금 방 정보 = Steam 로비(정원·들어오기 가능·공개)
        private bool lobbyVisible = true;
        public override int RoomMaxPlayers
        {
            get => InRoom ? SteamMatchmaking.GetLobbyMemberLimit(lobby) : 0;
            set { if (IsHost) SteamMatchmaking.SetLobbyMemberLimit(lobby, value); }
        }
        public override bool RoomOpen
        {
            get => InRoom && GetLobbyValue("open") != "0";
            set { if (!IsHost) return; SteamMatchmaking.SetLobbyJoinable(lobby, value); SteamMatchmaking.SetLobbyData(lobby, "open", value ? "1" : "0"); }
        }
        public override bool RoomVisible
        {
            get => lobbyVisible;
            set { if (!IsHost) return; lobbyVisible = value; SteamMatchmaking.SetLobbyType(lobby, value ? ELobbyType.k_ELobbyTypePublic : ELobbyType.k_ELobbyTypeFriendsOnly); }
        }

        // §115 S7: 다른 사람 이름 = Steam 친구 이름(로비에 있으면 Steam이 알려 준다)
        public override string NicknameOf(PlayerId player) =>
            initialized && player.IsValid ? SteamFriends.GetFriendPersonaName(new CSteamID(player.Raw)) : base.NicknameOf(player);

        public override string Nickname
        {
            get => initialized ? SteamFriends.GetPersonaName() : string.Empty;
            set { } // Steam 프로필 이름은 게임에서 바꾸지 않는다
        }

        public override void CreateRoom(RoomSpec spec)
        {
            if (spec == null || InRoom) return;
            pendingSpec = spec;
            pendingInitialState = spec.InitialState.Count > 0 ? new NetProps(spec.InitialState) : null;
            ELobbyType type = spec.IsVisible ? ELobbyType.k_ELobbyTypePublic : ELobbyType.k_ELobbyTypeFriendsOnly;
            onLobbyCreated.Set(SteamMatchmaking.CreateLobby(type, Mathf.Clamp(spec.MaxPlayers, 1, 250)));
        }

        public override void JoinRoom(string roomKey)
        {
            if (ulong.TryParse(roomKey, out ulong id)) SteamMatchmaking.JoinLobby(new CSteamID(id));
            else RaiseJoinFailed(LobbyFailure.JoinFailed, "Bad lobby id: " + roomKey);
        }

        public override void QuickJoin() => RequestList(true);

        public override void LeaveRoom()
        {
            if (!InRoom) return;
            SteamMatchmaking.LeaveLobby(lobby);
            lobby = CSteamID.Nil;
            ClearRoom();
            RaiseLeft();
        }

        public override void SetLobbyValue(string key, string value)
        {
            if (IsHost && !string.IsNullOrEmpty(key)) SteamMatchmaking.SetLobbyData(lobby, key, value ?? string.Empty);
        }

        public override string GetLobbyValue(string key) => InRoom && !string.IsNullOrEmpty(key) ? SteamMatchmaking.GetLobbyData(lobby, key) : null;

        private void RequestList(bool thenJoin)
        {
            if (!initialized) return;
            quickJoinPending = thenJoin;
            SteamMatchmaking.AddRequestLobbyListStringFilter(RoomSpec.NetKey, NetModes.Steam, ELobbyComparison.k_ELobbyComparisonEqual);
            if (thenJoin) SteamMatchmaking.AddRequestLobbyListFilterSlotsAvailable(1);
            onLobbyList.Set(SteamMatchmaking.RequestLobbyList());
        }

        private void OnLobbyList(LobbyMatchList_t result, bool ioFailure)
        {
            listings.Clear();
            for (int i = 0; i < result.m_nLobbiesMatching; i++)
            {
                CSteamID id = SteamMatchmaking.GetLobbyByIndex(i);
                listings.Add(new RoomListing(id.m_SteamID.ToString(), SteamMatchmaking.GetLobbyData(id, NameKey),
                    SteamMatchmaking.GetNumLobbyMembers(id), SteamMatchmaking.GetLobbyMemberLimit(id), true, NetModes.Steam));
            }
            RaiseRoomListUpdated(listings);
            if (!quickJoinPending) return;
            quickJoinPending = false;
            if (listings.Count > 0) JoinRoom(listings[0].Key);
            else RaiseJoinFailed(LobbyFailure.NoRoomAvailable, "No open Steam lobby");
        }

        private void OnLobbyCreated(LobbyCreated_t result, bool ioFailure)
        {
            if (ioFailure || result.m_eResult != EResult.k_EResultOK)
            {
                pendingInitialState = null;
                RaiseJoinFailed(LobbyFailure.CreateFailed, "CreateLobby failed: " + result.m_eResult);
                return;
            }
            var id = new CSteamID(result.m_ulSteamIDLobby);
            RoomSpec spec = pendingSpec ?? new RoomSpec();
            SteamMatchmaking.SetLobbyData(id, NameKey, spec.Name ?? string.Empty);
            SteamMatchmaking.SetLobbyData(id, RoomSpec.NetKey, NetModes.Steam);
            foreach (KeyValuePair<string, string> kv in spec.Values) SteamMatchmaking.SetLobbyData(id, kv.Key, kv.Value ?? string.Empty);
            if (!spec.IsOpen) SteamMatchmaking.SetLobbyJoinable(id, false);
            pendingSpec = null;
            // 들어간 알림(LobbyEnter_t)은 만든 사람에게도 따로 온다
        }

        private void OnLobbyEnter(LobbyEnter_t result)
        {
            if (result.m_EChatRoomEnterResponse != (uint)EChatRoomEnterResponse.k_EChatRoomEnterResponseSuccess)
            {
                RaiseJoinFailed(LobbyFailure.JoinFailed, "JoinLobby failed: " + result.m_EChatRoomEnterResponse);
                return;
            }
            ClearRoom();
            lobby = new CSteamID(result.m_ulSteamIDLobby);
            lastHost = Host;
            ReadSlots();
            AssignSlots();
            if (pendingInitialState != null && IsHost) State.SetRoom(pendingInitialState); // 방을 만든 사람이 처음 게임 값을 쓴다
            pendingInitialState = null;
            RaiseJoined();
        }

        private void OnLobbyChatUpdate(LobbyChatUpdate_t update)
        {
            if (update.m_ulSteamIDLobby != lobby.m_SteamID) return;
            playersDirty = true;
            var who = new PlayerId(update.m_ulSteamIDUserChanged);
            const uint entered = (uint)EChatMemberStateChange.k_EChatMemberStateChangeEntered;
            if ((update.m_rgfChatMemberStateChange & entered) != 0)
            {
                AssignSlots();
                RaisePlayerJoined(who);
            }
            else RaisePlayerLeft(who);
            CheckHost();
        }

        private void OnLobbyDataUpdate(LobbyDataUpdate_t update)
        {
            if (update.m_ulSteamIDLobby != lobby.m_SteamID) return;
            if (update.m_ulSteamIDMember == update.m_ulSteamIDLobby) ReadSlots(); // 로비 자체 데이터가 바뀜
            CheckHost();
        }

        // 로비 주인이 바뀌었는지(주인이 나가면 Steam이 아무나 정한다 → 게임의 방장 정책이 다시 넘긴다, S5)
        private void CheckHost()
        {
            if (!InRoom) return;
            PlayerId now = Host;
            if (now == lastHost) return;
            PlayerId previous = lastHost;
            lastHost = now;
            AssignSlots();
            RaiseHostChanged(previous, now);
        }

        private void OnSessionRequest(SteamNetworkingMessagesSessionRequest_t request)
        {
            SteamNetworkingIdentity identity = request.m_identityRemote;
            CSteamID remote = identity.GetSteamID();
            if (InRoom && IsMember(remote.m_SteamID)) SteamNetworkingMessages.AcceptSessionWithUser(ref identity);
        }

        private void ClearRoom()
        {
            players.Clear();
            playersDirty = true;
            slotOf.Clear();
            idOf.Clear();
            lastSlotsText = null;
            lastHost = PlayerId.None;
        }

        // ---------------- 전송 ----------------
        protected override void SendRaw(NetTarget remote, byte[] packet, NetChannel channel)
        {
            int flags = channel == NetChannel.Reliable
                ? Constants.k_nSteamNetworkingSend_Reliable | Constants.k_nSteamNetworkingSend_AutoRestartBrokenSession
                : Constants.k_nSteamNetworkingSend_UnreliableNoDelay;
            GCHandle pin = GCHandle.Alloc(packet, GCHandleType.Pinned);
            try
            {
                IntPtr data = pin.AddrOfPinnedObject();
                switch (remote.To)
                {
                    case NetTarget.Kind.Host:
                        SendTo(Host.Raw, data, packet.Length, flags, (int)channel);
                        break;
                    case NetTarget.Kind.Player:
                        SendTo(remote.Player.Raw, data, packet.Length, flags, (int)channel);
                        break;
                    default:
                        ulong me = Local.Raw;
                        IReadOnlyList<PlayerId> list = Players;
                        for (int i = 0; i < list.Count; i++)
                            if (list[i].Raw != me) SendTo(list[i].Raw, data, packet.Length, flags, (int)channel);
                        break;
                }
            }
            finally
            {
                pin.Free();
            }
        }

        private static void SendTo(ulong steamId, IntPtr data, int length, int flags, int channel)
        {
            var identity = new SteamNetworkingIdentity();
            identity.SetSteamID64(steamId);
            SteamNetworkingMessages.SendMessageToUser(ref identity, data, (uint)length, flags, channel);
        }

        protected override void PollRaw()
        {
            for (int ch = 0; ch <= (int)NetChannel.Voice; ch++)
            {
                int n = SteamNetworkingMessages.ReceiveMessagesOnChannel(ch, inbox, inbox.Length);
                for (int i = 0; i < n; i++)
                {
                    SteamNetworkingMessage_t msg = SteamNetworkingMessage_t.FromIntPtr(inbox[i]);
                    var bytes = new byte[msg.m_cbSize];
                    if (msg.m_cbSize > 0) Marshal.Copy(msg.m_pData, bytes, 0, msg.m_cbSize);
                    ulong sender = msg.m_identityPeer.GetSteamID64();
                    SteamNetworkingMessage_t.Release(inbox[i]);
                    if (InRoom && IsMember(sender)) Receive(new PlayerId(sender), bytes); // 로비 밖의 사람이 보낸 것은 버린다
                }
            }
        }

        public override void Tick()
        {
            if (!initialized) return;
            SteamAPI.RunCallbacks();
            CheckHost();
            clock.Tick();
            base.Tick();
        }

        protected override void OnDispose()
        {
            if (!initialized) return;
            if (InRoom) SteamMatchmaking.LeaveLobby(lobby);
            lobby = CSteamID.Nil;
            SteamAPI.Shutdown();
        }
    }
}
