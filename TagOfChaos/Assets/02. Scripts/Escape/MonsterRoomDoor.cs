using UnityEngine;

// 술래방 문(Request1009Plan.md §25.5 C, 테스트 맵 MonsterDoor_0~3). 쿠키·스파이 몸은 막고 괴물만 지나간다 — 각자 화면이 자기 캐릭터만
// 움직이므로, 괴물 본인 화면에서 문 충돌체를 끈다. 준비 시간(PrepareEndTime 전)에는 괴물도 막혀 술래방에 갇혀 있다.
public class MonsterRoomDoor : MonoBehaviour
{
    private const float CheckSeconds = 0.25f;

    private Collider door;   // 끄고 켜므로 Awake에서 한 번 잡는다(GetComponent는 꺼진 것도 돌려준다)
    private Renderer look;
    private float nextCheck;

    // Request1127 6부 G1: 열리는 모습은 모두에게. 충돌체는 제자리에 두고 모습 전용 물체(hinge 아래)만 움직인다.
    [SerializeField] private DoorOpenStyle openStyle = DoorOpenStyle.Sink;
    private Transform hinge;          // 움직이는 모습의 축(Swing은 문 한쪽 끝)
    private Renderer[] lookRenderers = new Renderer[0];
    private Vector3 closedPos, lookSize;
    private Quaternion closedRot;
    private float openT;              // 0 닫힘 → 1 열림
    private bool wasBroken;

    public DoorOpenStyle OpenStyle => openStyle;
    public float OpenAmount => openT;  // 시험·로그용
    public bool LookVisible => lookRenderers.Length > 0 && lookRenderers[0] != null && lookRenderers[0].enabled;

    private void Awake()
    {
        door = GetComponent<Collider>();
        look = GetComponent<Renderer>();
        BuildLook();
    }

    // 모습 전용 물체 만들기: 문에 렌더러가 붙어 있으면(대부분의 맵) 같은 메시·재질로 복사하고 원래 렌더러는 끈다.
    // 모델이 자식에 있으면(HOB DoorModel) 그 자식을 그대로 쓴다 — 자식 안의 충돌체는 끈다(막는 것은 문의 충돌체 하나).
    private void BuildLook()
    {
        Transform model = null;
        if (look != null && TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null)
        {
            var copy = new GameObject("DoorLook");
            copy.transform.SetParent(transform, false);
            copy.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
            var r = copy.AddComponent<MeshRenderer>();
            r.sharedMaterials = look.sharedMaterials;
            r.shadowCastingMode = look.shadowCastingMode;
            look.enabled = false;
            model = copy.transform;
        }
        else
        {
            foreach (Transform c in transform)
                if (c.GetComponentInChildren<Renderer>(true) != null) { model = c; break; }
        }
        if (model == null) return;
        foreach (Collider c in model.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        lookRenderers = model.GetComponentsInChildren<Renderer>(true);

        Bounds b = lookRenderers[0].bounds;
        foreach (Renderer r in lookRenderers) b.Encapsulate(r.bounds);
        lookSize = b.size;
        hinge = new GameObject("DoorHinge").transform;
        // Swing: 문 오른쪽 끝(문 방향 기준)을 축으로. 나머지는 문 자리 그대로
        Vector3 pivot = openStyle == DoorOpenStyle.Swing ? b.center + transform.right * (WidthAlong(b, transform.right) * 0.5f) : model.position;
        pivot.y = model.position.y;
        hinge.SetPositionAndRotation(pivot, model.rotation);
        hinge.SetParent(transform, true);
        model.SetParent(hinge, true);
        closedPos = hinge.position;
        closedRot = hinge.rotation;
    }

    private static float WidthAlong(Bounds b, Vector3 axis) =>
        Mathf.Abs(axis.x) * b.size.x + Mathf.Abs(axis.y) * b.size.y + Mathf.Abs(axis.z) * b.size.z;

    private bool open;

    private void Update()
    {
        if (door == null) return;
        AnimateLook();
        if (Time.unscaledTime < nextCheck) return;
        nextCheck = Time.unscaledTime + CheckSeconds;
        if (MonsterRoomBreak.Broken) // 거대 괴물이 술래방을 무너뜨렸다(§81 R) — 문도 없다
        {
            if (door.enabled) door.enabled = false;
            // if (look != null && look.enabled) look.enabled = false;
            if (!wasBroken) { wasBroken = true; SetLookVisible(false); }
            return;
        }
        // bool open = GamePhaseState.Current != GamePhase.Prepare && GamePhaseState.Current != GamePhase.Lobby;
        // bool passable = open && LocalMonster() != null;
        open = MonsterRoomDoorRules.IsOpen(GamePhaseState.Current);
        bool passable = MonsterRoomDoorRules.PassableForMe(open, LocalMonster() != null);
        // 괴물 본인 화면에서는 열린 문의 충돌체를 끈다. 예전에는 Physics.IgnoreCollision으로 괴물 몸과의 충돌만 껐지만, 괴물 몸은
        // 연속 충돌 검사(ContinuousDynamic)라 그 설정이 듣지 않아 문에 막혔다(§52 Play Mode에서 확인). 각 화면은 자기 캐릭터만 물리로
        // 움직이므로(남의 캐릭터는 네트워크 위치를 따른다) 문을 꺼도 다른 사람의 쿠키는 자기 화면에서 그대로 막힌다.
        if (door.enabled == passable) door.enabled = !passable;
        // 괴물에게 열린 문은 흐리게(지나갈 수 있음), 닫힌 문·쿠키에게는 그대로
        // if (look != null) look.enabled = !passable;
    }

    // Request1127 6부 G1: 모든 화면에서 같은 단계 값으로 같은 연출(네트워크 메시지 없음). 움직일 때만 계산한다.
    private void AnimateLook()
    {
        if (hinge == null || wasBroken) return;
        float target = open ? 1f : 0f;
        if (Mathf.Approximately(openT, target)) return;
        openT = Mathf.MoveTowards(openT, target, Time.deltaTime / DoorOpenMotion.Seconds);
        DoorOpenMotion motion = DoorOpenMotion.For(openStyle);
        motion.Apply(hinge, closedPos, closedRot, lookSize, openT);
        SetLookVisible(!(motion.HideWhenOpen && openT >= 1f));
    }

    private void SetLookVisible(bool visible)
    {
        foreach (Renderer r in lookRenderers) if (r != null && r.enabled != visible) r.enabled = visible;
    }

    private static MonsterController LocalMonster()
    {
        foreach (IGameCharacter c in CharacterRegistry.All)
            if (c.Role == CharacterRole.Monster && c.View != null && c.View.IsMine && c is MonsterController m) return m;
        return null;
    }
}
