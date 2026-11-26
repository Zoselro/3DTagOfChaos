using System.Collections.Generic;
using System.Diagnostics;

namespace TagOfChaos.Networking
{
    // 방장 이전(§115.4.9, S5) — 서버가 없는 방식(Steam·Local)의 ReplicatedState용. Photon은 서버가 방 속성을 들고 있어 쓰지 않는다.
    // 방장이 바뀌면 모든 PC가 자기 사본의 판 번호를 새 방장에게 알린다(Report). 새 방장은 CollectSeconds 동안(또는 모두 알릴 때까지) 모아
    //  - 자기 사본이 가장 최신이면 그대로 모두에게 스냅숏을 보내 맞추고,
    //  - 다른 사람이 더 최신이면 그 사람에게 받아 와(Pull → Push) 이어받은 뒤 모두에게 보낸다.
    // 옛 방장이 마지막 변경을 일부에게만 보내고 나갔어도 그 변경이 사라지지 않는다. 게임 쪽 이어받기(EscapeAuthority.Adopt)는 원래 0.5초를
    // 기다리므로 그 사이에 끝난다.
    public sealed class HostMigration
    {
        public const double CollectSeconds = 0.5;
        public const double PullTimeoutSeconds = 2.0;
        private const byte KindReport = 0;
        private const byte KindPull = 1;
        private const byte KindPush = 2;

        private readonly INetBackend net;
        private readonly ReplicatedState state;
        private readonly NetWriter writer = new NetWriter(256);
        private readonly Stopwatch watch = Stopwatch.StartNew();
        private readonly HashSet<PlayerId> reported = new HashSet<PlayerId>();

        private bool collecting;
        private double deadline;
        private int bestRevision;
        private PlayerId bestFrom;
        private PlayerId pullingFrom;
        private double pullDeadline;

        public int Reports { get; private set; }   // 시험·로그용
        public int Pulls { get; private set; }
        public int Completed { get; private set; }
        public bool Busy => collecting || pullingFrom.IsValid;
        public PlayerId LastSource { get; private set; }

        internal HostMigration(INetBackend net, ReplicatedState state)
        {
            this.net = net;
            this.state = state;
            net.Register(NetInternalCodes.HostHandoff, new DelegateHandler(OnMessage));
            net.HostChanged += OnHostChanged;
            net.Left += Reset;
        }

        private double Now => watch.Elapsed.TotalSeconds;

        private void OnHostChanged(PlayerId previous, PlayerId current)
        {
            if (!net.InRoom) return;
            Reset();
            if (current == net.Local)
            {
                collecting = true;
                deadline = Now + CollectSeconds;
                bestRevision = state.Revision;
                bestFrom = net.Local;
                return;
            }
            writer.Reset();
            writer.WriteByte(KindReport);
            writer.WriteInt(state.Revision);
            net.Send(NetTarget.Only(current), NetInternalCodes.HostHandoff, writer, NetChannel.Reliable);
        }

        internal void Tick()
        {
            if (pullingFrom.IsValid && Now >= pullDeadline)
            {
                pullingFrom = PlayerId.None; // 받아 오지 못했다 — 내 사본으로 이어 간다
                Announce(net.Local);
            }
            if (!collecting || !net.IsHost) return;
            if (Now < deadline && !AllReported()) return;
            collecting = false;
            if (!bestFrom.IsValid || bestFrom == net.Local || bestRevision <= state.Revision)
            {
                Announce(net.Local);
                return;
            }
            pullingFrom = bestFrom;
            pullDeadline = Now + PullTimeoutSeconds;
            writer.Reset();
            writer.WriteByte(KindPull);
            net.Send(NetTarget.Only(bestFrom), NetInternalCodes.HostHandoff, writer, NetChannel.Reliable);
            Pulls++;
        }

        private bool AllReported()
        {
            IReadOnlyList<PlayerId> players = net.Players;
            for (int i = 0; i < players.Count; i++)
                if (players[i] != net.Local && !reported.Contains(players[i])) return false;
            return true;
        }

        private void OnMessage(in MessageContext ctx, NetReader body)
        {
            if (ctx.IsLocal) return;
            byte kind = body.ReadByte();
            switch (kind)
            {
                case KindReport:
                    if (!net.IsHost || !collecting) return;
                    int revision = body.ReadInt();
                    reported.Add(ctx.From);
                    Reports++;
                    if (revision > bestRevision) { bestRevision = revision; bestFrom = ctx.From; }
                    break;
                case KindPull:
                    if (!ctx.FromHost) return; // 새 방장만 가져갈 수 있다
                    writer.Reset();
                    writer.WriteByte(KindPush);
                    state.WriteSnapshot(writer);
                    net.Send(NetTarget.Only(ctx.From), NetInternalCodes.HostHandoff, writer, NetChannel.Reliable);
                    break;
                case KindPush:
                    if (!net.IsHost || ctx.From != pullingFrom) return;
                    pullingFrom = PlayerId.None;
                    state.AdoptSnapshot(body);
                    Announce(ctx.From);
                    break;
                default:
                    throw new NetReadException("HostMigration: unknown kind " + kind);
            }
        }

        // 이어받은 사본을 모두에게 보내 같은 판 번호로 맞춘다
        private void Announce(PlayerId source)
        {
            LastSource = source;
            Completed++;
            state.SendSnapshot(NetTarget.Others);
        }

        private void Reset()
        {
            collecting = false;
            reported.Clear();
            bestFrom = PlayerId.None;
            pullingFrom = PlayerId.None;
        }
    }
}
