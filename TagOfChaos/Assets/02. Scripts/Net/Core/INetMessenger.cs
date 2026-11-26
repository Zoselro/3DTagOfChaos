namespace TagOfChaos.Networking
{
    // 보내기·받기(§115.4.2). 데이터는 언제나 NetWriter 바이트 — Photon·Steam 타입이 밖으로 나가지 않는다.
    public interface INetMessenger
    {
        void Send(NetTarget to, byte code, NetWriter payload, NetChannel channel);
        void Register(byte code, IMessageHandler handler);
        void Unregister(byte code, IMessageHandler handler);
    }

    // 받은 메시지를 처리하는 쪽. body는 본문 처음을 가리킨다.
    public interface IMessageHandler
    {
        void Handle(in MessageContext context, NetReader body);
    }

    // 메시지 하나 = 코드 + 자기 직렬화(§115.4.4). object[] 대신 타입이 있는 구조체.
    public interface INetMessage
    {
        byte Code { get; }
        void Write(NetWriter writer);
        void Read(NetReader reader);
    }

    // 형식이 정해진 처리기 — 읽기는 부모가, 받을지 판단·처리는 하위가 한다(템플릿 메서드).
    public abstract class MessageHandler<T> : IMessageHandler where T : struct, INetMessage
    {
        public void Handle(in MessageContext context, NetReader body)
        {
            T message = default;
            message.Read(body);
            if (Accept(context, message)) OnMessage(context, message);
        }

        // 예: 방장만 보낼 수 있는 알림이면 context.FromHost
        protected virtual bool Accept(in MessageContext context, in T message) => true;

        protected abstract void OnMessage(in MessageContext context, in T message);
    }

    // 람다 하나로 처리기를 만드는 작은 어댑터(시험·간단한 수신용)
    public sealed class DelegateHandler : IMessageHandler
    {
        public delegate void Callback(in MessageContext context, NetReader body);

        private readonly Callback callback;

        public DelegateHandler(Callback callback) { this.callback = callback; }

        public void Handle(in MessageContext context, NetReader body) => callback(context, body);
    }

    public static class NetMessengerExtensions
    {
        // 메인 스레드 전용 임시 버퍼. Send가 패킷으로 복사한 뒤에 처리기가 불리므로 다시 들어와도 안전하다.
        private static readonly NetWriter scratch = new NetWriter(512);

        public static void Send<T>(this INetMessenger messenger, NetTarget to, in T message, NetChannel channel = NetChannel.Reliable)
            where T : struct, INetMessage
        {
            scratch.Reset();
            message.Write(scratch);
            messenger.Send(to, message.Code, scratch, channel);
        }
    }
}
