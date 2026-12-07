// using Photon.Pun; // §115 S7
using UnityEngine;
using UnityEngine.Serialization;
using TagOfChaos.Networking;

// 괴물 전용 이동 컨트롤러(GameRule.md §6.2). 시점은 1인칭(MonsterFirstPersonCamera, 몸은 카메라의 수평 방향을
// 바라봄)과 3인칭(쿠키와 같은 Camera_Ctrl 궤도 카메라, 몸은 이동 방향을 바라봄) 두 가지를 모두 지원하고,
// MonsterViewSwitcher가 고른다(GameFixPlan.md F6). 이동은 어느 쪽이든 카메라 기준이다. 쿠키와 입력은
// 같지만 TentacleDash/GrabKill 상태와 애니메이터가 달라 HideOrSeekPlayer를 재사용하지는 않는다.
//
// 이동 방식은 Rigidbody 물리 기반으로 확정됨(사용자 확인, GameRule.md v3.4) — HideOrSeekPlayer.cs와
// 동일한 패턴(로컬만 실제 물리 시뮬레이션, 원격은 isKinematic)을 그대로 따른다.
public class MonsterController : MonoBehaviour, /* IPunObservable, */ IRespawnable, IGameCharacter, INetRpcTarget, INetSyncTarget

{
    [SerializeField] private NetEntity pv;
    [SerializeField] private Transform eyeSocket; // 3인칭 카메라 시선 높이 기준(머리 안쪽 지점)
    [SerializeField] private float cameraTargetHeight = 2.2f; // eyeSocket이 비어 있을 때만 쓰는 대체값
    [SerializeField] private float cameraDistance = 4.5f;
    [SerializeField] private float speed = 4f;
    [Tooltip("점프 높이(m, §69 F1). 거대한 몸이라 쿠키보다 조금 낮게 뛰어오른다.")]
    [SerializeField, Min(0f)] private float jumpHeight = 1.3f;
    [Tooltip("딛고 설 수 있는 면의 레이어(접지·돌진 지면 따라가기·벽 판정). 예전 obstructionMask(돌진 시작 장애물 검사)의 값을 이어받는다.")]
    [SerializeField, FormerlySerializedAs("obstructionMask")] private LayerMask groundLayer = 1;
    [SerializeField] private MonsterGrabKillTrigger grabKillTrigger;
    [SerializeField] private Animator animator;

    [Header("GrabKill Presentation")]
    [Tooltip("처형당하는 쿠키가 붙어 따라가는 본(Grab_Socket). GrabKill 클립이 이 본을 들어 올렸다 내리찍는다.")]
    [SerializeField] private Transform grabSocket;
    // 아래 진행도(0~1)는 원본 블렌더 파일의 분쇄 연출(Cookie_Ref·Crumb 오브젝트)을 GrabKill 클립(1~80프레임, 2.63초)에 맞춘 값이다
    // — 진행도 = (블렌더 프레임 - 1) / 79 (Bug-fix-plan.md §37).
    [Tooltip("두 손 사이에서 쿠키가 눌리기 시작하는 진행도(블렌더 47프레임).")]
    [SerializeField, Range(0f, 1f)] private float grabKillSquashStart = 0.582f;
    [Tooltip("쿠키가 가장 납작하게 눌린 진행도(블렌더 49프레임).")]
    [SerializeField, Range(0f, 1f)] private float grabKillSquashEnd = 0.608f;
    [Tooltip("쿠키가 작아지기 시작하는 진행도(블렌더 50프레임).")]
    [SerializeField, Range(0f, 1f)] private float grabKillShrinkStart = 0.620f;
    [Tooltip("쿠키 가루가 터지는 진행도(블렌더 51프레임).")]
    [SerializeField, Range(0f, 1f)] private float grabKillCrumbTime = 0.633f;
    [Tooltip("쿠키가 완전히 사라지는 진행도(블렌더 53프레임). 이때 숨기고 잡힌 쿠키는 관전으로 넘어간다.")]
    [SerializeField, Range(0f, 1f)] private float grabKillCrushNormalizedTime = 0.658f;

    private Rigidbody rb;
    private Vector3 moveInput; // Update()에서 입력만 기록, 실제 적용은 FixedUpdate에서
    private CharacterGroundDetector groundDetector; // 접지·지면 법선·벽 접촉(쿠키와 공용, Bug-fix-plan.md §41 ㊳·㊴)

    // 돌진 물리 스텝 상태(Bug-fix-plan.md §41 ㊳)
    private const float GroundCheckDistance = 0.3f;
    private const float GroundProbeLift = 0.05f; // 지면 탐침 구를 몸 아래 반구 중심보다 이만큼 올려 시작 겹침을 피한다
    private const float GroundedGap = 0.1f;      // 발밑 지면까지 이 거리 안이면 접지로 본다
    private float bodyRadius = 0.3f;
    private float bodyHeight = 2f;
    // §106 D3: 돌진이 작은 소품(DashPassable)을 뚫는다 — 본인 화면에서만, 돌진 중에만.
    private DashPassThrough passThrough;
    private System.Func<Collider, bool> skipPassable;
    private bool wasDashing;
    private Vector3 lastDashPosition;
    private float lastDashExpected;
    private readonly MonsterTentacleDash tentacleDash = new MonsterTentacleDash();
    private readonly NetworkTransformSync<MonsterMoveState> networkSync = new NetworkTransformSync<MonsterMoveState>();
    private MonsterMoveState currentState = MonsterMoveState.Idle;
    private MonsterMoveState previousState = MonsterMoveState.Idle;
    private MonsterViewSwitcher viewSwitcher; // 본인 클라이언트에서만 있다(GameFixPlan.md F6)

    // GrabKill 재생 시간(= 처형 트리거 쿨다운, GameRule.md v3.5). 예전에는 LateUpdate에서 Animator 상태
    // 이름 + normalizedTime으로 종료를 감지했는데, 같은 프레임 Update()가 곧바로 Idle/Walk로
    // 덮어써 GrabKill 트리거가 취소되고 종료 감지에 영원히 도달하지 못해 괴물이 한 판에 한 번만 처치할
    // 수 있었다(research.md §8.4). 클립 길이로 잰 타이머로 바꾸고, 재생 중에는 이동·상태 전환을 막는다.
    // Request1202 P1 #8: 길이는 클립에서 읽지 않고 GrabTiming(선딜레이 + 클립 + 후딜레이) 상수 — 방장 간격 검사·모든 화면이 같은 값.
    private readonly GrabActionClock grabAction = new GrabActionClock();

    public bool IsGrabKilling => grabAction.IsActive;
    public bool IsGrabWindingUp => grabAction.IsWindingUp; // 좌클릭 잡기 선딜레이(본인 화면) — 끝나는 순간 잡기를 요청한다

    // Request1202 P1 #9 껌 적중 봉인: 잡기·돌진·내려찍기 입구가 묻는다(방장 상태 Slows, 공용 시계).
    public bool IsSkillSealed => pv != null && pv.Owner != null
        && MonsterEffectRules.IsSealed(EscapeSessions.Current.State, pv.Owner.ActorNumber, Net.Clock.Time);

    // Request1206 Q8 순간이동 연출 중(At ~ At + 3.8): 잡기·돌진·바주카·스킬·상호작용을 모두 막는다(방장 상태 Warps, 공용 시계 — 단일 출처 MonsterWarpRules.Locked).
    public bool IsWarpLocked => pv != null && pv.Owner != null
        && MonsterWarpRules.Locked(EscapeSessions.Current.State, pv.Owner.ActorNumber, Net.Clock.Time);

    // Request1206 잠금 중 애니메이션: 연출로 걷는 동안(출발 문으로 들어감·벽장에서 나옴)은 Walk, 나머지는 Idle. 상태는 동기화되어 다른 화면도 같은 동작을 본다.
    public static MonsterMoveState WarpLockedState(bool walking) => walking ? MonsterMoveState.Walk : MonsterMoveState.Idle;
    // Request1206 잠금이 켜졌을 때 진행 중인 돌진 준비·돌진·돌진 동작·내려찍기를 끊는가(순간이동은 끊지 않는다).
    public static bool CutsForWarp(bool actionBusy, bool warpLocked) => actionBusy && warpLocked;
    public MonsterActionGate Actions { get; } = new MonsterActionGate(); // §109 B 처형·바주카는 한 번에 하나(본인 화면)

    // 처형 연출(CookieLifeStatePresenter)이 쓰는 값. 진행도는 이 클라이언트 Animator 기준이라 원격 괴물에서도 그 화면의 손 움직임과 맞는다.
    private static readonly int GrabKillStateHash = Animator.StringToHash(nameof(MonsterMoveState.GrabKill));
    public Transform GrabSocket => grabSocket;
    public float GrabKillSquashStart => grabKillSquashStart;
    public float GrabKillSquashEnd => grabKillSquashEnd;
    public float GrabKillShrinkStart => grabKillShrinkStart;
    public float GrabKillCrumbTime => grabKillCrumbTime;
    public float GrabKillCrushNormalizedTime => grabKillCrushNormalizedTime;
    public float GrabKillDuration => GrabTiming.TotalSeconds; // 잡기 동작 전체 길이(선딜레이 + 클립 + 후딜레이)

    // GrabKill 상태를 재생 중이면 진행도(0~1), 아니면 -1.
    public float GrabKillProgress
    {
        get
        {
            if (animator == null) return -1f;
            AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
            return state.shortNameHash == GrabKillStateHash ? state.normalizedTime : -1f;
        }
    }

    // 촉수 돌진 애니메이션은 이동(TentacleDashDuration, 0.25초)보다 길다(클립 약 2초). 예전에는 이동이 끝나는 즉시
    // Walk/Idle로 바꿔 동작의 앞부분만 보였다(㉚-B). 이제 GrabKill처럼 클립 길이만큼 TentacleDash 상태를 유지하고
    // (이동은 처음 구간만, 나머지는 자리에서 마무리 — 그동안 이동·재돌진 입력 무시), 끝나면 Idle/Walk로 돌아간다.
    // 돌진 경로에 쿠키가 있으면 그 앞에서 멈추기만 한다 — 자동 처형은 없앴다(GameFixPlan.md F1, 잡기는 조준 + E).
    private const string TentacleDashClipKeyword = "TentacleDash";
    private const string CookieLayerName = "Cookie"; // 파괴된 쿠키는 BrokenCookie 레이어로 옮겨져 자동 제외된다
    private float tentacleDashAnimDuration;
    private float tentacleDashAnimRemaining;
    private int cookieLayerMask;
    private readonly RaycastHit[] dashSweepHits = new RaycastHit[8];

    // 돌진 준비 자세(§69 F2): 키를 누르면 DashWindupSeconds 동안 제자리에서 방향을 고정했다가 나간다. 후딜: 이동이 끝나고 DashRecoverSeconds 뒤부터
    // 움직이거나 잡을 수 있다(동작은 움직이지 않으면 끝까지 이어진다). 예전에는 클립 길이(약 2초) 내내 묶였다.
    public const float DashWindupSeconds = 0.35f;
    public const float DashRecoverSeconds = 0.4f;
    private float dashWindupRemaining;
    private Vector3 dashWindupForward;
    private float dashRecoverAt = -1f;
    private bool jumpRequested;

    public bool IsDashWindingUp => dashWindupRemaining > 0f;
    public bool IsTentacleDashing => IsDashWindingUp || tentacleDash.IsDashing || (tentacleDashAnimRemaining > 0f && (dashRecoverAt < 0f || Time.time < dashRecoverAt));
    public float DashCooldownLeft => tentacleDash.CooldownLeft; // 스킬 칸(SkillHud, §26 H9)

    // 괴물 체격에 맞는 3인칭 카메라 설정 — 본인 조작 카메라와 관전 카메라(SpectatorController)가 같은 값을 쓴다.
    public float CameraTargetHeight => eyeSocket != null ? eyeSocket.position.y - transform.position.y : cameraTargetHeight;
    public float CameraDistance => cameraDistance;
    public bool IsLocallyControlled => pv != null && pv.IsMine;
    public bool CanRespawn => enabled; // Request1127 6부 G8: 죽으면 MonsterEscapeState가 enabled=false

    // IGameCharacter — 관전·카메라가 캐릭터 종류를 몰라도 되도록 하는 공통 계약(research.md §12 E1).
    public CharacterRole Role => CharacterRole.Monster;
    public NetEntity View => pv;
    public bool IsSpectatable => true;
    public bool IsBroken => false;              // IGameCharacter(6단계): 괴물은 부서지지 않는다
    public bool IsDodgeInvulnerable => false;   // IGameCharacter(6단계): 괴물은 구르기 무적이 없다
    public bool CanInteract => !IsGrabKilling && !IsTentacleDashing && !IsStunned && !IsSlamming && !IsWarpLocked; // 처형·돌진 연출·기절·내려찍기·순간이동 연출 중에는 상호작용 불가(Request1206 Q8 — 잡기·바주카·스킬 입구도 이것을 본다)

    // ---------------- §110 W 내려찍기(무지개 상자) ----------------
    private MonsterSlamAction slamAction;
    public MonsterSlamAction Slam => slamAction ??= new MonsterSlamAction(this);
    private float slamRemaining, slamApproachLeft;
    private Vector3 slamStand, slamFace;
    private static readonly int SlamHeightHash = Animator.StringToHash("SlamHeight");
    public bool IsSlamming => slamRemaining > 0f;
    public Vector3 SlamLookPoint => slamFace;   // 1인칭 카메라가 내려다볼 곳(상자 윗면)
    private Transform slamHead;
    public Transform SlamHead => slamHead != null ? slamHead : (slamHead = EscapeCue.FindDeep(transform, "Head"));
    // 허리를 얼마나 숙이는지(바닥용 1 ~ 허리 높이용 0.4) — 1인칭 눈이 머리를 따라 내려오는 정도
    public float SlamBend => animator != null ? Mathf.Lerp(1f, 0.4f, animator.GetFloat(SlamHeightHash)) : 1f;

    // 술래 본인(MonsterSlamAction)이 부른다 — 모두의 화면에서 같은 동작(높이 섞기 포함)
    public void BeginSlam(Vector3 stand, Vector3 target, float blend, bool finalBlow) =>
        NetRpc.ToAll(pv.ViewID, OpSlamStart, stand, target, blend, finalBlow); // §115 S4a

    // [PunRPC] (§115 S4a: NetRpc → OnNetRpc로 받는다)
    private void SlamStart(Vector3 stand, Vector3 target, float blend, bool finalBlow, NetRpcInfo info)
    {
        if (info.Sender != null && pv.Owner != null && info.Sender.ActorNumber != pv.Owner.ActorNumber) return; // 주인만
        if (animator != null) animator.SetFloat(SlamHeightHash, Mathf.Clamp01(blend));
        slamRemaining = SlamRules.Seconds;
        slamApproachLeft = SlamRules.ApproachSeconds;
        slamStand = stand;
        slamFace = target;
        // if (finalBlow) GameAudio.PlayAt(SoundId.RainbowSlamRoar, transform.position);   // 마지막 한 번 — 포효
        // 사용자(2026-11-26): 내려찍을 때마다 포효하면서 찍는다. 본인은 2D(카메라가 높이 빠져도 또렷), 남은 술래 몸에서(처형 소리와 같은 방식)
        GameAudio.PlayCharacter(SoundId.RainbowSlamRoar, this);
        ChangeState(MonsterMoveState.Slam);
    }

    public void EndSlam()
    {
        slamRemaining = 0f;
        if (pv.IsMine) ChangeState(MonsterMoveState.Idle);
    }

    // 들어 올리는 동안 알맞은 자리로 다가서며 대상 쪽으로 돈다(물리 스텝)
    private void FixedUpdateSlam()
    {
        Vector3 face = slamFace - rb.position; face.y = 0f;
        if (face.sqrMagnitude > 1e-4f) rb.MoveRotation(Quaternion.RotateTowards(rb.rotation, Quaternion.LookRotation(face), 540f * Time.fixedDeltaTime));
        Vector3 v = Vector3.zero;
        if (slamApproachLeft > 0f)
        {
            Vector3 to = slamStand - rb.position; to.y = 0f;
            v = to / Mathf.Max(slamApproachLeft, Time.fixedDeltaTime);
            if (v.magnitude > 12f) v = v.normalized * 12f;
            slamApproachLeft -= Time.fixedDeltaTime;
        }
        rb.linearVelocity = new Vector3(v.x, Mathf.Min(rb.linearVelocity.y, 0f), v.z);
    }
    private StunReceiver stun; // 도구에 맞아 기절(EscapePlan.md §1.8, D24 — 괴물은 세 도구 모두에 기절)
    public bool IsStunned => stun != null && stun.IsStunned;

    // §115 S4a: 감싸는 층 개체 메시지 동작 번호(예전 RPC 이름 자리)
    private const byte OpSlamStart = 1;
    private const byte OpDashIntent = 2;
    private const byte OpDashStarted = 3;
    private const byte OpDashEnd = 4;

    void INetRpcTarget.OnNetRpc(byte op, object[] a, in NetRpcInfo info)
    {
        switch (op)
        {
            case OpSlamStart: SlamStart((Vector3)a[0], (Vector3)a[1], (float)a[2], (bool)a[3], info); break;
            case OpDashIntent: DashIntent((Vector3)a[0], (Vector3)a[1], (double)a[2], info); break;
            case OpDashStarted: DashStarted((double)a[0], info); break;
            case OpDashEnd: DashEnd((Vector3)a[0], info); break;
        }
    }

    private void OnEnable()
    {
        CharacterRegistry.Register(this);
        NetSync.Register(this); // §115 S4b
    }

    private void OnDisable()
    {
        CharacterRegistry.Unregister(this);
        NetSync.Unregister(this); // §115 S4b
    }

    private void Awake()
    {
        groundDetector = new CharacterGroundDetector(groundLayer, GroundCheckDistance);
        stun = gameObject.AddComponent<StunReceiver>();
        stun.Init(5.2f);
        gameObject.AddComponent<MonsterAudio>().Init(this); // 괴물 소리(SoundPlan.md S4)
        if (EscapeSessions.Current.IsActive) gameObject.AddComponent<MonsterEscapeState>().Init(this);
        gameObject.AddComponent<BazookaSkill>().Init(this);   // §90 B3 바주카포(탈출 모드 사냥 시간에만 쓴다)
        if (!pv.IsMine) return;

        // HideOrSeekPlayer.Awake()와 동일한 "Main Camera에 나를 넘긴다" 패턴 — 쿠키용 3인칭 궤도
        // 카메라를 그대로 재사용하되, 괴물 체격에 맞게 시선 높이/거리만 바꿔 넘긴다. 예전에는 씬에 없는
        // MonsterFirstPersonCamera를 ?.로 찾아 조용히 실패해 카메라가 고정돼 있었다(§23.4.1).
        var camCtrl = Camera.main != null ? Camera.main.GetComponent<Camera_Ctrl>() : null;
        if (camCtrl == null)
        {
            Debug.LogError("MonsterController: Camera_Ctrl not found on Main Camera.");
            return;
        }

        camCtrl.InitCamera(gameObject, CameraTargetHeight, CameraDistance);

        // 1인칭/3인칭 선택(GameFixPlan.md F6). 기본값은 GameSettings.MonsterDefaultView.
        viewSwitcher = gameObject.AddComponent<MonsterViewSwitcher>();
        viewSwitcher.Init(this, eyeSocket != null ? eyeSocket : transform);
    }

    // 괴물 캐릭터는 괴물로 정해진 사람만 만든다(MonsterJoinController). 조작된 클라이언트가 PhotonNetwork.Instantiate로 직접 만든
    // 괴물은 방장이 지우고, 다른 화면은 숨긴다(AuditFixPlan.md §2 — 가짜 괴물로 처형을 보내는 경로 차단). 오프라인 시험은 제외.
    private bool RejectIfNotMonster()
    {
        if (Net.Session.IsOffline || !RoomState.IsInRoom() || pv == null || pv.Owner == null || !RoomState.HasMonster()) return false;
        if (RoomState.IsMonster(pv.Owner.ActorNumber)) return false;
        Debug.LogWarning($"[MonsterController] Actor {pv.Owner.ActorNumber} is not a monster but owns a monster character. Removing it.");
        // if (Net.Session.IsHost) PhotonNetwork.Destroy(gameObject);
        if (Net.Session.IsHost) NetEntities.Despawn(gameObject); // §115 S4c
        else gameObject.SetActive(false);
        return true;
    }

    // 조준한 쿠키를 잡는다(GameFixPlan.md F1). CharacterInteractor가 E키 입력 때 다른 상호작용보다 먼저 부른다.
    public bool TryGrabAimTarget() => grabKillTrigger != null && grabKillTrigger.TryGrabAimTarget();

    private void Start()
    {
        if (RejectIfNotMonster()) return;
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = !pv.IsMine; // 원격은 물리 시뮬레이션 끔(HideOrSeekPlayer.Start()와 동일 이유)
        if (pv.IsMine)
        {
            rb.useGravity = true;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; // TentacleDash 고속 이동 대비
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.constraints = RigidbodyConstraints.FreezeRotation; // 회전은 FixedUpdate()에서 rb.MoveRotation으로 직접 제어
        }

        var capsule = GetComponent<CapsuleCollider>();
        if (capsule != null)
        {
            Vector3 s = transform.lossyScale;
            bodyRadius = capsule.radius * Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.z));
            bodyHeight = capsule.height * Mathf.Abs(s.y);
            if (pv.IsMine)
            {
                passThrough = new DashPassThrough(capsule, new MarkedPropFilter(), ~GameLayers.ItemOnlyMask);
                skipPassable = c => passThrough.IsIgnored(c);
            }
        }

        tentacleDashAnimDuration = FindClipLength(TentacleDashClipKeyword, GameSettings.Current.TentacleDashDuration);
        cookieLayerMask = LayerMask.GetMask(CookieLayerName);
        if (cookieLayerMask == 0) Debug.LogWarning($"[MonsterController] Layer '{CookieLayerName}' not found. Tentacle dash cannot stop before cookies.");
    }

    private float FindClipLength(string keyword, float fallback)
    {
        if (animator == null || animator.runtimeAnimatorController == null) return fallback;
        foreach (var clip in animator.runtimeAnimatorController.animationClips)
        {
            if (clip != null && clip.name.Contains(keyword)) return clip.length;
        }
        Debug.LogWarning($"[MonsterController] Animation clip containing '{keyword}' not found. Using {fallback}s.");
        return fallback;
    }

    private void Update()
    {
        if (!pv.IsMine)
        {
            if (!TickRemoteDash()) networkSync.Interpolate(transform, Time.deltaTime);
            ChangeState(networkSync.RemoteState);
            if (slamRemaining > 0f) slamRemaining -= Time.deltaTime;   // §110 W 원격: 동작 길이만큼
            return;
        }

        tentacleDash.TickCooldown(Time.deltaTime);
        bool actionBusy = IsSlamming || IsDashWindingUp || tentacleDash.IsDashing || tentacleDashAnimRemaining > 0f;
        if (CutsForWarp(actionBusy, actionBusy && IsWarpLocked))
        {
            // Request1206 순간이동 연출이 시작되면 진행 중인 돌진 준비·돌진·내려찍기를 끊는다(기절로 끊는 경로와 같다). 돌진 끝 알림은 바로 아래에서 보낸다.
            if (IsSlamming) Slam.Cancel(Time.time);
            StopDashForGrab();
        }
        if (dashIntentOpen && !IsDashWindingUp && !tentacleDash.IsDashing)
        {
            // 예고한 돌진의 이동이 끝났다(다 감·벽·닿음·취소) — 다른 화면이 여기서 멈추게 알린다(§70.2.5 D6).
            dashIntentOpen = false;
            NetRpc.ToOthers(pv.ViewID, OpDashEnd, rb.position); // §115 S4a
        }

        if (IsGrabKilling)
        {
            // 처형 연출 중에는 제자리에서 GrabKill 상태를 유지한다 — 상태가 유지돼야 직렬화로 원격에도 전달된다.
            // Request1202 P1 #8: 선딜레이(제자리 준비) → 끝나는 순간 GrabKill 클립과 잡기 요청 → 클립 뒤 후딜레이까지 묶는다.
            moveInput = Vector3.zero;
            GrabActionClock.Step step = grabAction.Tick(Time.deltaTime);
            if ((step & GrabActionClock.Step.Struck) != 0)
            {
                ChangeState(MonsterMoveState.GrabKill);
                if (grabKillTrigger != null) grabKillTrigger.Strike();
            }
            if ((step & GrabActionClock.Step.Ended) == 0) return;

            if (grabKillTrigger != null) grabKillTrigger.ResetTrigger();
            Actions.Leave(MonsterActionKind.Grab, Time.time); // §109 B
            ChangeState(MonsterMoveState.Idle);
        }

        if (IsSlamming)
        {
            // §110 W 내려찍기 중에는 이동 입력을 받지 않는다(자리·방향은 FixedUpdateSlam). 기절하면 끊는다.
            moveInput = Vector3.zero;
            if (IsStunned) Slam.Cancel(Time.time);
            else Slam.Tick(Time.time);
            if (IsSlamming) return;
        }

        if (IsDashWindingUp)
        {
            // 준비 자세: 제자리에서 방향을 고정한다. 끝나면 고정한 방향으로 나간다(§69 F2).
            moveInput = Vector3.zero;
            // 예고한 출발 시각(공용 시계)에 끝낸다 — 프레임이 끊겨 Time.deltaTime이 실제 시간보다 덜 흘러도 예고와 어긋나지 않게(§70.2).
            dashWindupRemaining -= Time.deltaTime;
            if (dashWindupRemaining > 0f && NetAuthority.Time < dashMoveStartsAt) return;
            dashWindupRemaining = 0f;
            if (!IsWarpLocked && !IsStunned && !IsSkillSealed && tentacleDash.TryStartDash(dashWindupForward)) // Request1202 P1 #9 준비 중 봉인되면 나가지 않는다(기절과 같이 취소)
            {
                if (passThrough != null) passThrough.Begin(rb.position, dashWindupForward, GameSettings.Current.TentacleDashDistance, bodyRadius, bodyHeight);
                // 실제로 출발했다고 늘 알린다(§71 C1) — 다른 화면은 이것을 받은 뒤에만 길을 따라 움직인다(준비 중 기절·잡기로 취소되면 움직이지 않음).
                if (dashIntentOpen) NetRpc.ToAll(pv.ViewID, OpDashStarted, System.Math.Max(NetAuthority.Time, dashMoveStartsAt)); // §115 S4a

                tentacleDashAnimRemaining = Mathf.Max(tentacleDashAnimDuration, GameSettings.Current.TentacleDashDuration);
                dashRecoverAt = -1f;
                ChangeState(MonsterMoveState.TentacleDash);
                return;
            }
        }

        if (tentacleDashAnimRemaining > 0f)
        {
            // 돌진 동작(이동 구간은 FixedUpdate의 돌진 이동이 맡음). 이동이 끝나고 DashRecoverSeconds가 지나면 입력이 있을 때 동작을 끊고 움직인다.
            tentacleDashAnimRemaining -= Time.deltaTime;
            if (!tentacleDash.IsDashing && dashRecoverAt < 0f) dashRecoverAt = Time.time + DashRecoverSeconds;
            bool recovered = !tentacleDash.IsDashing && Time.time >= dashRecoverAt;
            bool wantsAction = ReadCameraRelativeMoveInput() != Vector3.zero || PlayerInput.JumpPressed || PlayerInput.TentacleDashPressed;
            if (tentacleDashAnimRemaining > 0f && !(recovered && wantsAction))
            {
                moveInput = Vector3.zero;
                return;
            }
            tentacleDashAnimRemaining = 0f;
        }

        if (IsWarpLocked)
        {
            // §90 T2·Request1206 연출 중에는 입력을 받지 않는다. 걸어 들어감·나옴은 MonsterWarpPresenter가 WarpHold로 몸을 옮기고, 여기서는 동작만 Walk로 둔다.
            moveInput = Vector3.zero;
            ChangeState(WarpLockedState(MonsterWarpPresenter.LocalWalking));
            return;
        }

        if (IsStunned)
        {
            // 기절 중에는 움직이지 않는다(돌진·잡기도 불가).
            moveInput = Vector3.zero;
            ChangeState(MonsterMoveState.Idle);
            return;
        }

        moveInput = ReadCameraRelativeMoveInput();
        if (PlayerInput.JumpPressed && groundDetector.IsGrounded(transform.position)) jumpRequested = true; // 점프(§69 F1)

        // 입력 키는 좌Shift로 확정(사용자 확인, GameRule.md v3.4) — InputBindings의 TentacleDashKey에서 바꿀 수 있다.
        // 쿠키의 Shift(질주)와는 서로 다른 캐릭터 클래스에서 각자 로컬로 읽는 입력이라 충돌 없음.
        // 누르면 바로 나가지 않고 준비 자세(DashWindupSeconds) 뒤에 그때 보던 방향으로 나간다(§69 F2).
        if (PlayerInput.TentacleDashPressed && tentacleDash.CooldownLeft <= 0f && !tentacleDash.IsDashing && !IsSkillSealed) // Request1202 P1 #9 봉인 중에는 돌진 못 함
        {
            dashWindupRemaining = DashWindupSeconds;
            dashWindupForward = viewSwitcher != null && viewSwitcher.IsFirstPerson ? viewSwitcher.YawRotation * Vector3.forward : transform.forward;
            // 돌진 예고(§70.2.5 D1): 준비 자세(0.35초)가 지연보다 길어, 출발 전에 방장과 모든 화면이 돌진 길을 안다.
            dashIntentOpen = true;
            dashMoveStartsAt = NetAuthority.Time + DashWindupSeconds;
            NetRpc.ToAll(pv.ViewID, OpDashIntent, rb.position, dashWindupForward, dashMoveStartsAt); // §115 S4a
            moveInput = Vector3.zero;
            ChangeState(MonsterMoveState.TentacleDashWindup);
        }
        else if (moveInput != Vector3.zero && !tentacleDash.IsDashing)
            ChangeState(MonsterMoveState.Walk);
        else if (!tentacleDash.IsDashing)
            ChangeState(MonsterMoveState.Idle);
    }

    // §90 B3 바주카포 조준 중 걷기 배율(BazookaSkill이 정한다).
    public float AimSpeedScale { get; set; } = 1f;
    // §90 T2 순간이동: 벽장 문이 열릴 때까지(PhotonNetwork.Time) 움직이지 못한다.
    // Request1206: 잠금 판단은 IsWarpLocked(MonsterWarpRules.Locked)로 옮겼다. 값을 넣는 곳(MonsterWarpPresenter)이 남아 있어 둔다 — 더는 읽지 않는다.
    public double WarpLockedUntil { get; set; }

    // §92-5 순간이동 바닥 뚜껑 아래에서 기다리고 올라오는 동안 물리를 끄고 자리를 직접 정한다(MonsterWarpPresenter).
    public bool WarpHeld { get; private set; }

    public void WarpHold(Vector3 position)
    {
        if (rb == null || !IsLocallyControlled) return;
        if (!WarpHeld)
        {
            rb.linearVelocity = Vector3.zero;
            rb.isKinematic = true;
            WarpHeld = true;
            rb.position = position;
            transform.position = position;
            return;
        }
        rb.MovePosition(position);
    }

    public void WarpRelease()
    {
        if (!WarpHeld) return;
        WarpHeld = false;
        if (rb == null) return;
        rb.isKinematic = false;
        rb.linearVelocity = Vector3.zero;
    }

    // §90 이동속도 배율: 바주카 조준 × 껌에 맞음(방장 상태 Slows).
    public float MoveSpeedScale()
    {
        return MonsterModifiers.Speed(this);   // §99.5 조준·껌·마지막 재료(IMonsterModifier)
    }

    // Rigidbody 조작은 물리 스텝에서만(HideOrSeekPlayer.FixedUpdate()와 동일 관례).
    private void FixedUpdate()
    {
        if (!pv.IsMine) return;
        if (passThrough != null) passThrough.Tick(tentacleDash.IsDashing, Time.time);   // 돌진이 끝나면 빠져나온 소품부터 다시 막는다(§106 Q3)
        if (WarpHeld) return;   // §92-5 뚜껑 아래(물리 끔)
        if (IsSlamming) { FixedUpdateSlam(); return; }   // §110 W

        if (tentacleDash.IsDashing && FixedUpdateDash()) return;
        if (IsDashWindingUp)
        {
            // 준비 자세 동안 제자리·방향 고정(1인칭 시점을 돌려도 몸은 돌지 않는다)
            rb.linearVelocity = new Vector3(0f, Mathf.Min(rb.linearVelocity.y, 0f), 0f);
            rb.MoveRotation(Quaternion.LookRotation(dashWindupForward));
            return;
        }

        float verticalVelocity = rb.linearVelocity.y;
        if (jumpRequested)
        {
            jumpRequested = false;
            verticalVelocity = Mathf.Sqrt(2f * Mathf.Abs(Physics.gravity.y) * jumpHeight);
        }
        if (wasDashing)
        {
            // 돌진이 끝난 첫 스텝: 오르막 돌진의 위 속도가 이어져 튀어 오르지 않게 한다(아래 속도는 중력에 맡긴다).
            wasDashing = false;
            verticalVelocity = Mathf.Min(verticalVelocity, 0f);
        }

        // transform.rotation 직접 대입 대신 rb.MoveRotation — Rigidbody 보간이 인식하는 회전만 갱신해야
        // 매 물리 스텝마다 회전이 튀지 않는다(쿠키에서 고친 Bug-fix-plan.md §13과 같은 이유).
        // 1인칭이면 몸은 카메라의 수평 방향을 바라본다(조준과 몸 앞 방향을 맞춤). 3인칭이면 이동 방향을 바라본다.
        if (viewSwitcher != null && viewSwitcher.IsFirstPerson)
            rb.MoveRotation(viewSwitcher.YawRotation);
        else if (moveInput != Vector3.zero)
            rb.MoveRotation(MoveTurn.Step(rb.rotation, moveInput, Time.fixedDeltaTime)); // 3인칭 이동은 720°/초로 따라 돈다(§78 R3) — 1인칭·돌진 준비는 위에서 바로

        // Vector3 horizontal = moveInput * speed;
        Vector3 horizontal = moveInput * speed * MoveSpeedScale();   // §90 껌(50%)·바주카 조준(50%)
        // 공중에서 벽을 향해 밀면 마찰로 벽에 붙는다 — 쿠키와 같은 규칙으로 벽을 향한 성분을 뺀다(§41 ㊴).
        if (!groundDetector.IsGrounded(transform.position)) horizontal = groundDetector.RemoveWallPush(horizontal);
        rb.linearVelocity = new Vector3(horizontal.x, verticalVelocity, horizontal.z);
    }

    // 돌진 한 물리 스텝(Bug-fix-plan.md §41 ㊳). 지면 법선을 따라 꺾은 속도로 움직이고(오르막·내리막·요철), 볼록한 언덕 꼭대기에서는
    // 지면에 붙이며, 벽에 막히면 이동을 끝낸다. 충돌·연속 충돌 판정은 물리 엔진이 맡는다(예전 MovePosition은 지형을 뚫었다).
    // 이번 스텝을 돌진으로 처리했으면 true, 막혀서 방금 끝났으면 false(호출부가 일반 이동으로 이어서 처리).
    private bool FixedUpdateDash()
    {
        Vector3 position = rb.position;
        if (wasDashing) tentacleDash.ReportProgress(lastDashExpected, Vector3.Distance(position, lastDashPosition));
        if (!tentacleDash.IsDashing) return false;
        wasDashing = true;

        GameSettingsSO settings = GameSettings.Current;
        float dt = Time.fixedDeltaTime;
        // 한 스텝에 돌진 속도(초당 80m)로 1.6m를 가므로, 최대 경사의 내리막·언덕 꼭대기에서는 한 스텝 사이에 지면이
        // "스텝 길이 × tan(최대 경사)"만큼 떨어질 수 있다. 붙이기 거리를 그만큼 늘려야 경사를 따라 내려간다(고정 0.6m로는 약 20°까지만 따라가
        // 실측에서 3~8m 떠올랐다). 그보다 급한 낙차(낭떠러지)는 붙이지 않고 떨어진다.
        float snapDistance = settings.TentacleDashGroundSnap + tentacleDash.DashSpeed * dt * Mathf.Tan(settings.TentacleDashMaxSlope * Mathf.Deg2Rad);
        bool nearGround = TryProbeGround(position, snapDistance, out float gap, out Vector3 groundNormal);

        Vector3 velocity = tentacleDash.DashVelocity(nearGround, groundNormal, settings.TentacleDashMaxSlope);
        if (nearGround)
        {
            // 경사를 따르되, 발밑과 지면 사이가 벌어졌으면(초속 80m라 지형 곡률만으로도 한 스텝에 0.1~0.5m 뜬다) 그 틈을
            // 이번 스텝에 메우는 아래 속도를 더한다. 예전에는 "직전 스텝이 접지일 때만" 붙여서, 한 번 뜨면 경사 방향의 위 속도를
            // 그대로 가진 채 언덕 꼭대기에서 8m 넘게 튀어 올랐다.
            if (gap > GroundedGap) velocity.y -= gap / dt;
        }
        else
        {
            // 낭떠러지 등 붙이기 거리 밖: 중력에 맡기되 위 속도는 남기지 않는다(돌진이 발사대가 되지 않게).
            velocity.y = Mathf.Min(rb.linearVelocity.y, 0f);
        }

        bool stopBeforeCookie = TryStopBeforeCookieOnDashPath(velocity * dt, out float travel, out HideOrSeekPlayer hitCookie, out DecoyView hitDecoy);
        if (stopBeforeCookie)
            velocity = velocity.normalized * (travel / dt); // 쿠키 앞까지 움직이고 그 자리에서 잡는다(§69 F2 — 25번, 예전에는 멈추기만)

        rb.linearVelocity = velocity;
        lastDashPosition = position;
        lastDashExpected = velocity.magnitude * dt;
        tentacleDash.TickDash(dt);
        if (stopBeforeCookie)
        {
            tentacleDash.Cancel(); // 돌진 이동만 끝낸다 — 애니메이션 마무리는 그대로 이어진다
            if (grabKillTrigger != null) grabKillTrigger.TryCatchOnContact(hitCookie, hitDecoy, position + velocity * dt); // 닿으면 잡는다(구르는 쿠키·감옥 풍선은 빠진다)
        }
        return true;
    }

    // ---------------- 돌진 예고(§70.2.5) ----------------

    private bool dashIntentOpen;      // 본인: 예고를 보냈고 아직 끝을 알리지 않았다
    private double dashMoveStartsAt;  // 본인: 예고한 출발 시각(공용 시계)
    private DashWindow remoteDash;    // 원격: 받은 예고
    private bool remoteDashConfirmed; // 원격: 실제 출발 알림(DashStarted)을 받았다
    private const float RemoteConfirmWait = 0.6f; // 예고한 출발 뒤 이만큼 안에 출발 알림이 없으면 예고를 버린다
    private bool remoteDashEnded;
    private Vector3 remoteDashEndPosition;
    private float remoteDashHoldUntil;
    private const float RemoteDashEndWait = 0.3f;   // 이동이 끝난 뒤 끝 알림을 기다리는 시간
    private const float RemoteDashHoldSeconds = 0.4f; // 끝난 자리에서 위치 패킷이 따라올 때까지 버티는 시간
    private const float RemoteDashCatchUp = 1.5f;   // 받은 위치가 끝 자리에 이만큼 가까워지면 평소 보간으로 돌아간다(m)

    // 준비 자세가 시작됐다: 시작 위치·방향·출발 시각. 모든 화면이 적어 두고(방장은 검사), 원격 화면은 출발 시각부터 그 길을 따라 그린다.
    // [PunRPC] (§115 S4a: NetRpc → OnNetRpc로 받는다)
    private void DashIntent(Vector3 start, Vector3 direction, double moveStartsAt, NetRpcInfo info)
    {
        if (pv == null || info.Sender == null || info.Sender != pv.Owner) return;
        direction.y = 0f;
        if (direction.sqrMagnitude < 1e-6f) return;
        GameSettingsSO settings = GameSettings.Current;
        var window = new DashWindow
        {
            Start = start, Direction = direction.normalized, MoveStartsAt = moveStartsAt,
            Speed = settings.TentacleDashDistance / settings.TentacleDashDuration, Distance = settings.TentacleDashDistance,
        };
        bool validate = NetAuthority.IsAuthority && !pv.IsMine;
        float offPath = 0f;
        if (validate && PositionHistory.TryGet(pv.ViewID, out PositionTrack track)
            && track.TryMinDistance(start, info.SentServerTime - NetSecurityRules.GrabRewindWindow, NetAuthority.Time, track.NewestPoint, out float off)) offPath = off;
        if (!MonsterDashLedger.Record(pv.ViewID, window, info.SentServerTime, DashWindupSeconds, MonsterModifiers.Cooldown(settings.TentacleDashCooldown), validate, offPath)) return;
        if (pv.IsMine) return;
        remoteDash = window;
        remoteDashEnded = false;
        remoteDashConfirmed = false;
    }

    // 예고보다 늦게 출발했다(본인 → 모두): 출발 시각만 옮긴다(1초 안까지).
    // [PunRPC] (§115 S4a: NetRpc → OnNetRpc로 받는다)
    private void DashStarted(double actualStart, NetRpcInfo info)
    {
        if (pv == null || info.Sender == null || info.Sender != pv.Owner) return;
        MonsterDashLedger.Delay(pv.ViewID, actualStart); // 늦었으면 판정 창을 옮긴다(늦지 않았으면 그대로)
        if (!pv.IsMine && remoteDash.IsValid && !remoteDashEnded)
        {
            if (actualStart > remoteDash.MoveStartsAt && actualStart - remoteDash.MoveStartsAt <= MonsterDashLedger.MaxStartDelay) remoteDash.MoveStartsAt = actualStart;
            remoteDashConfirmed = true;
        }
    }

    // 돌진 이동이 끝난 자리(본인 → 다른 화면).
    // [PunRPC] (§115 S4a: NetRpc → OnNetRpc로 받는다)
    private void DashEnd(Vector3 position, NetRpcInfo info)
    {
        if (pv == null || pv.IsMine || info.Sender == null || info.Sender != pv.Owner || !remoteDash.IsValid) return;
        if (!remoteDashConfirmed) { remoteDash = default; return; } // 출발하지 않고 취소됐다(기절·잡기)
        remoteDashEnded = true;
        remoteDashEndPosition = position;
        remoteDashHoldUntil = Time.time + RemoteDashHoldSeconds;
    }

    // 원격 화면: 예고된 돌진을 출발 시각부터 직접 그린다 — 위치 패킷(초당 10번)으로는 초속 68 m가 순간이동으로 보인다(§70.2.5 D6).
    // 이번 프레임을 돌진으로 그렸으면 true(평소 보간을 건너뛴다).
    private bool TickRemoteDash()
    {
        if (!remoteDash.IsValid) return false;
        double now = NetAuthority.Time;
        if (!remoteDashEnded)
        {
            if (!remoteDashConfirmed)
            {
                // 출발 알림 전: 평소 보간(제자리). 너무 오래 안 오면 취소로 본다.
                if (now > remoteDash.MoveStartsAt + RemoteConfirmWait) remoteDash = default;
                return false;
            }
            if (now > remoteDash.MoveEndsAt + RemoteDashEndWait) { remoteDash = default; return false; }
            Vector3 point = remoteDash.PointAt(now);
            point.y = transform.position.y;
            // 바닥은 지금 높이 + 1 m에서 찾는다(§72 E8 — 3 m 위에서 쏘면 낮은 천장 위로 올라갔다)
            if (Physics.Raycast(point + Vector3.up * 1f, Vector3.down, out RaycastHit ground, 6f, groundLayer, QueryTriggerInteraction.Ignore)
                && ground.point.y - transform.position.y < 1.5f) point.y = ground.point.y;
            // 출발 알림이 늦게 와도 순간이동하지 않게 돌진 속도의 2배로 따라잡는다(§71 C1)
            transform.position = Vector3.MoveTowards(transform.position, point, remoteDash.Speed * 2f * Time.deltaTime);
            transform.rotation = Quaternion.LookRotation(remoteDash.Direction);
            return true;
        }
        // 끝난 자리에서 버틴다 — 받은 위치가 아직 뒤쪽이라 평소 보간으로 돌아가면 뒤로 끌려갔다가 다시 온다.
        if (Time.time > remoteDashHoldUntil || (networkSync.RemotePosition - remoteDashEndPosition).sqrMagnitude < RemoteDashCatchUp * RemoteDashCatchUp)
        {
            remoteDash = default;
            return false;
        }
        transform.position = Vector3.MoveTowards(transform.position, remoteDashEndPosition, 60f * Time.deltaTime);
        return true;
    }

    // 발밑 지면까지의 거리와 법선. 몸 아래 반구 중심보다 조금 위에서 몸보다 작은 구를 내려 훑는다(시작 겹침 방지).
    private bool TryProbeGround(Vector3 feet, float snapDistance, out float gap, out Vector3 normal)
    {
        float probeRadius = bodyRadius * 0.9f;
        float lift = bodyRadius + GroundProbeLift;
        float startClearance = lift - probeRadius; // 탐침 구 바닥과 발바닥 사이
        System.Func<Collider, bool> skip = passThrough != null && passThrough.IgnoredCount > 0 ? skipPassable : null;   // §106 D4 뚫는 소품 윗면은 땅이 아니다
        if (groundDetector.TryGetGround(feet + Vector3.up * lift, probeRadius, startClearance + snapDistance, skip, out RaycastHit hit))
        {
            gap = Mathf.Max(0f, hit.distance - startClearance);
            normal = hit.normal;
            return true;
        }
        gap = float.PositiveInfinity;
        normal = Vector3.up;
        return false;
    }

    // 벽 접촉을 모은다(공중에서 벽에 붙지 않게, §41 ㊴). 물리 소유자만.
    private void OnCollisionStay(Collision collision)
    {
        if (pv.IsMine) groundDetector.RecordContacts(collision);
    }

    // 이번 스텝의 돌진 경로에 살아 있는 쿠키(스파이 포함)가 있으면 그 앞까지의 거리를 돌려준다. 처형은 하지 않는다
    // (GameFixPlan.md F1). 초속 80m라 한 스텝에 1m 넘게 움직여, 그대로 부딪히면 물리 엔진이 쿠키를 튕겨 날릴 수 있다.
    private const float DashStopMargin = 0.1f;

    private bool TryStopBeforeCookieOnDashPath(Vector3 step, out float travel, out HideOrSeekPlayer hitCookie, out DecoyView hitDecoy)
    {
        travel = 0f;
        hitCookie = null;
        hitDecoy = null;
        float distance = step.magnitude;
        if (cookieLayerMask == 0 || distance <= 0f) return false;

        // 충돌 캡슐(반지름 약 0.31m)은 겉모습(앞면 약 1.87m)보다 훨씬 작다. 캡슐 기준으로 멈추면 겉보기에 몸이 쿠키를
        // 덮으므로, 겉모습 앞면이 쿠키에 닿기 직전에 멈춘다. 그러면 쿠키는 바로 잡기 거리 안에 들어온다.
        // 그만큼 앞을 미리 살펴야 이번 스텝에 이미 너무 가까이 가는 일이 없다.
        float lookAhead = (grabKillTrigger != null ? Mathf.Max(0f, grabKillTrigger.BodyFrontOffset - bodyRadius) : 0f) + DashStopMargin;

        Vector3 direction = step / distance;
        Vector3 origin = rb.position + Vector3.up * (bodyRadius + GroundProbeLift);
        int count = Physics.SphereCastNonAlloc(origin, bodyRadius, direction, dashSweepHits, distance + lookAhead,
            cookieLayerMask, QueryTriggerInteraction.Ignore);

        float nearest = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            var cookie = dashSweepHits[i].collider.GetComponentInParent<HideOrSeekPlayer>();
            DecoyView decoy = cookie == null ? dashSweepHits[i].collider.GetComponentInParent<DecoyView>() : null;
            if (cookie != null ? (cookie.gameObject == gameObject || cookie.IsBroken) : (decoy == null || !decoy.IsCatchable)) continue;
            if (dashSweepHits[i].distance >= nearest) continue;
            nearest = dashSweepHits[i].distance;
            hitCookie = cookie;
            hitDecoy = decoy;
        }
        if (nearest == float.MaxValue) return false;

        travel = Mathf.Clamp(nearest - lookAhead, 0f, distance);
        return true;
    }

    // 쿠키와 같은 카메라 기준 수평 이동 방향(3인칭 궤도 카메라 전제, PlayerInput 공용).
    private Vector3 ReadCameraRelativeMoveInput()
    {
        Camera cam = Camera.main;
        return PlayerInput.CameraRelativeMove(cam != null ? cam.transform : null);
    }

    // 맵 밖으로 떨어졌을 때 VoidKillZone 또는 FallGuard가 호출한다(Bug-fix-plan.md §30.4) — 예전에는 괴물용 복귀
    // 경로가 없어 무한 낙하했다. 쿠키(HideOrSeekPlayer.RespawnToSpawnPoint)와 같은 순간이동 규칙을 따른다.
    public void HoldForFallBreak(Vector3 at) { } // §99.2 괴물은 떨어져도 부서지지 않는다

    public void RespawnToSpawnPoint()
    {
        if (rb == null) return;
        if (!SceneSpawnPoints.TryFindClearPosition(SceneSpawnPoints.Monster, GameSettings.Current.MonsterSpawnRange, out Vector3 respawnPos))
            return;

        tentacleDash.Cancel();
        if (passThrough != null) passThrough.RestoreAll();
        tentacleDashAnimRemaining = 0f;
        dashWindupRemaining = 0f;
        wasDashing = false;
        rb.linearVelocity = Vector3.zero;
        // 비키네마틱 Rigidbody는 transform만 바꾸면 다음 물리 스텝에 되돌아가므로 rb.position도 함께 바꾼다.
        rb.position = respawnPos;
        transform.position = respawnPos;
        Debug.Log($"[MonsterController] Respawned at {respawnPos} after falling out of the map.");
    }

    // 괴물 엘리베이터(Request1009Plan.md §58): 본인 화면에서 순간이동. 쿠키(HideOrSeekPlayer.TeleportTo)와 같은 규칙 — 물리 위치도 옮긴다.
    public void TeleportTo(Vector3 position)
    {
        if (rb == null || !IsLocallyControlled) return;
        if (passThrough != null) passThrough.RestoreAll();   // §106: 옮긴 자리에서는 돌진 통과가 남지 않는다
        rb.linearVelocity = Vector3.zero;
        rb.position = position;
        transform.position = position;
    }

    // 이미 맞은 잡기(돌진 접촉·AI 잡힘 따라가기): 선딜레이 없이 바로 전원에게 GrabKill 애니메이션 재생(클립 + 후딜레이).
    public void PlayGrabKill()
    {
        StopDashForGrab();
        grabAction.BeginAtStrike();
        ChangeState(MonsterMoveState.GrabKill);
    }

    // Request1202 P1 #8 좌클릭 잡기: 선딜레이(GrabTiming.WindupSeconds) 동안 제자리에서 준비하고, 끝나는 순간 GrabKill 클립을 틀며
    // MonsterGrabKillTrigger.Strike()가 시작한 순간의 위치·시각으로 잡기를 요청한다(Request1207 #1). 선딜레이 중 상태는 Idle(클립 진행도는 클립 구간 기준 그대로).
    public void BeginGrabWindup()
    {
        StopDashForGrab();
        grabAction.BeginWithWindup();
        ChangeState(MonsterMoveState.Idle);
    }

    // 돌진 중이거나 돌진 마무리 동작 중에 처형이 시작되면 돌진을 끊고 GrabKill을 우선한다(§34).
    private void StopDashForGrab()
    {
        tentacleDash.Cancel();
        tentacleDashAnimRemaining = 0f;
        dashWindupRemaining = 0f;
    }

    // 방장이 잡기를 거절했다(§46.2 GK3, 괴물 본인만): 잡는 동작을 끊고 쿨다운을 돌려준다.
    // reason: 방장이 보낸 거절 이유(§105.4 G4 — TooSoon·OutOfReach 등). 다른 경로(방장 교체로 사라짐)는 null.
    public void CancelGrabKill(string reason = null)
    {
        if (!pv.IsMine || !IsGrabKilling) return;
        grabAction.Stop();
        if (grabKillTrigger != null) grabKillTrigger.ResetTrigger();
        Actions.Leave(MonsterActionKind.Grab, Time.time); // §109 B 취소 — 0.3초 뒤에 다음 행동
        ChangeState(MonsterMoveState.Idle);
        Debug.Log($"[MonsterController] Grab kill rejected by the master ({reason ?? "no reason"}) — cancelled.");
    }

    // Request1207 #1: 거절은 늦게 올 수 있다 — 지금 잡는 대상의 거절일 때만 끊는다(앞 잡기의 늦은 거절이 다음 잡기를 끊지 않게).
    public void CancelGrabKillForCookie(int cookieViewId, string reason = null)
    {
        if (!pv.IsMine || !IsGrabKilling) return;
        if (grabKillTrigger == null || !grabKillTrigger.IsGrabbingCookie(cookieViewId))
        {
            Debug.Log($"[MonsterController] Ignored a late grab rejection for cookie view {cookieViewId} ({reason ?? "no reason"}) — grabbing another target.");
            return;
        }
        CancelGrabKill(reason);
    }

    public void CancelGrabKillForDecoy(int decoyId, string reason = null)
    {
        if (!pv.IsMine || !IsGrabKilling) return;
        if (grabKillTrigger == null || !grabKillTrigger.IsGrabbingDecoy(decoyId))
        {
            Debug.Log($"[MonsterController] Ignored a late grab rejection for AI {decoyId} ({reason ?? "no reason"}) — grabbing another target.");
            return;
        }
        CancelGrabKill(reason);
    }

    // 상태가 바뀔 때(이전, 새) — 괴물 소리(MonsterAudio). 본인·원격 모두 이 경로로 상태가 바뀐다.
    public event System.Action<MonsterMoveState, MonsterMoveState> StateChanged;
    public MonsterMoveState CurrentMoveState => currentState;
    public Animator Animator => animator; // 발소리(MonsterAudio → FootstepClock)

    private void ChangeState(MonsterMoveState newState)
    {
        if (animator == null || previousState == newState) return;

        animator.ResetTrigger(previousState.ToString());
        animator.SetTrigger(newState.ToString());
        MonsterMoveState old = previousState;
        previousState = newState;
        currentState = newState;
        StateChanged?.Invoke(old, newState);
    }

    // public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info) — §115 S4b: 아래 INetSyncTarget(NetSyncLoop)로 옮김

    // §115 S4b 위치·상태 동기화(주인만 쓰고, 주인이 보낸 것만 받는다)
    int INetSyncTarget.SyncId => pv != null ? pv.ViewID : 0;
    bool INetSyncTarget.SyncOwned => pv != null && pv.IsMine;
    int INetSyncTarget.SyncOwnerSlot => pv != null ? pv.OwnerActorNr : 0;

    void INetSyncTarget.WriteSync(NetWriter writer) => networkSync.Write(writer, transform, currentState);

    void INetSyncTarget.ReadSync(NetReader reader, double sentAt)
    {
        networkSync.Read(reader, transform);
        PositionHistory.RecordRemote(pv.ViewID, sentAt, networkSync.RemotePosition); // 방장: 패킷 기준 기록(§70.2.5 D4)
    }
}
