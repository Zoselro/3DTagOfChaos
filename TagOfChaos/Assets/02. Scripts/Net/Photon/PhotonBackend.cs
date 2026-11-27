using System.Collections.Generic;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using Hashtable = ExitGames.Client.Photon.Hashtable;

namespace TagOfChaos.Networking
{
    // 지금 쓰는 PUN 위에서 감싸는 층을 구현한다(§115.4.3). Photon 타입은 이 파일 밖으로 나가지 않는다.
    // 세션·시계는 PhotonNetwork 값을 그대로 돌려주므로(방장 = MasterClient, 시계 = PhotonNetwork.Time) 지금과 동작이 같다.
    // 메시지는 RaiseEvent 하나(EnvelopeCode)에 [코드][본문] 바이트를 실어 보낸다 — 게임 코드의 RaiseEvent 번호(NetEventCodes)와 겹치지 않는다.
    public sealed class PhotonBackend : NetBackendBase, IOnEventCallback, IInRoomCallbacks, IMatchmakingCallbacks, ILobbyCallbacks
    {
        // PUN 사용자 이벤트 범위(0~199)의 마지막 번호. 200 이상은 PUN 내부용이다.
        public const byte EnvelopeCode = 199;

        private static readonly RaiseEventOptions ToMaster = new RaiseEventOptions { Receivers = ReceiverGroup.MasterClient };
        private static readonly RaiseEventOptions ToOthers = new RaiseEventOptions { Receivers = ReceiverGroup.Others };
        private static readonly System.Comparison<PlayerId> ByRaw = (a, b) => a.Raw.CompareTo(b.Raw);

        private readonly int[] oneTarget = new int[1];
        private readonly RaiseEventOptions toOne;
        private readonly List<PlayerId> players = new List<PlayerId>();
        private readonly Dictionary<string, RoomListing> roomCache = new Dictionary<string, RoomListing>();
        private readonly List<RoomListing> roomList = new List<RoomListing>();
        private readonly bool listening;
        private bool playersDirty = true;
        private PlayerId lastHost;

        public PhotonBackend()
        {
            toOne = new RaiseEventOptions { TargetActors = oneTarget };
            // 에디터 정지 상태(시험)에서는 PUN 콜백을 붙이지 않는다 — 값만 읽는다.
            if (Application.isPlaying)
            {
                PhotonNetwork.AddCallbackTarget(this);
                listening = true;
                lastHost = Host;
            }
        }

        public override string Name => NetModes.Photon;

        // 서버가 방·플레이어 속성을 들고 있으므로 그것을 그대로 쓴다(늦게 들어오기·방장 교체를 서버가 맡는다)
        protected override INetState CreateState() => new PhotonState();
        protected override ISceneSync CreateSceneSync() => new PhotonSceneSync(); // §115 S5

        // ---------------- 세션 ----------------
        public override bool InRoom => PhotonNetwork.InRoom;

        public override PlayerId Local
        {
            get
            {
                Player me = PhotonNetwork.LocalPlayer;
                return me != null && me.ActorNumber > 0 ? new PlayerId((ulong)me.ActorNumber) : PlayerId.None;
            }
        }

        public override PlayerId Host
        {
            get
            {
                Room room = PhotonNetwork.CurrentRoom;
                return room != null && room.MasterClientId > 0 ? new PlayerId((ulong)room.MasterClientId) : PlayerId.None;
            }
        }

        // 지금 코드의 PhotonNetwork.IsMasterClient와 똑같은 값(오프라인 모드 포함)
        public override bool IsHost => PhotonNetwork.IsMasterClient;

        public override IReadOnlyList<PlayerId> Players
        {
            get
            {
                if (playersDirty || !listening) RebuildPlayers();
                return players;
            }
        }

        public override NetCapabilities Capabilities =>
            NetCapabilities.RegionSelect | NetCapabilities.MultiWindowSameAccount | NetCapabilities.ServerTimestamp | NetCapabilities.HostReclaim
            | NetCapabilities.ServerHeldState; // Request1127 5부: 방 속성 서버가 있어 도착 알림(ArrivalHint)이 필요 없다

        public override bool RequestHostTransfer(PlayerId to)
        {
            if (!PhotonNetwork.IsMasterClient || PhotonNetwork.CurrentRoom == null) return false;
            Player target = PhotonNetwork.CurrentRoom.GetPlayer(ToSlot(to));
            return target != null && PhotonNetwork.SetMasterClient(target);
        }

        // Photon Cloud에서는 누구나 SetMasterClient로 스스로 방장이 될 수 있다(Room.SetMasterClient — 정책 되찾기에 쓴다)
        public override bool ClaimHost() =>
            PhotonNetwork.CurrentRoom != null && !PhotonNetwork.OfflineMode && PhotonNetwork.LocalPlayer != null && PhotonNetwork.SetMasterClient(PhotonNetwork.LocalPlayer);

        public override bool IsOffline => PhotonNetwork.OfflineMode;

        public override string UserIdOf(PlayerId player)
        {
            Player p = PhotonNetwork.CurrentRoom != null ? PhotonNetwork.CurrentRoom.GetPlayer(ToSlot(player)) : null;
            return p == null ? null : !string.IsNullOrEmpty(p.UserId) ? p.UserId : p.NickName;
        }

        public override bool ForceDisconnect(PlayerId player)
        {
            Player p = PhotonNetwork.CurrentRoom != null ? PhotonNetwork.CurrentRoom.GetPlayer(ToSlot(player)) : null;
            if (p == null) return false;
            PhotonNetwork.EnableCloseConnection = true; // 예전 GameLobbyController.Awake가 켜던 것 — 끊을 때만 켠다
            return PhotonNetwork.CloseConnection(p);
        }

        public override string RoomName => PhotonNetwork.CurrentRoom != null ? PhotonNetwork.CurrentRoom.Name : string.Empty;
        public override int RoomMaxPlayers
        {
            get => PhotonNetwork.CurrentRoom != null ? PhotonNetwork.CurrentRoom.MaxPlayers : 0;
            set { if (PhotonNetwork.CurrentRoom != null && PhotonNetwork.IsMasterClient) PhotonNetwork.CurrentRoom.MaxPlayers = value; }
        }
        public override bool RoomOpen
        {
            get => PhotonNetwork.CurrentRoom != null && PhotonNetwork.CurrentRoom.IsOpen;
            set { if (PhotonNetwork.CurrentRoom != null && PhotonNetwork.IsMasterClient) PhotonNetwork.CurrentRoom.IsOpen = value; }
        }
        public override bool RoomVisible
        {
            get => PhotonNetwork.CurrentRoom != null && PhotonNetwork.CurrentRoom.IsVisible;
            set { if (PhotonNetwork.CurrentRoom != null && PhotonNetwork.IsMasterClient) PhotonNetwork.CurrentRoom.IsVisible = value; }
        }

        public override string NicknameOf(PlayerId player)
        {
            Player p = PhotonNetwork.CurrentRoom != null ? PhotonNetwork.CurrentRoom.GetPlayer(ToSlot(player)) : null;
            return p != null ? p.NickName : base.NicknameOf(player);
        }

        public override int ToSlot(PlayerId player) => unchecked((int)player.Raw);
        public override PlayerId FromSlot(int slot) => slot > 0 ? new PlayerId((ulong)slot) : PlayerId.None;

        private void RebuildPlayers()
        {
            players.Clear();
            Room room = PhotonNetwork.CurrentRoom;
            if (room != null)
                foreach (KeyValuePair<int, Player> kv in room.Players) players.Add(new PlayerId((ulong)kv.Key));
            players.Sort(ByRaw);
            playersDirty = false;
        }

        // ---------------- 시계 ----------------
        public override double Time => PhotonNetwork.Time;
        public override int Stamp => PhotonNetwork.ServerTimestamp;
        public override float AgeOf(int stamp) => unchecked(PhotonNetwork.ServerTimestamp - stamp) / 1000f;
        public override bool Synced => PhotonNetwork.IsConnectedAndReady;

        // ---------------- 로비 ----------------
        public override bool IsConnected => PhotonNetwork.IsConnected;

        public override string Nickname
        {
            get => PhotonNetwork.NickName;
            set => PhotonNetwork.NickName = value;
        }

        public override void Connect()
        {
            if (!PhotonNetwork.IsConnected) PhotonNetwork.ConnectUsingSettings();
        }

        public override void CreateRoom(RoomSpec spec)
        {
            if (spec == null) return;
            // 처음 게임 값(방 목록에는 안 보임) + 방 목록에 보이는 값
            Hashtable props = spec.InitialState.Count > 0 ? PhotonState.ToPhoton(spec.InitialState) : new Hashtable();
            var listed = new List<string>();
            foreach (KeyValuePair<string, string> kv in spec.Values)
            {
                props[kv.Key] = kv.Value;
                listed.Add(kv.Key);
            }
            props[RoomSpec.NetKey] = NetModes.Photon;
            if (!listed.Contains(RoomSpec.NetKey)) listed.Add(RoomSpec.NetKey);
            var options = new RoomOptions
            {
                MaxPlayers = spec.MaxPlayers,
                IsVisible = spec.IsVisible,
                IsOpen = spec.IsOpen,
                CustomRoomProperties = props,
                CustomRoomPropertiesForLobby = listed.ToArray(),
            };
            PhotonNetwork.CreateRoom(spec.Name, options, TypedLobby.Default);
        }

        public override void JoinRoom(string roomKey) => PhotonNetwork.JoinRoom(roomKey);
        public override void QuickJoin() => PhotonNetwork.JoinRandomRoom();

        public override void LeaveRoom()
        {
            if (PhotonNetwork.InRoom) PhotonNetwork.LeaveRoom();
        }

        public override void SetLobbyValue(string key, string value)
        {
            if (string.IsNullOrEmpty(key) || !PhotonNetwork.IsMasterClient || PhotonNetwork.CurrentRoom == null) return;
            PhotonNetwork.CurrentRoom.SetCustomProperties(new Hashtable { { key, value } });
        }

        public override string GetLobbyValue(string key)
        {
            Room room = PhotonNetwork.CurrentRoom;
            if (room == null || string.IsNullOrEmpty(key) || room.CustomProperties == null) return null;
            return room.CustomProperties.TryGetValue(key, out object v) ? v as string : null;
        }

        // ---------------- 전송 ----------------
        protected override void SendRaw(NetTarget remote, byte[] packet, NetChannel channel)
        {
            RaiseEventOptions options;
            switch (remote.To)
            {
                case NetTarget.Kind.Host:
                    options = ToMaster;
                    break;
                case NetTarget.Kind.Player:
                    oneTarget[0] = ToSlot(remote.Player);
                    options = toOne;
                    break;
                default:
                    options = ToOthers;
                    break;
            }
            SendOptions send = channel == NetChannel.Reliable ? SendOptions.SendReliable : SendOptions.SendUnreliable;
            PhotonNetwork.RaiseEvent(EnvelopeCode, packet, options, send);
        }

        // PUN이 씬 로드 중 메시지를 멈추면(IsMessageQueueRunning = false) 자기 자신에게 보낸 것도 같이 멈춘다 — 예전에는 서버를 돌아온
        // 자기 이벤트도 PUN 큐에서 함께 멈췄다.
        public override void Tick()
        {
            Holding = !PhotonNetwork.IsMessageQueueRunning;
            base.Tick();
        }

        public void OnEvent(EventData photonEvent)
        {
            if (photonEvent.Code != EnvelopeCode || photonEvent.Sender <= 0) return;
            if (!(photonEvent.CustomData is byte[] packet)) return;
            Receive(new PlayerId((ulong)photonEvent.Sender), packet);
        }

        protected override void OnDispose()
        {
            if (listening) PhotonNetwork.RemoveCallbackTarget(this);
        }

        // ---------------- PUN 콜백 → 감싸는 층 이벤트 ----------------
        public void OnPlayerEnteredRoom(Player newPlayer)
        {
            playersDirty = true;
            RaisePlayerJoined(new PlayerId((ulong)newPlayer.ActorNumber));
        }

        public void OnPlayerLeftRoom(Player otherPlayer)
        {
            playersDirty = true;
            RaisePlayerLeft(new PlayerId((ulong)otherPlayer.ActorNumber));
        }

        public void OnMasterClientSwitched(Player newMasterClient)
        {
            PlayerId previous = lastHost;
            lastHost = new PlayerId((ulong)newMasterClient.ActorNumber);
            RaiseHostChanged(previous, lastHost);
        }

        public void OnRoomPropertiesUpdate(Hashtable propertiesThatChanged) => (State as PhotonState)?.OnRoomPropertiesUpdate(propertiesThatChanged);
        public void OnPlayerPropertiesUpdate(Player targetPlayer, Hashtable changedProps) => (State as PhotonState)?.OnPlayerPropertiesUpdate(targetPlayer, changedProps);

        public void OnJoinedRoom()
        {
            playersDirty = true;
            lastHost = Host;
            RaiseJoined();
        }

        public void OnLeftRoom()
        {
            playersDirty = true;
            lastHost = PlayerId.None;
            RaiseLeft();
        }

        public void OnCreateRoomFailed(short returnCode, string message) => RaiseJoinFailed(LobbyFailure.CreateFailed, returnCode + ": " + message);
        public void OnJoinRoomFailed(short returnCode, string message) => RaiseJoinFailed(LobbyFailure.JoinFailed, returnCode + ": " + message);
        public void OnJoinRandomFailed(short returnCode, string message) => RaiseJoinFailed(LobbyFailure.NoRoomAvailable, returnCode + ": " + message);
        public void OnCreatedRoom() { }
        public void OnFriendListUpdate(List<FriendInfo> friendList) { }

        // 로비에 새로 들어가면 Photon이 전체 목록을 다시 보낸다 — 옛 목록을 비운다
        public void OnJoinedLobby() => roomCache.Clear();

        public void OnLeftLobby()
        {
            roomCache.Clear();
        }

        public void OnRoomListUpdate(List<RoomInfo> roomInfos)
        {
            for (int i = 0; i < roomInfos.Count; i++)
            {
                RoomInfo info = roomInfos[i];
                if (info.RemovedFromList)
                {
                    roomCache.Remove(info.Name);
                    continue;
                }
                string mode = info.CustomProperties != null && info.CustomProperties.TryGetValue(RoomSpec.NetKey, out object m) ? m as string : NetModes.Photon;
                roomCache[info.Name] = new RoomListing(info.Name, info.Name, info.PlayerCount, info.MaxPlayers, info.IsOpen, mode);
            }
            roomList.Clear();
            roomList.AddRange(roomCache.Values);
            RaiseRoomListUpdated(roomList);
        }

        public void OnLobbyStatisticsUpdate(List<TypedLobbyInfo> lobbyStatistics) { }
    }
}
