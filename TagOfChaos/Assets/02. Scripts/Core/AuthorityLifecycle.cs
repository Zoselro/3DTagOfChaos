using UnityEngine;
using TagOfChaos.Networking;

// 방장 기댓값 장부의 수명(Request1127 4부). 예전에는 RoomPropertyGuard(PUN 콜백)가 Adopt·Clear를 불러 Steam·Local에서는 한 번도 불리지
// 않았다 — 다시 방장이 된 PC가 옛 괴물 목록으로 가마솥 지원을 거절했다(2026-11-27 로그 `sent [2]`, 시작 버튼 꺼짐).
// 감싸는 층 알림(NetBehaviour — 방 들어감·나감·방장 바뀜)은 세 방식 모두 온다. 씬과 무관하게 방 안이면 늘 동작해야 하므로 스스로 만들어 남는다.
[DefaultExecutionOrder(-900)]
[AddComponentMenu("")]
public sealed class AuthorityLifecycle : NetBehaviour
{
    private static AuthorityLifecycle instance;
    private int lastHostSlot = -1;

    public static int Rebases { get; private set; } // 시험·로그용

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject(nameof(AuthorityLifecycle));
        DontDestroyOnLoad(go);
        instance = go.AddComponent<AuthorityLifecycle>();
    }

    public override void OnEnable()
    {
        base.OnEnable();
        // 이미 방 안에서 만들어졌으면(씬 로드 뒤 생성) 지금 방을 한 세대로 본다
        if (RoomState.IsInRoom()) lastHostSlot = Net.Session.HostSlot();
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    public override void OnJoinedRoom()
    {
        NetAuthorityView.NextRoomEpoch(); // 새 방 = 새 세대
        lastHostSlot = Net.Session.HostSlot();
        Rebases++;
        AuthorityProps.Rebase(-1);
    }

    public override void OnLeftRoom()
    {
        NetAuthorityView.NextRoomEpoch();
        lastHostSlot = -1;
        AuthorityProps.Clear();
    }

    public override void OnMasterClientSwitched(NetPlayer newMasterClient)
    {
        int previous = lastHostSlot;
        lastHostSlot = newMasterClient != null ? newMasterClient.ActorNumber : -1;
        Rebases++;
        AuthorityProps.Rebase(previous); // 방장이 되었으면 지금 상태로 새로 받고, 아니면 비운다
    }
}
