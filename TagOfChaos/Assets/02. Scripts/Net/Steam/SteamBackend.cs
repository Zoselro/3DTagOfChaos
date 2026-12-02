using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using Steamworks;
using UnityEngine;

namespace TagOfChaos.Networking
{
    // Steam 위의 감싸는 층(§115.4.11). Steam 타입(CSteamID·콜백·IntPtr 메시지)은 Net.Steam 어셈블리 밖으로 나가지 않는다.
    // - 방 = Steam 로비(SteamMatchmaking). 로비 주인 = 방장. 로비 데이터에는 작고 드물게 바뀌는 값만(방 이름·net·game·proto·자리 번호표·방의 씬·hb).
    // - 메시지 = SteamNetworkingMessages(연결 없이 Steam ID로 보내기, Valve 중계 — IP 노출 없음). 보낸 사람은 Steam이 인증한 ID.
    // - 시계 = HostClock(방장 기준), 공유 상태 = ReplicatedState(방장 복제, 기본값) — 서버가 없으므로.
    // - 정수 번호(PlayerSlot): SteamID는 64비트라 상태(int 칸)에 넣지 않는다. 방장이 들어온 순서대로 1, 2, 3…을 나눠 로비 데이터 "net.slots"에 적는다.
    // Request1127: 로비 판단(입장 확정·확정 방장·자리표·들어옴/나감·살아 있음)은 LobbyMembership(감싸는 층 공통, Steam 모름)이 하고,
    // 이 클래스는 Steam 호출과 콜백 전달만 한다. 방 목록 거르기는 LobbyDirectory.
    public sealed class SteamBackend : NetBackendBase
    {
        public const uint AppId = 480;                    // 개발용 Spacewar. 출시 때 실제 앱 ID로 바꾼다(steam_appid.txt도 같이)
        public const string SlotsKey = LobbyKeys.Slots;   // "#=n;steamid=slot;…"
        public const string NameKey = LobbyKeys.Name;
        private const int MaxMessagesPerPoll = 64;
        private const int MaxEntryBuffer = 4096;          // 입장 확정 전에 받아 둘 메시지 최대 수
        private const double RefreshInterval = 0.25;      // 콜백이 없어도 로비 사본을 다시 보는 주기

        private readonly HostClock clock;
        private readonly IntPtr[] inbox = new IntPtr[MaxMessagesPerPoll];
        private readonly List<PlayerId> players = new List<PlayerId>();
        private readonly List<RoomListing> listings = new List<RoomListing>();
        private readonly List<LobbyCandidate> candidates = new List<LobbyCandidate>();
        private readonly List<KeyValuePair<ulong, byte[]>> entryBuffer = new List<KeyValuePair<ulong, byte[]>>();
        private readonly LobbyMembership membership;
        private readonly LobbyDirectory directory = new LobbyDirectory(NetModes.Steam);
        private readonly LobbyListRetry listRetry = new LobbyListRetry(); // Request1202 #4
        private readonly StringBuilder listSummary = new StringBuilder(160);
        private LobbyListReason listReason;
        private readonly Stopwatch watch = Stopwatch.StartNew();
        private readonly bool initialized;
        private int playersVersion = -1;
        private double nextRefresh;
        private RoomSpec pendingSpec;
        private NetProps pendingInitialState;
        private bool quickJoinPending;

        // 콜백은 필드로 붙잡아 둔다(가비지 수집되면 더 이상 오지 않는다)
        private readonly Callback<LobbyEnter_t> onLobbyEnter;
        private readonly Callback<LobbyChatUpdate_t> onLobbyChat;
        private readonly Callback<LobbyDataUpdate_t> onLobbyData;
        private readonly Callback<SteamNetworkingMessagesSessionRequest_t> onSessionRequest;
        private readonly CallResult<LobbyCreated_t> onLobbyCreated;
        private readonly CallResult<LobbyMatchList_t> onLobbyList;

        public SteamBackend()
        {
            if (!SteamAPI.Init()) throw new InvalidOperationException("[Net] Steam is not running or the app ID is not set (steam_appid.txt).");
            initialized = true;
            SteamNetworkingUtils.InitRelayNetworkAccess(); // Valve 중계를 미리 준비해 첫 메시지 지연을 줄인다
            clock = new HostClock(this);
            membership = new LobbyMembership(new SteamworksLobbyApi());
            membership.Ready += OnMembershipReady;
            membership.Failed += OnMembershipFailed;
            membership.MemberJoined += id => RaisePlayerJoined(new PlayerId(id));
            membership.MemberLeft += id => { playersVersion = -1; RaisePlayerLeft(new PlayerId(id)); };
            membership.HostChanged += (previous, current) => RaiseHostChanged(new PlayerId(previous), new PlayerId(current));
            onLobbyEnter = Callback<LobbyEnter_t>.Create(OnLobbyEnter);
            onLobbyChat = Callback<LobbyChatUpdate_t>.Create(OnLobbyChatUpdate);
            onLobbyData = Callback<LobbyDataUpdate_t>.Create(OnLobbyDataUpdate);
            onSessionRequest = Callback<SteamNetworkingMessagesSessionRequest_t>.Create(OnSessionRequest);
            onLobbyCreated = CallResult<LobbyCreated_t>.Create(OnLobbyCreated);
            onLobbyList = CallResult<LobbyMatchList_t>.Create(OnLobbyList);
        }

        public override string Name => NetModes.Steam;

        private double Now => watch.Elapsed.TotalSeconds;
        private CSteamID LobbyId => new CSteamID(membership.Lobby);

        // 지금 빌드를 구분하는 값(같은 값끼리만 서로의 방이 보인다)
        private static string GameKey => Application.productName;
        private static string Protocol => Application.version;

        // ---------------- 세션 ----------------
        // public override bool InRoom => lobby.IsValid();
        public override bool InRoom => membership.InRoom; // 입장 확정 전에는 방 밖(게임이 덜 온 사본을 보지 않게, R1)
        public override PlayerId Local => initialized ? new PlayerId(SteamUser.GetSteamID().m_SteamID) : PlayerId.None;
        // public override PlayerId Host => InRoom ? new PlayerId(SteamMatchmaking.GetLobbyOwner(lobby).m_SteamID) : PlayerId.None;
        public override PlayerId Host => InRoom ? new PlayerId(membership.Host) : PlayerId.None; // 멤버인 주인만(HostTracker)
        public override NetCapabilities Capabilities => NetCapabilities.FriendInvite;

        public override IReadOnlyList<PlayerId> Players
        {
            get
            {
                if (!InRoom)
                {
                    if (players.Count > 0) players.Clear();
                    playersVersion = -1;
                    return players;
                }
                if (playersVersion != membership.MembersVersion) RebuildPlayers();
                return players;
            }
        }

        public override bool RequestHostTransfer(PlayerId to) =>
            IsHost && to.IsValid && SteamMatchmaking.SetLobbyOwner(LobbyId, new CSteamID(to.Raw));

        public override int ToSlot(PlayerId player) => player.IsValid ? membership.Slots.SlotOf(player.Raw) : 0;

        public override PlayerId FromSlot(int slot)
        {
            ulong id = membership.Slots.IdOf(slot);
            return id != 0 ? new PlayerId(id) : PlayerId.None;
        }

        private void RebuildPlayers()
        {
            players.Clear();
            IReadOnlyList<ulong> ids = membership.Members;
            for (int i = 0; i < ids.Count; i++) players.Add(new PlayerId(ids[i]));
            playersVersion = membership.MembersVersion;
        }

        // ---------------- 시계(방장 기준) ----------------
        public override double Time => clock.Time;
        public override int Stamp => clock.Stamp;
        public override float AgeOf(int stamp) => clock.AgeOf(stamp);
        public override bool Synced => clock.Synced;

        // ---------------- 로비 ----------------
        public override bool IsConnected => initialized && SteamUser.BLoggedOn();

        public override void Connect() => RequestList(LobbyListReason.Browse);

        // §115 S7 지금 방 정보 = Steam 로비(정원·들어오기 가능·공개)
        private bool lobbyVisible = true;
        public override int RoomMaxPlayers
        {
            get => InRoom ? SteamMatchmaking.GetLobbyMemberLimit(LobbyId) : 0;
            set { if (IsHost) SteamMatchmaking.SetLobbyMemberLimit(LobbyId, value); }
        }
        public override bool RoomOpen
        {
            get => InRoom && GetLobbyValue(LobbyKeys.Open) != "0";
            set { if (!IsHost) return; SteamMatchmaking.SetLobbyJoinable(LobbyId, value); SteamMatchmaking.SetLobbyData(LobbyId, LobbyKeys.Open, value ? "1" : "0"); }
        }
        public override bool RoomVisible
        {
            get => lobbyVisible;
            set { if (!IsHost) return; lobbyVisible = value; SteamMatchmaking.SetLobbyType(LobbyId, value ? ELobbyType.k_ELobbyTypePublic : ELobbyType.k_ELobbyTypeFriendsOnly); }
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
            membership.ExpectCreate();
            onLobbyCreated.Set(SteamMatchmaking.CreateLobby(type, Mathf.Clamp(spec.MaxPlayers, 1, 250)));
        }

        public override void JoinRoom(string roomKey)
        {
            if (!ulong.TryParse(roomKey, NumberStyles.Integer, CultureInfo.InvariantCulture, out ulong id) || id == 0)
            {
                RaiseJoinFailed(LobbyFailure.JoinFailed, "Bad lobby id: " + roomKey);
                return;
            }
            membership.ExpectJoin(id); // 요청한 로비 번호를 기억한다 — 다른 입장 알림은 받아들이지 않는다(R5)
            SteamMatchmaking.JoinLobby(new CSteamID(id));
        }

        public override void QuickJoin() => RequestList(LobbyListReason.QuickJoin);

        public override void LeaveRoom()
        {
            bool wasInRoom = InRoom;
            if (membership.Phase == LobbyPhase.None) return;
            membership.Leave(); // 만드는·들어가는 중이어도 취소한다(늦게 온 입장 알림은 '요청하지 않은 입장'으로 나간다)
            listRetry.MarkLeft(Now); // Request1202 #4: 나온 직후 목록이 0건이면 몇 번 다시 묻는다
            entryBuffer.Clear();
            players.Clear();
            playersVersion = -1;
            if (wasInRoom) RaiseLeft();
        }

        public override void SetLobbyValue(string key, string value)
        {
            if (IsHost && !string.IsNullOrEmpty(key)) SteamMatchmaking.SetLobbyData(LobbyId, key, value ?? string.Empty);
        }

        public override string GetLobbyValue(string key) =>
            membership.InLobby && !string.IsNullOrEmpty(key) ? SteamMatchmaking.GetLobbyData(LobbyId, key) : null;

        // ---------------- 방 목록(R6) ----------------
        private void RequestList(LobbyListReason reason)
        {
            if (!initialized) return;
            bool thenJoin = reason == LobbyListReason.QuickJoin;
            quickJoinPending = thenJoin;
            listReason = reason;
            listRetry.MarkRequested(Now);
            // 서버에서 먼저 거른다: 감싸는 층 방식·게임·빌드 버전·살아 있음. 거르기는 요청 한 번마다 초기화된다.
            SteamMatchmaking.AddRequestLobbyListStringFilter(RoomSpec.NetKey, NetModes.Steam, ELobbyComparison.k_ELobbyComparisonEqual);
            SteamMatchmaking.AddRequestLobbyListStringFilter(LobbyKeys.Game, GameKey, ELobbyComparison.k_ELobbyComparisonEqual);
            SteamMatchmaking.AddRequestLobbyListStringFilter(LobbyKeys.Protocol, Protocol, ELobbyComparison.k_ELobbyComparisonEqual);
            SteamMatchmaking.AddRequestLobbyListNumericalFilter(LobbyKeys.Heartbeat,
                (int)(LobbyHeartbeat.UnixNow - LobbyHeartbeat.StaleSeconds), ELobbyComparison.k_ELobbyComparisonEqualToOrGreaterThan);
            SteamMatchmaking.AddRequestLobbyListDistanceFilter(ELobbyDistanceFilter.k_ELobbyDistanceFilterWorldwide); // 게임·버전으로 이미 좁혔다
            if (thenJoin) SteamMatchmaking.AddRequestLobbyListFilterSlotsAvailable(1);
            onLobbyList.Set(SteamMatchmaking.RequestLobbyList());
        }

        private void OnLobbyList(LobbyMatchList_t result, bool ioFailure)
        {
            candidates.Clear();
            int count = ioFailure ? 0 : (int)result.m_nLobbiesMatching;
            for (int i = 0; i < count; i++)
            {
                CSteamID id = SteamMatchmaking.GetLobbyByIndex(i);
                ulong.TryParse(SteamMatchmaking.GetLobbyData(id, LobbyKeys.Owner), NumberStyles.Integer, CultureInfo.InvariantCulture, out ulong owner);
                candidates.Add(new LobbyCandidate(
                    id.m_SteamID.ToString(CultureInfo.InvariantCulture),
                    SteamMatchmaking.GetLobbyData(id, LobbyKeys.Name),
                    SteamMatchmaking.GetLobbyData(id, LobbyKeys.Protocol),
                    owner,
                    SteamMatchmaking.GetNumLobbyMembers(id),
                    SteamMatchmaking.GetLobbyMemberLimit(id),
                    LobbyHeartbeat.Parse(SteamMatchmaking.GetLobbyData(id, LobbyKeys.Heartbeat)),
                    SteamMatchmaking.GetLobbyData(id, LobbyKeys.Open) != "0"));
            }
            directory.Build(candidates, new LobbyFilterContext(Local.Raw, Protocol, LobbyHeartbeat.UnixNow), listings);
            bool retry = listRetry.OnResult(listings.Count, listReason, Now);
            WriteListSummary(count, ioFailure, retry);
            RaiseRoomListUpdated(listings);
            if (!quickJoinPending) return;
            quickJoinPending = false;
            for (int i = 0; i < listings.Count; i++)
                if (listings[i].IsOpen) { JoinRoom(listings[i].Key); return; }
            RaiseJoinFailed(LobbyFailure.NoRoomAvailable, "No open Steam lobby");
        }

        // Request1202 #4: 목록 결과마다 한 줄(출시 빌드에도) — 받은 수·조건별 숨긴 수·요청 원인·다시 묻기
        private void WriteListSummary(int received, bool ioFailure, bool retry)
        {
            StringBuilder sb = listSummary;
            sb.Clear();
            sb.Append("Room list (").Append(listReason).Append("): received ").Append(received)
              .Append(", shown ").Append(listings.Count).Append(", hidden ").Append(directory.LastHidden);
            for (int f = 0; f < directory.FilterCount; f++)
            {
                int hidden = directory.LastHiddenBy(f);
                if (hidden > 0) sb.Append(" [").Append(directory.ReasonOf(f)).Append(' ').Append(hidden).Append(']');
            }
            if (ioFailure) sb.Append(", io failure");
            if (retry) sb.Append(", retry ").Append(listRetry.RetriesDone + 1).Append('/').Append(LobbyListRetryRules.MaxRetries)
                         .Append(" in ").Append(LobbyListRetryRules.Interval.ToString("0", CultureInfo.InvariantCulture)).Append(" s");
            LobbyTrace.Summary(sb.ToString());
        }

        // ---------------- 로비 콜백 ----------------
        private void OnLobbyCreated(LobbyCreated_t result, bool ioFailure)
        {
            if (ioFailure || result.m_eResult != EResult.k_EResultOK)
            {
                pendingInitialState = null;
                membership.CancelRequest();
                RaiseJoinFailed(LobbyFailure.CreateFailed, "CreateLobby failed: " + (ioFailure ? "io failure" : result.m_eResult.ToString()));
                return;
            }
            var id = new CSteamID(result.m_ulSteamIDLobby);
            if (!membership.AcceptCreated(id.m_SteamID)) return; // 그 사이 취소했다 — 이미 나갔다
            RoomSpec spec = pendingSpec ?? new RoomSpec();
            SteamMatchmaking.SetLobbyData(id, LobbyKeys.Name, spec.Name ?? string.Empty);
            SteamMatchmaking.SetLobbyData(id, RoomSpec.NetKey, NetModes.Steam);
            SteamMatchmaking.SetLobbyData(id, LobbyKeys.Game, GameKey);
            SteamMatchmaking.SetLobbyData(id, LobbyKeys.Protocol, Protocol);
            SteamMatchmaking.SetLobbyData(id, LobbyKeys.Open, spec.IsOpen ? "1" : "0");
            SteamMatchmaking.SetLobbyData(id, LobbyKeys.Owner, Local.Raw.ToString(CultureInfo.InvariantCulture));
            SteamMatchmaking.SetLobbyData(id, LobbyKeys.Heartbeat, LobbyHeartbeat.Format(LobbyHeartbeat.UnixNow));
            foreach (KeyValuePair<string, string> kv in spec.Values) SteamMatchmaking.SetLobbyData(id, kv.Key, kv.Value ?? string.Empty);
            if (!spec.IsOpen) SteamMatchmaking.SetLobbyJoinable(id, false);
            pendingSpec = null;
            // 들어간 알림(LobbyEnter_t)은 만든 사람에게도 따로 온다
        }

        private void OnLobbyEnter(LobbyEnter_t result)
        {
            if (result.m_EChatRoomEnterResponse != (uint)EChatRoomEnterResponse.k_EChatRoomEnterResponseSuccess)
            {
                if (membership.Phase == LobbyPhase.Joining || membership.Phase == LobbyPhase.Creating)
                {
                    membership.CancelRequest();
                    RaiseJoinFailed(LobbyFailure.JoinFailed, "JoinLobby failed: " + (EChatRoomEnterResponse)result.m_EChatRoomEnterResponse);
                }
                return;
            }
            entryBuffer.Clear();
            membership.OnEntered(result.m_ulSteamIDLobby, Now);
        }

        private void OnMembershipReady()
        {
            playersVersion = -1;
            if (!membership.WasCreated)
            {
                // 손님: 방의 씬이 열릴 때까지 보류한다(씬 동기화 EnterRoom이 씬을 연 뒤 푼다) — 확정 전에 받아 둔 것도 순서대로 넣는다
                Holding = true;
                for (int i = 0; i < entryBuffer.Count; i++)
                    if (membership.AcceptsFrom(entryBuffer[i].Key)) Receive(new PlayerId(entryBuffer[i].Key), entryBuffer[i].Value);
            }
            entryBuffer.Clear();
            if (pendingInitialState != null && IsHost) State.SetRoom(pendingInitialState); // 방을 만든 사람이 처음 게임 값을 쓴다
            pendingInitialState = null;
            RaiseJoined();
        }

        private void OnMembershipFailed(string reason)
        {
            entryBuffer.Clear();
            ClearHeld();
            RaiseJoinFailed(LobbyFailure.JoinFailed, "The host did not confirm the join: " + reason);
        }

        private void OnLobbyChatUpdate(LobbyChatUpdate_t update)
        {
            if (update.m_ulSteamIDLobby != membership.Lobby) return;
            membership.Refresh(Now); // 들어옴·나감 알림은 멤버 목록 비교로 낸다(LobbyMembership)
        }

        private void OnLobbyDataUpdate(LobbyDataUpdate_t update)
        {
            if (update.m_ulSteamIDLobby != membership.Lobby) return;
            membership.Refresh(Now);
        }

        // 연결 요청: 로비 안(확정 중 포함)이면 받는다. 받은 메시지는 PollRaw가 멤버인지 다시 본다(R3 — 덜 온 멤버 목록 때문에 방장의 첫 요청을 거절하던 문제)
        private void OnSessionRequest(SteamNetworkingMessagesSessionRequest_t request)
        {
            SteamNetworkingIdentity identity = request.m_identityRemote;
            if (membership.InLobby) SteamNetworkingMessages.AcceptSessionWithUser(ref identity);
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
            if (steamId == 0) return;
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
                    Accept(sender, bytes, ch);
                }
            }
        }

        // 방 안: 멤버가 보낸 것만. 확정 중: 일단 받아 두었다가 확정되면 멤버 것만 넣는다(덜 온 멤버 목록 때문에 방장 것을 버리지 않게).
        private void Accept(ulong sender, byte[] bytes, int channel)
        {
            if (InRoom)
            {
                if (membership.AcceptsFrom(sender)) Receive(new PlayerId(sender), bytes); // 로비 밖의 사람이 보낸 것은 버린다
                return;
            }
            if (membership.Phase != LobbyPhase.Confirming || channel == (int)NetChannel.Voice) return; // 음성은 늦으면 의미가 없다
            if (entryBuffer.Count < MaxEntryBuffer) entryBuffer.Add(new KeyValuePair<ulong, byte[]>(sender, bytes));
        }

        public override void Tick()
        {
            if (!initialized) return;
            SteamAPI.RunCallbacks();
            double now = Now;
            if (now >= nextRefresh)
            {
                nextRefresh = now + RefreshInterval;
                membership.Refresh(now); // 확정 제한 시간·방장 바뀜·살아 있음 표시(콜백이 없어도)
            }
            if (membership.Phase == LobbyPhase.None && listRetry.TakeDue(now)) RequestList(LobbyListReason.Retry); // Request1202 #4
            clock.Tick();
            base.Tick();
        }

        // 프로그램 종료(에디터 Play 끝 포함): 로비만 조용히 나간다 — 남은 사람에게는 Steam이 나감을 알린다. SteamAPI는 Dispose에서 닫는다.
        protected override void OnQuitting()
        {
            if (!initialized || membership.Phase == LobbyPhase.None) return;
            LobbyTrace.Note("Quitting — leaving the lobby");
            membership.Leave();
            entryBuffer.Clear();
        }

        protected override void OnDispose()
        {
            if (!initialized) return;
            // if (InRoom) SteamMatchmaking.LeaveLobby(lobby);
            // lobby = CSteamID.Nil;
            membership.Leave();
            entryBuffer.Clear();
            SteamAPI.Shutdown();
        }
    }

    // Steam 로비 호출(Request1127 K2) — LobbyMembership이 쓰는 ILobbyApi의 실제 구현. Steam 타입은 여기서 멈춘다.
    internal sealed class SteamworksLobbyApi : ILobbyApi
    {
        public ulong Local => SteamUser.GetSteamID().m_SteamID;
        public ulong OwnerOf(ulong lobby) => lobby == 0 ? 0UL : SteamMatchmaking.GetLobbyOwner(new CSteamID(lobby)).m_SteamID;

        public void ReadMembers(ulong lobby, List<ulong> into)
        {
            into.Clear();
            if (lobby == 0) return;
            var id = new CSteamID(lobby);
            int n = SteamMatchmaking.GetNumLobbyMembers(id);
            for (int i = 0; i < n; i++) into.Add(SteamMatchmaking.GetLobbyMemberByIndex(id, i).m_SteamID);
        }

        public string GetData(ulong lobby, string key) => lobby == 0 ? null : SteamMatchmaking.GetLobbyData(new CSteamID(lobby), key);
        public bool SetData(ulong lobby, string key, string value) => lobby != 0 && SteamMatchmaking.SetLobbyData(new CSteamID(lobby), key, value ?? string.Empty);
        public void RequestData(ulong lobby) { if (lobby != 0) SteamMatchmaking.RequestLobbyData(new CSteamID(lobby)); }
        public void Leave(ulong lobby) { if (lobby != 0) SteamMatchmaking.LeaveLobby(new CSteamID(lobby)); }
    }
}

// ---- 예전 코드(Request1127 이전) — 로비 판단을 LobbyMembership으로 옮기며 바꿨다(참고용으로 남긴다) ----
// using System;
// using System.Collections.Generic;
// using System.Runtime.InteropServices;
// using Steamworks;
// using UnityEngine;
//
// namespace TagOfChaos.Networking
// {
//     // Steam 위의 감싸는 층(§115.4.11). Steam 타입(CSteamID·콜백·IntPtr 메시지)은 이 파일 밖으로 나가지 않는다.
//     // - 방 = Steam 로비(SteamMatchmaking). 로비 주인 = 방장. 로비 데이터에는 작고 드물게 바뀌는 값만(방 이름·net·proto·자리 번호표).
//     // - 메시지 = SteamNetworkingMessages(연결 없이 Steam ID로 보내기, Valve 중계 — IP 노출 없음). 보낸 사람은 Steam이 인증한 ID.
//     // - 시계 = HostClock(방장 기준), 공유 상태 = ReplicatedState(방장 복제, 기본값) — 서버가 없으므로.
//     // - 정수 번호(PlayerSlot): SteamID는 64비트라 상태(int 칸)에 넣지 않는다. 방장이 들어온 순서대로 1, 2, 3…을 나눠 로비 데이터 "net.slots"에 적는다.
//     public sealed class SteamBackend : NetBackendBase
//     {
//         public const uint AppId = 480;              // 개발용 Spacewar. 출시 때 실제 앱 ID로 바꾼다(steam_appid.txt도 같이)
//         public const string SlotsKey = "net.slots"; // "steamid=slot;…"
//         public const string NameKey = "name";
//         private const int MaxMessagesPerPoll = 64;
//
//         private readonly HostClock clock;
//         private readonly IntPtr[] inbox = new IntPtr[MaxMessagesPerPoll];
//         private readonly List<PlayerId> players = new List<PlayerId>();
//         private readonly List<RoomListing> listings = new List<RoomListing>();
//         private readonly Dictionary<ulong, int> slotOf = new Dictionary<ulong, int>();
//         private readonly Dictionary<int, ulong> idOf = new Dictionary<int, ulong>();
//         private readonly bool initialized;
//         private CSteamID lobby = CSteamID.Nil;
//         private PlayerId lastHost;
//         private bool playersDirty = true;
//         private string lastSlotsText;
//         private RoomSpec pendingSpec;
//         private NetProps pendingInitialState;
//
//         // 콜백은 필드로 붙잡아 둔다(가비지 수집되면 더 이상 오지 않는다)
//         private readonly Callback<LobbyEnter_t> onLobbyEnter;
//         private readonly Callback<LobbyChatUpdate_t> onLobbyChat;
//         private readonly Callback<LobbyDataUpdate_t> onLobbyData;
//         private readonly Callback<SteamNetworkingMessagesSessionRequest_t> onSessionRequest;
//         private readonly CallResult<LobbyCreated_t> onLobbyCreated;
//         private readonly CallResult<LobbyMatchList_t> onLobbyList;
//         private bool quickJoinPending;
//
//         public SteamBackend()
//         {
//             if (!SteamAPI.Init()) throw new InvalidOperationException("[Net] Steam is not running or the app ID is not set (steam_appid.txt).");
//             initialized = true;
//             SteamNetworkingUtils.InitRelayNetworkAccess(); // Valve 중계를 미리 준비해 첫 메시지 지연을 줄인다
//             clock = new HostClock(this);
//             onLobbyEnter = Callback<LobbyEnter_t>.Create(OnLobbyEnter);
//             onLobbyChat = Callback<LobbyChatUpdate_t>.Create(OnLobbyChatUpdate);
//             onLobbyData = Callback<LobbyDataUpdate_t>.Create(OnLobbyDataUpdate);
//             onSessionRequest = Callback<SteamNetworkingMessagesSessionRequest_t>.Create(OnSessionRequest);
//             onLobbyCreated = CallResult<LobbyCreated_t>.Create(OnLobbyCreated);
//             onLobbyList = CallResult<LobbyMatchList_t>.Create(OnLobbyList);
//         }
//
//         public override string Name => NetModes.Steam;
//
//         // ---------------- 세션 ----------------
//         public override bool InRoom => lobby.IsValid();
//         public override PlayerId Local => initialized ? new PlayerId(SteamUser.GetSteamID().m_SteamID) : PlayerId.None;
//         public override PlayerId Host => InRoom ? new PlayerId(SteamMatchmaking.GetLobbyOwner(lobby).m_SteamID) : PlayerId.None;
//         public override NetCapabilities Capabilities => NetCapabilities.FriendInvite;
//
//         public override IReadOnlyList<PlayerId> Players
//         {
//             get
//             {
//                 if (playersDirty) RebuildPlayers();
//                 return players;
//             }
//         }
//
//         public override bool RequestHostTransfer(PlayerId to) =>
//             IsHost && to.IsValid && SteamMatchmaking.SetLobbyOwner(lobby, new CSteamID(to.Raw));
//
//         public override int ToSlot(PlayerId player) => player.IsValid && slotOf.TryGetValue(player.Raw, out int slot) ? slot : 0;
//         public override PlayerId FromSlot(int slot) => idOf.TryGetValue(slot, out ulong id) ? new PlayerId(id) : PlayerId.None;
//
//         private void RebuildPlayers()
//         {
//             players.Clear();
//             if (InRoom)
//             {
//                 int n = SteamMatchmaking.GetNumLobbyMembers(lobby);
//                 for (int i = 0; i < n; i++) players.Add(new PlayerId(SteamMatchmaking.GetLobbyMemberByIndex(lobby, i).m_SteamID));
//             }
//             playersDirty = false;
//         }
//
//         private bool IsMember(ulong steamId)
//         {
//             IReadOnlyList<PlayerId> list = Players;
//             for (int i = 0; i < list.Count; i++)
//                 if (list[i].Raw == steamId) return true;
//             return false;
//         }
//
//         // ---------------- 자리 번호표(방장이 나눠 주고 로비 데이터에 적는다) ----------------
//         private void AssignSlots()
//         {
//             if (!IsHost) return;
//             bool changed = false;
//             int nextSlot = 1;
//             foreach (int used in idOf.Keys) nextSlot = Math.Max(nextSlot, used + 1);
//             IReadOnlyList<PlayerId> list = Players;
//             for (int i = 0; i < list.Count; i++)
//             {
//                 if (slotOf.ContainsKey(list[i].Raw)) continue;
//                 slotOf[list[i].Raw] = nextSlot;
//                 idOf[nextSlot] = list[i].Raw;
//                 nextSlot++;
//                 changed = true;
//             }
//             if (!changed) return;
//             var sb = new System.Text.StringBuilder();
//             foreach (KeyValuePair<ulong, int> kv in slotOf) sb.Append(kv.Key).Append('=').Append(kv.Value).Append(';');
//             lastSlotsText = sb.ToString();
//             SteamMatchmaking.SetLobbyData(lobby, SlotsKey, lastSlotsText);
//         }
//
//         private void ReadSlots()
//         {
//             if (!InRoom) return;
//             string text = SteamMatchmaking.GetLobbyData(lobby, SlotsKey);
//             if (string.IsNullOrEmpty(text) || text == lastSlotsText) return;
//             lastSlotsText = text;
//             foreach (string pair in text.Split(';'))
//             {
//                 int eq = pair.IndexOf('=');
//                 if (eq <= 0 || !ulong.TryParse(pair.Substring(0, eq), out ulong id) || !int.TryParse(pair.Substring(eq + 1), out int slot) || slot <= 0) continue;
//                 slotOf[id] = slot;
//                 idOf[slot] = id;
//             }
//         }
//
//         // ---------------- 시계(방장 기준) ----------------
//         public override double Time => clock.Time;
//         public override int Stamp => clock.Stamp;
//         public override float AgeOf(int stamp) => clock.AgeOf(stamp);
//         public override bool Synced => clock.Synced;
//
//         // ---------------- 로비 ----------------
//         public override bool IsConnected => initialized && SteamUser.BLoggedOn();
//
//         public override void Connect() => RequestList(false);
//
//         // §115 S7 지금 방 정보 = Steam 로비(정원·들어오기 가능·공개)
//         private bool lobbyVisible = true;
//         public override int RoomMaxPlayers
//         {
//             get => InRoom ? SteamMatchmaking.GetLobbyMemberLimit(lobby) : 0;
//             set { if (IsHost) SteamMatchmaking.SetLobbyMemberLimit(lobby, value); }
//         }
//         public override bool RoomOpen
//         {
//             get => InRoom && GetLobbyValue("open") != "0";
//             set { if (!IsHost) return; SteamMatchmaking.SetLobbyJoinable(lobby, value); SteamMatchmaking.SetLobbyData(lobby, "open", value ? "1" : "0"); }
//         }
//         public override bool RoomVisible
//         {
//             get => lobbyVisible;
//             set { if (!IsHost) return; lobbyVisible = value; SteamMatchmaking.SetLobbyType(lobby, value ? ELobbyType.k_ELobbyTypePublic : ELobbyType.k_ELobbyTypeFriendsOnly); }
//         }
//
//         // §115 S7: 다른 사람 이름 = Steam 친구 이름(로비에 있으면 Steam이 알려 준다)
//         public override string NicknameOf(PlayerId player) =>
//             initialized && player.IsValid ? SteamFriends.GetFriendPersonaName(new CSteamID(player.Raw)) : base.NicknameOf(player);
//
//         public override string Nickname
//         {
//             get => initialized ? SteamFriends.GetPersonaName() : string.Empty;
//             set { } // Steam 프로필 이름은 게임에서 바꾸지 않는다
//         }
//
//         public override void CreateRoom(RoomSpec spec)
//         {
//             if (spec == null || InRoom) return;
//             pendingSpec = spec;
//             pendingInitialState = spec.InitialState.Count > 0 ? new NetProps(spec.InitialState) : null;
//             ELobbyType type = spec.IsVisible ? ELobbyType.k_ELobbyTypePublic : ELobbyType.k_ELobbyTypeFriendsOnly;
//             onLobbyCreated.Set(SteamMatchmaking.CreateLobby(type, Mathf.Clamp(spec.MaxPlayers, 1, 250)));
//         }
//
//         public override void JoinRoom(string roomKey)
//         {
//             if (ulong.TryParse(roomKey, out ulong id)) SteamMatchmaking.JoinLobby(new CSteamID(id));
//             else RaiseJoinFailed(LobbyFailure.JoinFailed, "Bad lobby id: " + roomKey);
//         }
//
//         public override void QuickJoin() => RequestList(true);
//
//         public override void LeaveRoom()
//         {
//             if (!InRoom) return;
//             SteamMatchmaking.LeaveLobby(lobby);
//             lobby = CSteamID.Nil;
//             ClearRoom();
//             RaiseLeft();
//         }
//
//         public override void SetLobbyValue(string key, string value)
//         {
//             if (IsHost && !string.IsNullOrEmpty(key)) SteamMatchmaking.SetLobbyData(lobby, key, value ?? string.Empty);
//         }
//
//         public override string GetLobbyValue(string key) => InRoom && !string.IsNullOrEmpty(key) ? SteamMatchmaking.GetLobbyData(lobby, key) : null;
//
//         private void RequestList(bool thenJoin)
//         {
//             if (!initialized) return;
//             quickJoinPending = thenJoin;
//             SteamMatchmaking.AddRequestLobbyListStringFilter(RoomSpec.NetKey, NetModes.Steam, ELobbyComparison.k_ELobbyComparisonEqual);
//             if (thenJoin) SteamMatchmaking.AddRequestLobbyListFilterSlotsAvailable(1);
//             onLobbyList.Set(SteamMatchmaking.RequestLobbyList());
//         }
//
//         private void OnLobbyList(LobbyMatchList_t result, bool ioFailure)
//         {
//             listings.Clear();
//             for (int i = 0; i < result.m_nLobbiesMatching; i++)
//             {
//                 CSteamID id = SteamMatchmaking.GetLobbyByIndex(i);
//                 listings.Add(new RoomListing(id.m_SteamID.ToString(), SteamMatchmaking.GetLobbyData(id, NameKey),
//                     SteamMatchmaking.GetNumLobbyMembers(id), SteamMatchmaking.GetLobbyMemberLimit(id), true, NetModes.Steam));
//             }
//             RaiseRoomListUpdated(listings);
//             if (!quickJoinPending) return;
//             quickJoinPending = false;
//             if (listings.Count > 0) JoinRoom(listings[0].Key);
//             else RaiseJoinFailed(LobbyFailure.NoRoomAvailable, "No open Steam lobby");
//         }
//
//         private void OnLobbyCreated(LobbyCreated_t result, bool ioFailure)
//         {
//             if (ioFailure || result.m_eResult != EResult.k_EResultOK)
//             {
//                 pendingInitialState = null;
//                 RaiseJoinFailed(LobbyFailure.CreateFailed, "CreateLobby failed: " + result.m_eResult);
//                 return;
//             }
//             var id = new CSteamID(result.m_ulSteamIDLobby);
//             RoomSpec spec = pendingSpec ?? new RoomSpec();
//             SteamMatchmaking.SetLobbyData(id, NameKey, spec.Name ?? string.Empty);
//             SteamMatchmaking.SetLobbyData(id, RoomSpec.NetKey, NetModes.Steam);
//             foreach (KeyValuePair<string, string> kv in spec.Values) SteamMatchmaking.SetLobbyData(id, kv.Key, kv.Value ?? string.Empty);
//             if (!spec.IsOpen) SteamMatchmaking.SetLobbyJoinable(id, false);
//             pendingSpec = null;
//             // 들어간 알림(LobbyEnter_t)은 만든 사람에게도 따로 온다
//         }
//
//         private void OnLobbyEnter(LobbyEnter_t result)
//         {
//             if (result.m_EChatRoomEnterResponse != (uint)EChatRoomEnterResponse.k_EChatRoomEnterResponseSuccess)
//             {
//                 RaiseJoinFailed(LobbyFailure.JoinFailed, "JoinLobby failed: " + result.m_EChatRoomEnterResponse);
//                 return;
//             }
//             ClearRoom();
//             lobby = new CSteamID(result.m_ulSteamIDLobby);
//             lastHost = Host;
//             ReadSlots();
//             AssignSlots();
//             if (pendingInitialState != null && IsHost) State.SetRoom(pendingInitialState); // 방을 만든 사람이 처음 게임 값을 쓴다
//             pendingInitialState = null;
//             RaiseJoined();
//         }
//
//         private void OnLobbyChatUpdate(LobbyChatUpdate_t update)
//         {
//             if (update.m_ulSteamIDLobby != lobby.m_SteamID) return;
//             playersDirty = true;
//             var who = new PlayerId(update.m_ulSteamIDUserChanged);
//             const uint entered = (uint)EChatMemberStateChange.k_EChatMemberStateChangeEntered;
//             if ((update.m_rgfChatMemberStateChange & entered) != 0)
//             {
//                 AssignSlots();
//                 RaisePlayerJoined(who);
//             }
//             else RaisePlayerLeft(who);
//             CheckHost();
//         }
//
//         private void OnLobbyDataUpdate(LobbyDataUpdate_t update)
//         {
//             if (update.m_ulSteamIDLobby != lobby.m_SteamID) return;
//             if (update.m_ulSteamIDMember == update.m_ulSteamIDLobby) ReadSlots(); // 로비 자체 데이터가 바뀜
//             CheckHost();
//         }
//
//         // 로비 주인이 바뀌었는지(주인이 나가면 Steam이 아무나 정한다 → 게임의 방장 정책이 다시 넘긴다, S5)
//         private void CheckHost()
//         {
//             if (!InRoom) return;
//             PlayerId now = Host;
//             if (now == lastHost) return;
//             PlayerId previous = lastHost;
//             lastHost = now;
//             AssignSlots();
//             RaiseHostChanged(previous, now);
//         }
//
//         private void OnSessionRequest(SteamNetworkingMessagesSessionRequest_t request)
//         {
//             SteamNetworkingIdentity identity = request.m_identityRemote;
//             CSteamID remote = identity.GetSteamID();
//             if (InRoom && IsMember(remote.m_SteamID)) SteamNetworkingMessages.AcceptSessionWithUser(ref identity);
//         }
//
//         private void ClearRoom()
//         {
//             players.Clear();
//             playersDirty = true;
//             slotOf.Clear();
//             idOf.Clear();
//             lastSlotsText = null;
//             lastHost = PlayerId.None;
//         }
//
//         // ---------------- 전송 ----------------
//         protected override void SendRaw(NetTarget remote, byte[] packet, NetChannel channel)
//         {
//             int flags = channel == NetChannel.Reliable
//                 ? Constants.k_nSteamNetworkingSend_Reliable | Constants.k_nSteamNetworkingSend_AutoRestartBrokenSession
//                 : Constants.k_nSteamNetworkingSend_UnreliableNoDelay;
//             GCHandle pin = GCHandle.Alloc(packet, GCHandleType.Pinned);
//             try
//             {
//                 IntPtr data = pin.AddrOfPinnedObject();
//                 switch (remote.To)
//                 {
//                     case NetTarget.Kind.Host:
//                         SendTo(Host.Raw, data, packet.Length, flags, (int)channel);
//                         break;
//                     case NetTarget.Kind.Player:
//                         SendTo(remote.Player.Raw, data, packet.Length, flags, (int)channel);
//                         break;
//                     default:
//                         ulong me = Local.Raw;
//                         IReadOnlyList<PlayerId> list = Players;
//                         for (int i = 0; i < list.Count; i++)
//                             if (list[i].Raw != me) SendTo(list[i].Raw, data, packet.Length, flags, (int)channel);
//                         break;
//                 }
//             }
//             finally
//             {
//                 pin.Free();
//             }
//         }
//
//         private static void SendTo(ulong steamId, IntPtr data, int length, int flags, int channel)
//         {
//             var identity = new SteamNetworkingIdentity();
//             identity.SetSteamID64(steamId);
//             SteamNetworkingMessages.SendMessageToUser(ref identity, data, (uint)length, flags, channel);
//         }
//
//         protected override void PollRaw()
//         {
//             for (int ch = 0; ch <= (int)NetChannel.Voice; ch++)
//             {
//                 int n = SteamNetworkingMessages.ReceiveMessagesOnChannel(ch, inbox, inbox.Length);
//                 for (int i = 0; i < n; i++)
//                 {
//                     SteamNetworkingMessage_t msg = SteamNetworkingMessage_t.FromIntPtr(inbox[i]);
//                     var bytes = new byte[msg.m_cbSize];
//                     if (msg.m_cbSize > 0) Marshal.Copy(msg.m_pData, bytes, 0, msg.m_cbSize);
//                     ulong sender = msg.m_identityPeer.GetSteamID64();
//                     SteamNetworkingMessage_t.Release(inbox[i]);
//                     if (InRoom && IsMember(sender)) Receive(new PlayerId(sender), bytes); // 로비 밖의 사람이 보낸 것은 버린다
//                 }
//             }
//         }
//
//         public override void Tick()
//         {
//             if (!initialized) return;
//             SteamAPI.RunCallbacks();
//             CheckHost();
//             clock.Tick();
//             base.Tick();
//         }
//
//         protected override void OnDispose()
//         {
//             if (!initialized) return;
//             if (InRoom) SteamMatchmaking.LeaveLobby(lobby);
//             lobby = CSteamID.Nil;
//             SteamAPI.Shutdown();
//         }
//     }
// }
//
