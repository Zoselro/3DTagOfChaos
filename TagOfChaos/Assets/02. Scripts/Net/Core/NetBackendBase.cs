using System;
using System.Collections.Generic;

namespace TagOfChaos.Networking
{
    // 모든 네트워크 방식의 공통 부모(§115.4.3, 템플릿 메서드).
    // 공통 흐름(패킷 머리 붙이기 · 자기 자신에게 전달 · 보류 큐 · 분배 · 이벤트 알림)은 여기서 하고,
    // 하위 클래스(Photon·Steam·Local)는 '실제로 보내기(SendRaw)/꺼내기(PollRaw)'와 세션·시계·로비 값만 채운다.
    public abstract class NetBackendBase : INetBackend
    {
        private readonly MessageRouter router = new MessageRouter();
        private readonly Queue<Inbound> held = new Queue<Inbound>();
        private readonly Queue<byte[]> toSelf = new Queue<byte[]>();
        private bool holding;
        private bool disposed;
        private INetState state;

        private readonly struct Inbound
        {
            public readonly PlayerId From;
            public readonly byte[] Packet;

            public Inbound(PlayerId from, byte[] packet)
            {
                From = from;
                Packet = packet;
            }
        }

        public abstract string Name { get; }

        // ---------------- 공유 상태 ----------------
        // 처음 쓰일 때 만든다. 방에 들어가거나 메시지가 오기 전에 반드시 만들어 둔다(상태 저장소가 입장·메시지를 놓치지 않게).
        public INetState State => state ?? (state = CreateState());

        // 기본은 방장 복제 저장소. 서버가 상태를 들고 있는 방식(Photon)은 자기 저장소로 바꾼다.
        protected virtual INetState CreateState() => new ReplicatedState(this);

        // §115 S5 씬 동기화 — 기본은 공유 상태 방식. Photon은 PUN LoadLevel 방식으로 바꾼다.
        private ISceneSync scenes;
        public ISceneSync Scenes => scenes ?? (scenes = CreateSceneSync());
        protected virtual ISceneSync CreateSceneSync() => new ReplicatedSceneSync(this);

        private void EnsureState()
        {
            if (state == null) state = CreateState();
        }

        // ---------------- 세션 ----------------
        public abstract bool InRoom { get; }
        public abstract PlayerId Local { get; }
        public abstract PlayerId Host { get; }
        public virtual bool IsHost => InRoom && Local.IsValid && Local == Host;
        public abstract IReadOnlyList<PlayerId> Players { get; }
        public abstract NetCapabilities Capabilities { get; }
        public abstract bool RequestHostTransfer(PlayerId to);
        public virtual bool IsOffline => false;
        public virtual bool ForceDisconnect(PlayerId player) => false;
        public virtual string UserIdOf(PlayerId player) => player.ToString();

        // §115 S7 지금 방 정보 — 방식마다 바꾼다(기본은 기억만)
        private int roomMax = 10;
        private bool roomOpen = true, roomVisible = true;
        public virtual string RoomName => InRoom ? GetLobbyValue("name") ?? string.Empty : string.Empty;
        public virtual int RoomMaxPlayers { get => roomMax; set => roomMax = value; }
        public virtual bool RoomOpen { get => roomOpen; set => roomOpen = value; }
        public virtual bool RoomVisible { get => roomVisible; set => roomVisible = value; }
        public virtual string NicknameOf(PlayerId player) => player == Local ? Nickname : "Player " + ToSlot(player);
        public virtual bool ClaimHost() => false; // Steam·Local: 방장만 넘길 수 있다(새 방장이 정책대로 넘긴다)
        public abstract int ToSlot(PlayerId player);
        public abstract PlayerId FromSlot(int slot);

        public event Action<PlayerId> PlayerJoined;
        public event Action<PlayerId> PlayerLeft;
        public event Action<PlayerId, PlayerId> HostChanged;

        protected void RaisePlayerJoined(PlayerId player)
        {
            EnsureState();
            PlayerJoined?.Invoke(player);
        }
        protected void RaisePlayerLeft(PlayerId player) => PlayerLeft?.Invoke(player);
        protected void RaiseHostChanged(PlayerId previous, PlayerId next) => HostChanged?.Invoke(previous, next);

        // ---------------- 시계 ----------------
        public abstract double Time { get; }
        public abstract int Stamp { get; }
        public virtual float AgeOf(int stamp) => unchecked(Stamp - stamp) / 1000f;
        public abstract bool Synced { get; }

        // ---------------- 로비 ----------------
        public abstract bool IsConnected { get; }
        public abstract void Connect();
        public abstract string Nickname { get; set; }
        public abstract void CreateRoom(RoomSpec spec);
        public abstract void JoinRoom(string roomKey);
        public abstract void QuickJoin();
        public abstract void LeaveRoom();
        public abstract void SetLobbyValue(string key, string value);
        public abstract string GetLobbyValue(string key);

        public event Action<IReadOnlyList<RoomListing>> RoomListUpdated;
        public event Action Joined;
        public event Action<LobbyFailure, string> JoinFailed;
        public event Action Left;

        protected void RaiseRoomListUpdated(IReadOnlyList<RoomListing> rooms) => RoomListUpdated?.Invoke(rooms);
        protected void RaiseJoined()
        {
            EnsureState();
            Joined?.Invoke();
        }
        protected void RaiseJoinFailed(LobbyFailure kind, string reason) => JoinFailed?.Invoke(kind, reason);
        // protected void RaiseLeft() => Left?.Invoke();
        // Request1127 R3: 방을 나가면 보류해 둔 메시지가 다음 방으로 새지 않게 버린다(보류도 끈다 — 풀어서 처리하지 않는다)
        protected void RaiseLeft()
        {
            ClearHeld();
            Left?.Invoke();
        }

        // 들어가다 실패했거나 방을 나갔다: 보류 큐를 처리하지 않고 비운다
        protected void ClearHeld()
        {
            holding = false;
            held.Clear();
        }

        // ---------------- 메시지(공통 구현) ----------------
        public void Register(byte code, IMessageHandler handler) => router.Add(code, handler);
        public void Unregister(byte code, IMessageHandler handler) => router.Remove(code, handler);

        // 패킷 = [코드 1바이트][본문]. 받는 사람 중 자기 자신은 네트워크를 거치지 않고 다음 Tick에 전달한다.
        // 바로 부르지 않는 이유: 예전 Photon ReceiverGroup.All은 서버를 돌아 나중에 도착했다 — 같은 호출 안에서
        // 처리기가 다시 불려 상태가 꼬이는 일(재진입)을 막고 타이밍도 예전과 비슷하게 둔다. 방 밖에서는 아무것도 보내지 않는다.
        public void Send(NetTarget to, byte code, NetWriter payload, NetChannel channel)
        {
            if (disposed || !InRoom) return;
            int length = payload == null ? 0 : payload.Length;
            var packet = new byte[1 + length];
            packet[0] = code;
            if (length > 0) Buffer.BlockCopy(payload.Buffer, 0, packet, 1, length);

            bool deliverLocal;
            bool sendRemote;
            NetTarget remote = to;
            switch (to.To)
            {
                case NetTarget.Kind.Host:
                    deliverLocal = IsHost;
                    sendRemote = !deliverLocal;
                    break;
                case NetTarget.Kind.All:
                    deliverLocal = true;
                    sendRemote = true;
                    remote = NetTarget.Others;
                    break;
                case NetTarget.Kind.Others:
                    deliverLocal = false;
                    sendRemote = true;
                    break;
                default:
                    deliverLocal = to.Player == Local;
                    sendRemote = !deliverLocal && to.Player.IsValid;
                    break;
            }

            if (sendRemote) SendRaw(remote, packet, channel);
            if (deliverLocal) toSelf.Enqueue(packet);
        }

        public bool Holding
        {
            get => holding;
            set
            {
                if (holding == value) return;
                holding = value;
                if (!holding) ReleaseHeld();
            }
        }

        public virtual void Tick()
        {
            if (disposed) return;
            int count = toSelf.Count; // 이번 Tick 전에 쌓인 것만(처리 중에 보낸 것은 다음 Tick)
            for (int i = 0; i < count && toSelf.Count > 0; i++) Receive(Local, toSelf.Dequeue());
            PollRaw();
            if (state is INetTickable tickable) tickable.Tick();
            if (scenes is INetTickable sceneTick) sceneTick.Tick();
        }

        // 하위 클래스가 받은 패킷을 넘긴다(보류 중이면 쌓아 두었다가 순서대로 푼다)
        protected void Receive(PlayerId from, byte[] packet)
        {
            if (packet == null || packet.Length == 0) return;
            EnsureState();
            if (holding)
            {
                held.Enqueue(new Inbound(from, packet));
                return;
            }
            Dispatch(from, packet);
        }

        private void ReleaseHeld()
        {
            while (!holding && held.Count > 0)
            {
                Inbound m = held.Dequeue();
                Dispatch(m.From, m.Packet);
            }
        }

        private void Dispatch(PlayerId from, byte[] packet)
        {
            var body = new NetReader(packet, 1, packet.Length - 1);
            var context = new MessageContext(from, from.IsValid && from == Host, from == Local, packet[0]);
            router.Dispatch(packet[0], context, body);
        }

        // 시험·로그용
        public int HeldCount => held.Count;
        public int HandlerCount(byte code) => router.CountFor(code);

        // remote는 Host(원격 방장) / Others / Player(원격 한 명) 중 하나다. 자기 자신은 이미 빠져 있다.
        protected abstract void SendRaw(NetTarget remote, byte[] packet, NetChannel channel);

        protected virtual void PollRaw() { }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            held.Clear();
            toSelf.Clear();
            OnDispose();
        }

        protected virtual void OnDispose() { }

        // Request1127 R4: 프로그램이 끝난다(에디터 Play 끝 포함 — Application.quitting). 아직 게임 개체들이 정리되기 전이므로
        // 백엔드를 닫지는 않고, 방식마다 남에게 보이는 흔적만 정리한다(Steam: 로비 나가기). Net이 한 번 부른다.
        internal void NotifyQuitting()
        {
            if (!disposed) OnQuitting();
        }

        protected virtual void OnQuitting() { }
    }
}
