using System;
using System.Collections.Generic;
using TagOfChaos.Networking;

// 도착 알림(Request1127 5부 D안). 방장을 거치지 않고 참가자끼리 "나 이 씬에 들어왔다"를 직접 보낸다 — 방장이 씬을 불러오는 동안
// 공유 상태 쓰기는 보류되지만, 이미 들어온 사람끼리는 서로의 도착을 볼 수 있다. 화면 표시(기다림 문구 숫자) 전용이다.

// 메시지 — 씬 이름만. 누구의 도착인지는 받는 쪽이 전송 계층이 확인한 보낸 사람(From)으로 정한다(남의 도착을 대신 알릴 수 없다).
public struct ArrivalHintMessage : INetMessage
{
    public const int MaxSceneLength = 64;
    public string Scene;

    public byte Code => NetEventCodes.ArrivalHint;
    public void Write(NetWriter writer) => writer.WriteString(Scene ?? string.Empty);
    public void Read(NetReader reader) => Scene = reader.ReadString();
}

// 받은 알림 표(보낸 사람 → 씬)
public sealed class ArrivalHintTable
{
    private readonly Dictionary<PlayerId, string> scenes = new Dictionary<PlayerId, string>();

    public int Count => scenes.Count;
    public void Record(PlayerId player, string scene) => scenes[player] = scene;
    public bool TryGet(PlayerId player, out string scene) => scenes.TryGetValue(player, out scene);
    public void Forget(PlayerId player) => scenes.Remove(player);
    public void Clear() => scenes.Clear();
}

public interface IArrivalHints
{
    void Announce(string scene);                    // 내 도착을 다른 참가자에게(같은 씬은 한 번만)
    bool TryGet(PlayerId player, out string scene); // 그 사람이 직접 알린 씬
    void Forget(PlayerId player);                   // 그 사람이 방을 나갔다
    void Reset();                                   // 방에 들어오거나 나갔다 / 새 사람이 들어와 모두 다시 알려야 한다
}

// Photon: 방 속성 서버가 있어 공유 상태가 이미 정확하다 — 아무것도 하지 않는다(널 객체)
public sealed class NoArrivalHints : IArrivalHints
{
    public static readonly NoArrivalHints Instance = new NoArrivalHints();

    private NoArrivalHints() { }

    public void Announce(string scene) { }

    public bool TryGet(PlayerId player, out string scene)
    {
        scene = null;
        return false;
    }

    public void Forget(PlayerId player) { }
    public void Reset() { }
}

// Steam·Local: 참가자끼리 직접 보내고 받는다(Steam P2P는 로비 멤버 모두에게 바로 보낸다)
public sealed class PeerArrivalHints : MessageHandler<ArrivalHintMessage>, IArrivalHints
{
    private readonly INetMessenger messenger;
    private readonly ArrivalHintTable table = new ArrivalHintTable();
    private string announced;

    public PeerArrivalHints(INetMessenger messenger)
    {
        this.messenger = messenger ?? throw new ArgumentNullException(nameof(messenger));
    }

    public INetMessenger Messenger => messenger;
    public int Known => table.Count;  // 시험·로그용
    public int Sent { get; private set; }
    public int Rejected { get; private set; }

    public void Announce(string scene)
    {
        if (string.IsNullOrEmpty(scene) || scene.Length > ArrivalHintMessage.MaxSceneLength || scene == announced) return;
        announced = scene;
        Sent++;
        messenger.Send(NetTarget.Others, new ArrivalHintMessage { Scene = scene });
    }

    public bool TryGet(PlayerId player, out string scene) => table.TryGet(player, out scene);
    public void Forget(PlayerId player) => table.Forget(player);

    public void Reset()
    {
        table.Clear();
        announced = null; // 다음 알리기 때 다시 보낸다(새로 들어온 사람도 받는다)
    }

    // 믿을 조건 한 곳: 남이 보냈고(전송 계층이 확인한 보낸 사람), 씬 이름이 정상 길이
    protected override bool Accept(in MessageContext context, in ArrivalHintMessage message)
    {
        bool ok = !context.IsLocal && context.From.IsValid
            && !string.IsNullOrEmpty(message.Scene) && message.Scene.Length <= ArrivalHintMessage.MaxSceneLength;
        if (!ok) Rejected++;
        return ok;
    }

    protected override void OnMessage(in MessageContext context, in ArrivalHintMessage message) =>
        table.Record(context.From, message.Scene); // 보낸 사람 자기 칸만 — 남의 도착은 적을 수 없다
}
