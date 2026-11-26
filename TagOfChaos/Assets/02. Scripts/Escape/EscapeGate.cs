// using Photon.Pun; // §115 S7
using UnityEngine;
using TagOfChaos.Networking;

// 맵 가장자리 탈출구 하나(Request1009Plan.md §25.5 F). 테스트 맵의 Exit_N/E/S/W(문 Door_*, 바깥 트리거 자리 ExitTrigger_*)에 붙는다.
// 모든 건물이 가동되면 방장이 4개 중 2개를 연다 — 열린 문은 땅으로 내려가고, 쿠키가 문 안으로 들어서면 탈출(§104, 방장이 거리 확인).
// 열린 탈출구는 쿠키·괴물에게 적외선 투시처럼 벽 너머로도 보인다(XRayMarker). 스파이는 탈출구로 나갈 수 없다(§25.3.1 R10).
// 캔디숲 실제 모델(§28.11.3 F2): 닫힌 문(회색 돌 문 Door_)이 땅으로 내려가면 열린 모습(초록 문틀 ExitOpenLook_)이 켜진다.
public class EscapeGate : MonoBehaviour
{
    public const float ExitTouchRadius = 3.5f;
    private const float DoorDropDepth = 6.6f;
    private const float DoorOpenSeconds = 1.5f;
    private const float RequestInterval = 1f;

    private EscapeManager manager;
    private int index = -1;
    private Transform door;
    private Vector3 doorClosed;
    private float doorDrop = DoorDropDepth;
    private GameObject openLook;
    private Transform trigger;
    private XRayMarker xray;
    private float nextRequest;
    private ExitBarrier barrier; // §109 X 스파이 막는 벽

    // §104 탈출 판정(사용자 요청): 바깥 땅(트리거 자리 3.5 m)을 밟아야 하던 것을 — 문 평면을 넘어 들어서는 순간(문 폭 안)으로.
    // 문 가운데·바깥 방향·반폭은 닫힌 문 모양에서 한 번 잰다(문은 열리면 땅으로 내려간다).
    private Vector3 doorCenter; private Vector3 outward; private float doorHalfWidth = -1f;
    public const float DoorwayInset = 0.3f, DoorwaySideMargin = 0.5f;

    public int Index => index;

    // p(발)가 탈출구 안에 들어섰는가(순수 계산 — 시험): 문 평면에서 DoorwayInset 안쪽 이후 ~ 트리거 너머, 문 반폭 + 여유 안. 문 모양을 모르면 예전처럼 트리거 반경.
    public static bool InExit(Vector3 p, Vector3 doorCenter, Vector3 outward, float halfWidth, Vector3 trigger)
    {
        Vector3 toTrigger = new Vector3(trigger.x - p.x, 0f, trigger.z - p.z);
        if (toTrigger.magnitude <= ExitTouchRadius) return true;
        if (halfWidth <= 0f) return false;
        Vector3 d = new Vector3(p.x - doorCenter.x, 0f, p.z - doorCenter.z);
        float along = Vector3.Dot(d, outward), reach = Vector3.Dot(new Vector3(trigger.x - doorCenter.x, 0f, trigger.z - doorCenter.z), outward) + ExitTouchRadius;
        float side = (d - outward * along).magnitude;
        return along >= -DoorwayInset && along <= reach && side <= halfWidth + DoorwaySideMargin;
    }
    public Vector3 TriggerPoint => trigger != null ? trigger.position : transform.position;

    public void Bind(EscapeManager owner, int exitIndex)
    {
        manager = owner;
        index = exitIndex;
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
        {
            if (t.name.StartsWith("Door_")) door = t;
            else if (t.name.StartsWith("ExitTrigger_")) trigger = t;
            else if (t.name.StartsWith("ExitOpenLook_")) openLook = t.gameObject;
        }
        if (door != null)
        {
            doorClosed = door.localPosition;
            // 문 모델이 높으면 끝까지 내려가도록(문 높이 + 여유, 지금 맵 문은 6.6 m 그대로)
            float height = 0f;
            foreach (Renderer r in door.GetComponentsInChildren<Renderer>(true)) height = Mathf.Max(height, r.bounds.size.y);
            doorDrop = Mathf.Max(DoorDropDepth, height + 0.3f);
        }
        if (door != null && trigger != null)
        {
            bool any = false; Bounds db = new Bounds();
            foreach (Renderer r in door.GetComponentsInChildren<Renderer>(true)) { if (!any) { db = r.bounds; any = true; } else db.Encapsulate(r.bounds); }
            if (any)
            {
                doorCenter = db.center;
                outward = new Vector3(trigger.position.x - db.center.x, 0f, trigger.position.z - db.center.z).normalized;
                Vector3 side = Vector3.Cross(Vector3.up, outward);
                doorHalfWidth = Mathf.Abs(side.x) * db.extents.x + Mathf.Abs(side.z) * db.extents.z;
                barrier = ExitBarrier.Create(transform, doorCenter, outward, doorHalfWidth, new SpyBlockedRule()); // §109 X
            }
        }
        if (openLook != null) openLook.SetActive(false);
        xray = gameObject.AddComponent<XRayMarker>();
        xray.Init(new Color(0.35f, 0.85f, 1f));
    }

    public void Refresh() => UpdateVisuals();

    private bool IsOpen => manager != null && manager.State != null && manager.State.ExitOpen(index);

    private void Update()
    {
        UpdateVisuals();
        if (!IsOpen || Time.unscaledTime < nextRequest) return;
        // 내 쿠키(스파이 제외)가 열린 탈출구 트리거에 닿으면 탈출을 요청한다
        if (RoomState.IsLocalSpy() || RoomState.IsLocalMonster()) return;
        foreach (IGameCharacter c in CharacterRegistry.All)
        {
            if (c.Role != CharacterRole.Cookie || c.View == null || !c.View.IsMine || !c.CanInteract) continue;
            if (!InExit(c.gameObject.transform.position, doorCenter, outward, doorHalfWidth, TriggerPoint)) continue;
            nextRequest = Time.unscaledTime + RequestInterval;
            manager.Request(EscapeOp.Exit, index);
        }
    }

    private void UpdateVisuals()
    {
        bool open = IsOpen;
        if (door != null)
        {
            float t = open && manager.State.ExitsOpenedAt > 0 ? Mathf.Clamp01((float)(Net.Clock.Time - manager.State.ExitsOpenedAt) / DoorOpenSeconds) : 0f;
            Vector3 target = doorClosed + Vector3.down * (doorDrop * Mathf.SmoothStep(0f, 1f, t));
            if ((door.localPosition - target).sqrMagnitude > 1e-6f) door.localPosition = target;
            var col = door.GetComponent<Collider>();
            if (col != null && col.enabled == open) col.enabled = !open;
        }
        if (openLook != null && openLook.activeSelf != open) openLook.SetActive(open);
        if (barrier != null) barrier.SetOpen(open); // §109 X 열린 문은 스파이 화면에서만 막힌다
        // 열린 탈출구는 쿠키(스파이 제외)·괴물에게 벽 너머로도 보인다
        bool seeThrough = open && !RoomState.IsLocalSpy();
        xray.SetVisible(seeThrough);
    }
}

