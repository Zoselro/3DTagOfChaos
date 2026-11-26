using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace TagOfChaos.Networking
{
    // 네트워크 없이 같은 프로세스 안에서 여러 가짜 플레이어를 잇는 방(§115.2 LocalBackend).
    // 자동 시험(계약 시험)과 혼자 하는 오프라인 확인에 쓴다. 방장은 가장 먼저 들어온 사람이고, 나가면 그다음 사람이 이어받는다.
    public sealed class LocalHub
    {
        private readonly List<LocalBackend> members = new List<LocalBackend>();
        private readonly List<PlayerId> ids = new List<PlayerId>();
        private readonly Dictionary<string, string> lobbyValues = new Dictionary<string, string>();
        private readonly Stopwatch watch = Stopwatch.StartNew();
        private ulong nextId = 1;
        private LocalBackend host;

        public string Name = "Local";
        public int MaxPlayers = 16;
        public bool IsOpen = true;

        public double Time => watch.Elapsed.TotalSeconds;
        public IReadOnlyList<PlayerId> Members => ids;
        public PlayerId HostId => host != null ? host.Local : PlayerId.None;

        internal PlayerId NextId() => new PlayerId(nextId++);

        internal bool Join(LocalBackend peer)
        {
            if (members.Contains(peer)) return true;
            if (!IsOpen || members.Count >= MaxPlayers) return false;
            members.Add(peer);
            ids.Add(peer.Local);
            if (host == null) host = peer;
            for (int i = 0; i < members.Count; i++)
                if (members[i] != peer) members[i].OnPeerJoined(peer.Local);
            return true;
        }

        internal void Leave(LocalBackend peer)
        {
            int index = members.IndexOf(peer);
            if (index < 0) return;
            members.RemoveAt(index);
            ids.RemoveAt(index);
            for (int i = 0; i < members.Count; i++) members[i].OnPeerLeft(peer.Local);
            if (host != peer) return;
            host = members.Count > 0 ? members[0] : null;
            if (host == null) return;
            for (int i = 0; i < members.Count; i++) members[i].OnHostSwitched(peer.Local, host.Local);
        }

        internal bool Transfer(LocalBackend by, PlayerId to)
        {
            if (by != host || to == host.Local) return false;
            LocalBackend target = null;
            for (int i = 0; i < members.Count; i++)
                if (members[i].Local == to) target = members[i];
            if (target == null) return false;
            PlayerId previous = host.Local;
            host = target;
            for (int i = 0; i < members.Count; i++) members[i].OnHostSwitched(previous, to);
            return true;
        }

        internal void Deliver(LocalBackend from, NetTarget remote, byte[] packet)
        {
            for (int i = 0; i < members.Count; i++)
            {
                LocalBackend m = members[i];
                if (m == from) continue;
                bool match;
                switch (remote.To)
                {
                    case NetTarget.Kind.Host: match = m == host; break;
                    case NetTarget.Kind.Player: match = m.Local == remote.Player; break;
                    default: match = true; break;
                }
                if (match) m.Enqueue(from.Local, packet);
            }
        }

        internal void SetValue(string key, string value) => lobbyValues[key] = value;
        internal string GetValue(string key) => key != null && lobbyValues.TryGetValue(key, out string v) ? v : null;
    }

    public sealed class LocalBackend : NetBackendBase
    {
        private static readonly IReadOnlyList<PlayerId> NoPlayers = new PlayerId[0];

        private readonly LocalHub hub;
        private readonly PlayerId id;
        private readonly Queue<KeyValuePair<PlayerId, byte[]>> inbox = new Queue<KeyValuePair<PlayerId, byte[]>>();
        private bool joined;
        private bool connected;
        private string nickname = "Player";
        private NetProps initialState;

        public LocalBackend() : this(new LocalHub()) { }

        public LocalBackend(LocalHub hub)
        {
            this.hub = hub ?? throw new ArgumentNullException(nameof(hub));
            id = hub.NextId();
        }

        public LocalHub Hub => hub;
        public int InboxCount => inbox.Count;

        public override string Name => NetModes.Local;

        // §115 S7 지금 방 정보(허브가 들고 있다)
        public override string RoomName => joined ? hub.Name : string.Empty;
        public override int RoomMaxPlayers { get => hub.MaxPlayers; set { if (IsHost) hub.MaxPlayers = value; } }
        public override bool RoomOpen { get => hub.IsOpen; set { if (IsHost) hub.IsOpen = value; } }

        // ---------------- 세션 ----------------
        public override bool InRoom => joined;
        public override PlayerId Local => id;
        public override PlayerId Host => joined ? hub.HostId : PlayerId.None;
        public override IReadOnlyList<PlayerId> Players => joined ? hub.Members : NoPlayers;
        public override NetCapabilities Capabilities => NetCapabilities.MultiWindowSameAccount;
        public override bool RequestHostTransfer(PlayerId to) => joined && hub.Transfer(this, to);
        public override int ToSlot(PlayerId player) => unchecked((int)player.Raw);
        public override PlayerId FromSlot(int slot) => slot > 0 ? new PlayerId((ulong)slot) : PlayerId.None;

        // ---------------- 시계 ----------------
        public override double Time => hub.Time;
        public override int Stamp => unchecked((int)(long)(hub.Time * 1000.0));
        public override bool Synced => true;

        // ---------------- 로비 ----------------
        public override bool IsConnected => connected;

        public override string Nickname
        {
            get => nickname;
            set => nickname = string.IsNullOrEmpty(value) ? nickname : value;
        }

        public override void Connect()
        {
            connected = true;
            RaiseRoomListUpdated(new[] { new RoomListing("local", hub.Name, hub.Members.Count, hub.MaxPlayers, hub.IsOpen, NetModes.Local) });
        }

        public override void CreateRoom(RoomSpec spec)
        {
            if (spec != null && hub.Members.Count == 0)
            {
                if (!string.IsNullOrEmpty(spec.Name)) hub.Name = spec.Name;
                hub.MaxPlayers = spec.MaxPlayers;
                hub.IsOpen = spec.IsOpen;
                foreach (KeyValuePair<string, string> kv in spec.Values) hub.SetValue(kv.Key, kv.Value);
                hub.SetValue(RoomSpec.NetKey, NetModes.Local);
                if (spec.InitialState.Count > 0) initialState = new NetProps(spec.InitialState);
            }
            JoinInternal();
        }

        public override void JoinRoom(string roomKey) => JoinInternal();
        public override void QuickJoin() => JoinInternal();

        public override void LeaveRoom()
        {
            if (!joined) return;
            joined = false;
            inbox.Clear();
            hub.Leave(this);
            RaiseLeft();
        }

        public override void SetLobbyValue(string key, string value)
        {
            if (IsHost && !string.IsNullOrEmpty(key)) hub.SetValue(key, value);
        }

        public override string GetLobbyValue(string key) => hub.GetValue(key);

        private void JoinInternal()
        {
            if (joined) return;
            connected = true;
            if (!hub.Join(this))
            {
                RaiseJoinFailed(LobbyFailure.JoinFailed, "Room is full or closed");
                return;
            }
            joined = true;
            if (initialState != null && IsHost) State.SetRoom(initialState); // 방을 만든 사람이 처음 게임 값을 쓴다
            initialState = null;
            RaiseJoined();
        }

        // ---------------- 전송 ----------------
        protected override void SendRaw(NetTarget remote, byte[] packet, NetChannel channel) => hub.Deliver(this, remote, packet);

        protected override void PollRaw()
        {
            int count = inbox.Count; // 이번 프레임에 와 있던 것만(처리 중에 새로 온 것은 다음 Tick)
            for (int i = 0; i < count && inbox.Count > 0; i++)
            {
                KeyValuePair<PlayerId, byte[]> m = inbox.Dequeue();
                Receive(m.Key, m.Value);
            }
        }

        internal void Enqueue(PlayerId from, byte[] packet)
        {
            if (joined) inbox.Enqueue(new KeyValuePair<PlayerId, byte[]>(from, packet));
        }

        internal void OnPeerJoined(PlayerId player) => RaisePlayerJoined(player);
        internal void OnPeerLeft(PlayerId player) => RaisePlayerLeft(player);
        internal void OnHostSwitched(PlayerId previous, PlayerId next) => RaiseHostChanged(previous, next);

        protected override void OnDispose() => LeaveRoom();
    }
}
