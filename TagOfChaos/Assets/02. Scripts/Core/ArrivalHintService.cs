using TagOfChaos.Networking;
using UnityEngine;

// 도착 알림의 수명(Request1127 5부 D안). 방식에 맞는 구현을 고르고(능력 ServerHeldState: Photon은 필요 없음), 메시지 처리기를
// 지금 메신저에 붙이고, 방에 들어오거나 나가거나 누가 들어오면 모두 다시 알리게 한다. 씬과 무관하게 남는다(AuthorityLifecycle과 같은 방식).
public sealed class ArrivalHintService : NetBehaviour
{
    private static ArrivalHintService instance;
    private static IArrivalHints hints = NoArrivalHints.Instance;
    private INetBackend boundBackend;

    public static IArrivalHints Hints => hints;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject(nameof(ArrivalHintService));
        DontDestroyOnLoad(go);
        instance = go.AddComponent<ArrivalHintService>();
    }

    // 방식 고르기 — 구체 타입 검사 대신 능력으로 묻는다(§115.3)
    public static IArrivalHints Create(NetCapabilities capabilities, INetMessenger messenger) =>
        (capabilities & NetCapabilities.ServerHeldState) != 0 ? (IArrivalHints)NoArrivalHints.Instance : new PeerArrivalHints(messenger);

    public override void OnEnable()
    {
        base.OnEnable();
        Bind();
    }

    public override void OnDisable()
    {
        Unbind();
        base.OnDisable();
    }

    // 방식이 바뀌면(Net.Replace) 다시 붙는다 — 매 프레임 참조 비교 하나
    private void Update()
    {
        if (boundBackend == Net.Backend) return;
        OnDisable();
        OnEnable();
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private void Bind()
    {
        boundBackend = Net.Backend;
        hints = Create(Net.Session.Capabilities, Net.Messages);
        if (hints is PeerArrivalHints peer) peer.Messenger.Register(NetEventCodes.ArrivalHint, peer);
    }

    private void Unbind()
    {
        if (hints is PeerArrivalHints peer) peer.Messenger.Unregister(NetEventCodes.ArrivalHint, peer);
        hints = NoArrivalHints.Instance;
        boundBackend = null;
    }

    public override void OnJoinedRoom() => hints.Reset();
    public override void OnLeftRoom() => hints.Reset();
    public override void OnPlayerEnteredRoom(NetPlayer newPlayer) => hints.Reset(); // 새 사람에게도 모두 다시 알린다

    public override void OnPlayerLeftRoom(NetPlayer otherPlayer)
    {
        if (otherPlayer != null) hints.Forget(otherPlayer.Id);
    }
}
