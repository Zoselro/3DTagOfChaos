using System;
using System.Collections.Generic;
using UnityEngine;

namespace TagOfChaos.Networking
{
    // 방장이 복제하는 공유 상태(§115.4.5). 서버가 없는 방식(Steam P2P·Local)에서 방 속성을 대신한다.
    // - 방장이 쓰면: 자기 사본에 바로 반영하고 "바뀐 칸(Delta)"을 모두에게 보낸다. 판 번호(revision)를 하나 올린다.
    // - 클라이언트가 쓰면: 방장에게 "쓰기 요청"을 보낸다. 방장이 Policy로 걸러(본인 키만, 방장 키는 거절) 반영·전파한다.
    // - 늦게 들어온 사람: 방장이 전체 스냅숏을 보낸다(Photon 서버가 대신 들고 있던 일, 습관 7). 판 번호가 끊기면 스냅숏을 다시 요청한다.
    // - 모든 화면이 전체 사본을 들고 있다. 방장이 바뀌면 새 방장이 모두의 판 번호를 모아 가장 최신 사본을 이어받는다(HostMigration, §115 S5).
    public sealed class ReplicatedState : INetState, INetTickable
    {
        private const byte KindRoom = 0;
        private const byte KindPlayer = 1;

        private readonly INetBackend net;
        private readonly NetProps room = new NetProps();
        private readonly Dictionary<PlayerId, NetProps> players = new Dictionary<PlayerId, NetProps>();
        private readonly Queue<Change> events = new Queue<Change>();
        private readonly NetWriter writer = new NetWriter(1024);
        private readonly NetWriter patches = new NetWriter(1024);
        private readonly NetWriter scratch = new NetWriter(512);
        private int revision;
        private bool hasSnapshot;
        private readonly HostMigration migration;

        internal bool IgnoreDeltas; // 시험용: 마지막 변경을 놓친 사본을 만든다

        private readonly struct Change
        {
            public readonly bool IsRoom;
            public readonly PlayerId Player;
            public readonly NetProps Values;

            public Change(bool isRoom, PlayerId player, NetProps values)
            {
                IsRoom = isRoom;
                Player = player;
                Values = values;
            }
        }

        public event Action<IReadOnlyDictionary<string, object>> RoomChanged;
        public event Action<PlayerId, IReadOnlyDictionary<string, object>> PlayerChanged;

        public IStateWritePolicy Policy { get; set; }

        public int Revision => revision;
        public int SnapshotsSent { get; private set; } // 시험·로그용
        public int RejectedWrites { get; private set; }
        public int PatchedValues { get; private set; }  // §115 S2b 바뀐 부분만 보낸 값 수
        public long BytesSaved { get; private set; }    // 통째로 보냈을 때보다 줄인 바이트(한 사람 몫)
        public int PatchMismatches { get; private set; } // 직전 값이 달라 덧대지 못한 횟수(→ 스냅숏)
        public HostMigration Migration => migration;     // §115 S5 방장 이전(시험·로그용)

        public ReplicatedState(INetBackend net)
        {
            this.net = net ?? throw new ArgumentNullException(nameof(net));
            net.Register(NetInternalCodes.StateDelta, new DelegateHandler(OnDelta));
            net.Register(NetInternalCodes.StateSnapshot, new DelegateHandler(OnSnapshot));
            net.Register(NetInternalCodes.StateWriteRequest, new DelegateHandler(OnWriteRequest));
            net.Register(NetInternalCodes.StateSnapshotRequest, new DelegateHandler(OnSnapshotRequest));
            net.PlayerJoined += OnPlayerJoined;
            net.PlayerLeft += OnPlayerLeft;
            net.Joined += OnJoined;
            net.Left += OnLeft;
            migration = new HostMigration(net, this);
        }

        // ---------------- 읽기 ----------------

        public bool TryGetRoom(string key, out object value)
        {
            value = null;
            return key != null && room.TryGetValue(key, out value);
        }

        public bool TryGetPlayer(PlayerId player, string key, out object value)
        {
            value = null;
            return key != null && players.TryGetValue(player, out NetProps props) && props.TryGetValue(key, out value);
        }

        public NetProps RoomSnapshot() => new NetProps(room);

        public NetProps PlayerSnapshot(PlayerId player) =>
            players.TryGetValue(player, out NetProps props) ? new NetProps(props) : new NetProps();

        // ---------------- 쓰기 ----------------

        public void SetRoom(NetProps values)
        {
            if (values == null || values.Count == 0 || !net.InRoom) return;
            if (net.IsHost)
            {
                Broadcast(KindRoom, PlayerId.None, values); // 반영 전에 — 직전 값과 비교해 바뀐 부분만 보낸다(S2b)
                Apply(true, PlayerId.None, values);
            }
            else SendWriteRequest(KindRoom, PlayerId.None, values);
        }

        public void SetPlayer(PlayerId player, NetProps values)
        {
            if (values == null || values.Count == 0 || !net.InRoom || !player.IsValid) return;
            if (net.IsHost)
            {
                Broadcast(KindPlayer, player, values);
                Apply(false, player, values);
            }
            else SendWriteRequest(KindPlayer, player, values);
        }

        public void ForgetLocal(string key)
        {
            if (key != null && players.TryGetValue(net.Local, out NetProps props)) props.Remove(key);
        }

        // ---------------- 반영·알림 ----------------

        private void Apply(bool isRoom, PlayerId player, NetProps values)
        {
            NetProps target = isRoom ? room : PropsOf(player);
            foreach (KeyValuePair<string, object> kv in values)
            {
                if (kv.Value == null) target.Remove(kv.Key);
                else target[kv.Key] = kv.Value;
            }
            events.Enqueue(new Change(isRoom, player, new NetProps(values)));
        }

        private NetProps PropsOf(PlayerId player)
        {
            if (!players.TryGetValue(player, out NetProps props)) players[player] = props = new NetProps();
            return props;
        }

        // 바뀜 알림은 Tick에서 — 쓰는 쪽의 호출 안에서 처리기가 다시 불리는 재진입을 막고, Photon의 비동기 알림과 같은 순서를 지킨다.
        public void Tick()
        {
            migration.Tick();
            int count = events.Count;
            for (int i = 0; i < count && events.Count > 0; i++)
            {
                Change c = events.Dequeue();
                try
                {
                    if (c.IsRoom) RoomChanged?.Invoke(c.Values);
                    else PlayerChanged?.Invoke(c.Player, c.Values);
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }
            }
        }

        // ---------------- 보내기 ----------------

        // 바뀐 칸 = [판 번호][종류][플레이어][그대로 보내는 값들][덧대기 수][(키, 덧대기)…]. 큰 바이트 값은 직전 값과의 차이만(S2b).
        // 반드시 반영(Apply) 전에 부른다 — 저장소의 지금 값이 "직전 값"이다.
        private void Broadcast(byte kind, PlayerId player, NetProps values)
        {
            revision++;
            NetProps current = kind == KindRoom ? room : (players.TryGetValue(player, out NetProps p) ? p : null);
            var plain = new NetProps();
            int patchCount = 0;
            patches.Reset();
            foreach (KeyValuePair<string, object> kv in values)
            {
                if (kv.Value is byte[] next && current != null && current.TryGetValue(kv.Key, out object before) && before is byte[] previous)
                {
                    scratch.Reset();
                    if (BlobPatch.TryWrite(scratch, previous, next))
                    {
                        patches.WriteString(kv.Key);
                        patches.WriteBytes(scratch.Buffer, 0, scratch.Length);
                        patchCount++;
                        PatchedValues++;
                        BytesSaved += next.Length - scratch.Length;
                        continue;
                    }
                }
                plain[kv.Key] = kv.Value;
            }
            writer.Reset();
            writer.WriteInt(revision);
            writer.WriteByte(kind);
            player.Write(writer);
            NetObjectCodec.Write(writer, plain);
            writer.WriteInt(patchCount);
            writer.WriteBytes(patches.Buffer, 0, patches.Length);
            net.Send(NetTarget.Others, NetInternalCodes.StateDelta, writer, NetChannel.Reliable);
        }

        private void SendWriteRequest(byte kind, PlayerId player, NetProps values)
        {
            writer.Reset();
            writer.WriteByte(kind);
            player.Write(writer);
            NetObjectCodec.Write(writer, values);
            net.Send(NetTarget.Host, NetInternalCodes.StateWriteRequest, writer, NetChannel.Reliable);
        }

        internal void SendSnapshot(NetTarget to)
        {
            writer.Reset();
            WriteSnapshot(writer);
            net.Send(to, NetInternalCodes.StateSnapshot, writer, NetChannel.Reliable);
            SnapshotsSent++;
        }

        // 스냅숏 내용 = [판 번호][방 값][플레이어 수][(플레이어, 값)…] — 늦게 들어온 사람·방장 이전(HostMigration)이 같이 쓴다
        internal void WriteSnapshot(NetWriter w)
        {
            w.WriteInt(revision);
            NetObjectCodec.Write(w, room);
            w.WriteInt(players.Count);
            foreach (KeyValuePair<PlayerId, NetProps> kv in players)
            {
                kv.Key.Write(w);
                NetObjectCodec.Write(w, kv.Value);
            }
        }

        // private void SendSnapshot(NetTarget to) — 예전 몸통(내용 쓰기는 WriteSnapshot으로 뺐다)
        // private void SendSnapshotOld(NetTarget to)
        // {
        //     writer.Reset();
        //     writer.WriteInt(revision);
        //     NetObjectCodec.Write(writer, room);
        //     writer.WriteInt(players.Count);
        //     foreach (KeyValuePair<PlayerId, NetProps> kv in players)
        //     {
        //         kv.Key.Write(writer);
        //         NetObjectCodec.Write(writer, kv.Value);
        //     }
        //     net.Send(to, NetInternalCodes.StateSnapshot, writer, NetChannel.Reliable);
        //     SnapshotsSent++;
        // }

        private void RequestSnapshot()
        {
            writer.Reset();
            writer.WriteInt(revision);
            net.Send(NetTarget.Host, NetInternalCodes.StateSnapshotRequest, writer, NetChannel.Reliable);
        }

        // ---------------- 받기 ----------------

        private void OnDelta(in MessageContext ctx, NetReader body)
        {
            if (!ctx.FromHost || net.IsHost || IgnoreDeltas) return; // 방장만 보낸다(위조 방지)
            int rev = body.ReadInt();
            byte kind = body.ReadByte();
            PlayerId player = PlayerId.Read(body);
            if (!(NetObjectCodec.Read(body) is NetProps values)) return;
            int patchCount = body.ReadInt();
            if (patchCount < 0 || patchCount > 4096) throw new NetReadException("Bad patch count " + patchCount);
            bool mismatch = false;
            NetProps current = kind == KindRoom ? room : (players.TryGetValue(player, out NetProps p) ? p : null);
            for (int i = 0; i < patchCount; i++)
            {
                string key = body.ReadString();
                byte[] previous = current != null && current.TryGetValue(key, out object before) ? before as byte[] : null;
                byte[] next = BlobPatch.Read(body, previous); // 끝까지 읽어야 다음 칸을 읽을 수 있으므로 어긋나도 읽고 버린다
                if (next != null) values[key] = next;
                else { mismatch = true; PatchMismatches++; }
            }
            bool gap = hasSnapshot && rev != revision + 1;
            revision = rev;
            if (values.Count > 0) Apply(kind == KindRoom, player, values);
            if (gap || mismatch || !hasSnapshot) RequestSnapshot(); // 빠진 칸·덧대기 어긋남이 있으면 전체를 다시 받는다
        }

        private void OnSnapshot(in MessageContext ctx, NetReader body)
        {
            if (!ctx.FromHost || net.IsHost) return;
            AdoptSnapshot(body);
        }

        // 스냅숏으로 통째로 바꾼다(받는 사람, 또는 더 최신 사본을 받아 온 새 방장)
        internal void AdoptSnapshot(NetReader body)
        {
            int rev = body.ReadInt();
            if (!(NetObjectCodec.Read(body) is NetProps newRoom)) return;
            int count = body.ReadInt();
            if (count < 0 || count > 256) throw new NetReadException("Bad player count " + count);
            var newPlayers = new Dictionary<PlayerId, NetProps>();
            for (int i = 0; i < count; i++)
            {
                PlayerId p = PlayerId.Read(body);
                if (NetObjectCodec.Read(body) is NetProps props) newPlayers[p] = props;
            }

            Replace(true, PlayerId.None, room, newRoom);
            foreach (KeyValuePair<PlayerId, NetProps> kv in newPlayers) Replace(false, kv.Key, PropsOf(kv.Key), kv.Value);
            revision = rev;
            hasSnapshot = true;
        }

        // 바뀐 값과 사라진 값(null)을 알림에 담아 통째로 바꾼다
        private void Replace(bool isRoom, PlayerId player, NetProps current, NetProps next)
        {
            var change = new NetProps();
            foreach (KeyValuePair<string, object> kv in current)
                if (!next.ContainsKey(kv.Key)) change[kv.Key] = null;
            foreach (KeyValuePair<string, object> kv in next) change[kv.Key] = kv.Value;
            current.Clear();
            foreach (KeyValuePair<string, object> kv in next) current[kv.Key] = kv.Value;
            if (change.Count > 0) events.Enqueue(new Change(isRoom, player, change));
        }

        private void OnWriteRequest(in MessageContext ctx, NetReader body)
        {
            if (!net.IsHost) return;
            byte kind = body.ReadByte();
            PlayerId target = PlayerId.Read(body);
            if (!(NetObjectCodec.Read(body) is NetProps values)) return;
            var allowed = new NetProps();
            foreach (KeyValuePair<string, object> kv in values)
            {
                bool ok = kind == KindRoom
                    ? Policy == null || Policy.CanWriteRoom(ctx.From, net.Host, kv.Key)
                    : Policy == null || Policy.CanWritePlayer(ctx.From, net.Host, target, kv.Key);
                if (ok) allowed[kv.Key] = kv.Value;
                else RejectedWrites++;
            }
            if (allowed.Count < values.Count)
                Debug.LogWarning("[NetState] Rejected " + (values.Count - allowed.Count) + " key(s) written by " + ctx.From + (kind == KindRoom ? " to the room." : " to player " + target + "."));
            if (allowed.Count == 0) return;
            Broadcast(kind, target, allowed); // 반영 전에(직전 값과 비교)
            Apply(kind == KindRoom, target, allowed);
        }

        private void OnSnapshotRequest(in MessageContext ctx, NetReader body)
        {
            if (net.IsHost && ctx.From.IsValid && !ctx.IsLocal) SendSnapshot(NetTarget.Only(ctx.From));
        }

        // ---------------- 세션 ----------------

        private void OnPlayerJoined(PlayerId player)
        {
            if (net.IsHost) SendSnapshot(NetTarget.Only(player));
        }

        private void OnPlayerLeft(PlayerId player)
        {
            if (!players.TryGetValue(player, out NetProps props)) return;
            players.Remove(player);
            var gone = new NetProps();
            foreach (KeyValuePair<string, object> kv in props) gone[kv.Key] = null;
            if (gone.Count > 0) events.Enqueue(new Change(false, player, gone));
        }

        private void OnJoined()
        {
            hasSnapshot = net.IsHost;
            if (!net.IsHost) RequestSnapshot();
        }

        private void OnLeft()
        {
            room.Clear();
            players.Clear();
            events.Clear();
            revision = 0;
            hasSnapshot = false;
        }
    }
}
