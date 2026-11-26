using System;
using System.Collections.Generic;
using TagOfChaos.Networking;

// 예전 RaiseEvent/IOnEventCallback 자리(Request1009Plan.md §115 S1). 이벤트 번호는 NetEventCodes 그대로이고,
// 내용(object)은 NetObjectCodec으로 바이트가 되어 감싸는 층(Net)을 탄다 — Photon이든 Steam이든 같은 코드로 보내고 받는다.
// 보낸 사람(Sender)은 전송 계층이 확인한 번호다(Photon: 서버가 찍은 ActorNumber). 내용 안의 번호는 믿지 않는다(F-06).
public readonly struct NetEvent
{
    public readonly byte Code;
    public readonly int Sender;
    public readonly object Data;
    public readonly bool FromHost;

    public NetEvent(byte code, int sender, object data, bool fromHost)
    {
        Code = code;
        Sender = sender;
        Data = data;
        FromHost = fromHost;
    }
}

// 여러 이벤트 번호를 한 콜백으로 받는다(예전 OnEvent의 switch 모양을 그대로 옮기기 위해). OnEnable/OnDisable에서 켜고 끈다.
public sealed class NetEventListener : IMessageHandler
{
    private readonly Action<NetEvent> onEvent;
    private readonly byte[] codes;
    private INetMessenger attached;

    public NetEventListener(Action<NetEvent> onEvent, params byte[] codes)
    {
        this.onEvent = onEvent ?? throw new ArgumentNullException(nameof(onEvent));
        this.codes = codes ?? new byte[0];
    }

    public bool Enabled => attached != null;

    public void Enable()
    {
        INetMessenger messenger = Net.Messages;
        if (attached == messenger) return;
        Disable();
        attached = messenger;
        for (int i = 0; i < codes.Length; i++) attached.Register(codes[i], this);
    }

    public void Disable()
    {
        if (attached == null) return;
        for (int i = 0; i < codes.Length; i++) attached.Unregister(codes[i], this);
        attached = null;
    }

    public void Handle(in MessageContext context, NetReader body)
    {
        object data = NetObjectCodec.Read(body);
        onEvent(new NetEvent(context.Code, Net.Session.ToSlot(context.From), data, context.FromHost));
    }
}

public static class NetEvents
{
    // 메인 스레드 전용 버퍼. Send가 패킷으로 복사하므로 다시 들어와도 안전하다.
    private static readonly NetWriter writer = new NetWriter(512);

    public static void Send(byte code, object content, NetTarget to, NetChannel channel = NetChannel.Reliable)
    {
        writer.Reset();
        NetObjectCodec.Write(writer, content);
        Net.Messages.Send(to, code, writer, channel);
    }

    public static void ToHost(byte code, object content) => Send(code, content, NetTarget.Host);
    public static void ToAll(byte code, object content) => Send(code, content, NetTarget.All);

    // 한 사람(정수 번호). 예전 오프라인 방에서 TargetActors가 무시되던 문제는 감싸는 층이 자기 자신에게 직접 전달해 없어졌다.
    public static void ToPlayer(int slot, byte code, object content)
    {
        PlayerId target = Net.Session.FromSlot(slot);
        if (target.IsValid) Send(code, content, NetTarget.Only(target));
    }

    // 여러 사람 — 한 번 직렬화해 각자에게 보낸다
    public static void ToPlayers(IReadOnlyList<int> slots, byte code, object content)
    {
        if (slots == null || slots.Count == 0) return;
        writer.Reset();
        NetObjectCodec.Write(writer, content);
        for (int i = 0; i < slots.Count; i++)
        {
            PlayerId target = Net.Session.FromSlot(slots[i]);
            if (target.IsValid) Net.Messages.Send(NetTarget.Only(target), code, writer, NetChannel.Reliable);
        }
    }
}
