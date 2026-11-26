using System;
using System.Diagnostics;

namespace TagOfChaos.Networking
{
    // 서버 시계가 없는 방식(Steam P2P)의 공용 시계(§115.4.6): 방장 시계를 기준으로 맞춘다(NTP 방식).
    // 클라이언트가 Ping(t0)을 보내면 방장이 Pong(t0, 방장 시각)을 돌려준다. offset = 방장 시각 + 왕복/2 − 받은 시각.
    // 최근 8개 중 왕복이 가장 짧은 표본을 믿고, 처음 3번은 바로 맞춘 뒤로는 한 번에 최대 5 ms만 움직인다
    // (결정적 시간 함수 — AI 경로·거대 괴물·투척물 — 가 튀지 않게).
    // 방장이 바뀌면: 새 방장은 자기 offset을 그대로 고정해 이어 쓴다(새 기준 = 옛 기준과 거의 같은 값), 나머지는 새 방장에게 다시 맞춘다.
    public sealed class HostClock : INetClock, INetTickable
    {
        public const int Window = 8;
        public const int FastSamples = 5;        // 처음 이만큼은 0.2초마다
        public const double FastInterval = 0.2;
        public const double Interval = 1.0;
        public const double MaxSlew = 0.005;     // 맞춘 뒤 한 번에 움직이는 최대 초
        public const double MaxRtt = 3.0;

        private readonly INetBackend net;
        private readonly Func<double> localTime;
        private readonly double[] rtts = new double[Window];
        private readonly double[] offsets = new double[Window];
        private readonly NetWriter writer = new NetWriter(32);
        private int count;
        private int next;
        private int samples;
        private double offset;
        private double nextPingAt = double.NegativeInfinity;

        public HostClock(INetBackend net, Func<double> localTime = null)
        {
            this.net = net ?? throw new ArgumentNullException(nameof(net));
            if (localTime == null)
            {
                Stopwatch watch = Stopwatch.StartNew();
                localTime = () => watch.Elapsed.TotalSeconds;
            }
            this.localTime = localTime;
            net.Register(NetInternalCodes.ClockPing, new DelegateHandler(OnPing));
            net.Register(NetInternalCodes.ClockPong, new DelegateHandler(OnPong));
            net.HostChanged += OnHostChanged;
            net.Joined += OnJoined;
        }

        public double Time => localTime() + offset;
        public int Stamp => unchecked((int)(long)(Time * 1000.0));
        public float AgeOf(int stamp) => unchecked(Stamp - stamp) / 1000f;
        public bool Synced => net.IsHost || samples >= 3;
        public int Samples => samples;   // 시험·로그용
        public double Offset => offset;

        public void Tick()
        {
            if (!net.InRoom || net.IsHost) return;
            double now = localTime();
            if (now < nextPingAt) return;
            nextPingAt = now + (samples < FastSamples ? FastInterval : Interval);
            writer.Reset();
            writer.WriteDouble(now);
            net.Send(NetTarget.Host, NetInternalCodes.ClockPing, writer, NetChannel.Unreliable);
        }

        private void OnPing(in MessageContext ctx, NetReader body)
        {
            if (!net.IsHost || ctx.IsLocal) return;
            double t0 = body.ReadDouble();
            writer.Reset();
            writer.WriteDouble(t0);
            writer.WriteDouble(Time);
            net.Send(NetTarget.Only(ctx.From), NetInternalCodes.ClockPong, writer, NetChannel.Unreliable);
        }

        private void OnPong(in MessageContext ctx, NetReader body)
        {
            if (!ctx.FromHost || net.IsHost) return;
            double t0 = body.ReadDouble();
            double hostTime = body.ReadDouble();
            double t1 = localTime();
            double rtt = t1 - t0;
            if (rtt < 0 || rtt > MaxRtt) return;
            rtts[next] = rtt;
            offsets[next] = hostTime + rtt * 0.5 - t1;
            next = (next + 1) % Window;
            if (count < Window) count++;

            int best = 0;
            for (int i = 1; i < count; i++)
                if (rtts[i] < rtts[best]) best = i;
            double target = offsets[best];
            offset = samples < 3 ? target : offset + Math.Max(-MaxSlew, Math.Min(MaxSlew, target - offset));
            samples++;
        }

        private void OnHostChanged(PlayerId previous, PlayerId current)
        {
            // 새 방장(나)은 offset을 고정해 그대로 이어 간다. 나머지는 새 방장 기준으로 다시 모으되, 지금 offset에서 천천히 따라간다.
            ResetWindow();
            if (samples > 3) samples = 3;
        }

        // 새 방에 들어가면 처음부터 바로 맞춘다
        private void OnJoined()
        {
            ResetWindow();
            samples = 0;
        }

        private void ResetWindow()
        {
            count = 0;
            next = 0;
            nextPingAt = double.NegativeInfinity; // 바로 다음 Tick에 보낸다(바탕 시계 값의 부호와 무관)
        }
    }
}
