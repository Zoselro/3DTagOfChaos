using System.Collections.Generic;

namespace TagOfChaos.Networking
{
    // 연결 확인용 작은 핑(§115.6). 아무 방식에서나 "보낸 것이 누구에게 언제 도착했나"를 기록한다.
    // Play Mode 검증·Steam 연결 확인(S3)에 쓴다. 게임 로직은 쓰지 않는다.
    public static class NetProbe
    {
        public readonly struct Hit
        {
            public readonly int Value;
            public readonly PlayerId From;
            public readonly bool FromHost;
            public readonly bool IsLocal;
            public readonly double At;

            public Hit(int value, PlayerId from, bool fromHost, bool isLocal, double at)
            {
                Value = value;
                From = from;
                FromHost = fromHost;
                IsLocal = isLocal;
                At = at;
            }

            public override string ToString() =>
                "probe " + Value + " from=" + From + (FromHost ? " host" : "") + (IsLocal ? " self" : "") + " at=" + At.ToString("F3");
        }

        private sealed class Listener : IMessageHandler
        {
            public void Handle(in MessageContext context, NetReader body)
            {
                int value = body.ReadInt();
                hits.Add(new Hit(value, context.From, context.FromHost, context.IsLocal, Net.Clock.Time));
            }
        }

        private static readonly List<Hit> hits = new List<Hit>();
        private static readonly NetWriter writer = new NetWriter(8);
        private static Listener listener;
        private static INetMessenger attachedTo;

        public static IReadOnlyList<Hit> Hits => hits;

        public static void Start()
        {
            INetMessenger messenger = Net.Messages;
            if (attachedTo == messenger && listener != null) return;
            Stop();
            listener = new Listener();
            attachedTo = messenger;
            messenger.Register(NetInternalCodes.Probe, listener);
        }

        public static void Stop()
        {
            if (attachedTo != null && listener != null) attachedTo.Unregister(NetInternalCodes.Probe, listener);
            attachedTo = null;
            listener = null;
            hits.Clear();
        }

        public static void Send(NetTarget to, int value, NetChannel channel = NetChannel.Reliable)
        {
            writer.Reset();
            writer.WriteInt(value);
            Net.Messages.Send(to, NetInternalCodes.Probe, writer, channel);
        }

        public static string Report()
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < hits.Count; i++) sb.AppendLine(hits[i].ToString());
            return sb.ToString();
        }
    }
}
