// using Photon.Pun; // §115 S7
using UnityEngine;
using TagOfChaos.Networking;

// Monster 프리팹에 부착. 괴물이 조준한 쿠키(스파이 포함)를 상호작용 키(E)로 잡는다(GameFixPlan.md F1).
// 예전에는 몸 주변 구 트리거에 쿠키가 닿으면 자동으로 처형했지만, 두 쿠키가 겹쳐 있을 때 누구를 잡을지 괴물이
// 고를 수 있도록 "화면 가운데 조준 + E"로 바꿨다. 촉수 돌진도 더 이상 처형하지 않고 쿠키 앞에서 멈추기만 한다.
// E키 입력은 CharacterInteractor가 받아 문 등 다른 상호작용보다 먼저 여기로 넘긴다(F1-1).
// 맵의 AI(DecoyView)도 진짜 쿠키와 똑같이 조준(빨간 표시) + E로 잡는다 — 잡는 동작·눌림·가루도 같다(§26 H6 후속).
[RequireComponent(typeof(Collider))]
public class MonsterGrabKillTrigger : MonoBehaviour
{
    [SerializeField] private NetEntity monsterPv;
    [SerializeField] private MonsterController monsterController; // GrabKill 애니메이션 트리거용
    [Tooltip("괴물 중심에서 몸 앞면까지의 거리(m). MonsterPlayer 프리팹 측정값 약 1.87m. 잡기 거리는 몸 앞면부터 잰다.")]
    [SerializeField, Min(0f)] private float bodyFrontOffset = 1.87f;

    // 쿨다운은 처형 즉시 시작해 GrabKill 애니메이션 재생이 끝나는 시점까지 지속된다(사용자 확인,
    // GameRule.md v3.5) — ResetTrigger()는 MonsterController가 재생 시간 경과 후 호출한다.
    private bool onCooldown;
    private readonly RaycastHit[] aimHits = new RaycastHit[16];
    private readonly RaycastHit[] sightHits = new RaycastHit[16];
    private Transform eye;

    private const float CookieChestHeight = 1f;
    private const float FallbackEyeHeight = 3.27f; // MonsterPlayer 프리팹 EyeSocket 높이
    private const float HandHeight = 1.6f;          // 잡는 손이 나가는 몸통 높이 — 차양 아래 카운터 위 쿠키는 눈에서는 간판에 가려도 손은 닿는다

    private void Awake()
    {
        eye = monsterPv != null ? monsterPv.transform.Find("EyeSocket") : null;
    }

    public float BodyFrontOffset => bodyFrontOffset;

    // 지금 조준 중인 잡을 수 있는 쿠키 또는 AI(괴물 소유 클라이언트에서만 계산, 없으면 null). 조준 표시 UI가 읽는다.
    public HideOrSeekPlayer AimTarget { get; private set; }
    public DecoyView AimDecoy { get; private set; }
    public Transform AimTransform => AimTarget != null ? AimTarget.transform : AimDecoy != null ? AimDecoy.transform : null;

    private void Update()
    {
        if (monsterPv == null || !monsterPv.IsMine) return;
        AimTarget = null;
        AimDecoy = null;
        if (!onCooldown && monsterController.CanInteract) FindAimTarget();
        if (PlayerInput.MonsterGrabPressed)
        {
            // MonsterViewSwitcher.ShowActionLocal(); // §99.10 빈 클릭에도 1인칭 촉수가 깜빡였다 — 실제 잡기·돌진(IsGrabKilling·돌진)일 때만 MonsterViewSwitcher가 켠다
            // §110 W 잡을 사람·AI를 조준하지 않았고 무지개 상자를 보고 있으면 내려찍기(잡기가 먼저)
            if (AimTransform == null && !onCooldown && monsterController.CanInteract && !monsterController.IsSkillSealed && monsterController.Slam.TryBegin(Time.time)) return; // Request1202 P1 #9 봉인 중에는 내려찍지 않는다
            TryGrabAimTarget(); // 잡기 키(기본 마우스 왼쪽, §69 F3)
        }
    }

    // 돌진하다 몸이 닿았다(§69 F2 — 25번): 조준과 상관없이 그 쿠키(스파이 포함)나 AI를 같은 잡기 동작으로 잡는다. 방장은 보통 잡기와 같이 판정한다.
    // stopAt: 이번 물리 스텝에 실제로 멈출 자리(§70.2.5 D3) — 화면에 그려진 위치는 보간 때문에 그보다 한두 스텝 뒤다.
    public bool TryCatchOnContact(HideOrSeekPlayer cookie, DecoyView decoy, Vector3 stopAt)
    {
        if (onCooldown || monsterPv == null || !monsterPv.IsMine) return false;
        if (monsterController.IsSkillSealed || monsterController.IsWarpLocked) return false; // Request1202 P1 #9 · Request1206 Q8 순간이동 연출 중
        if (cookie != null) return IsCatchable(cookie) && TryGrabKill(cookie, stopAt);
        return decoy != null && TryGrabDecoy(decoy);
    }

    // 화면 가운데에서 앞으로 구를 쏘아, 벽보다 가깝고 몸 앞면에서 잡기 거리 안에 있는 가장 가까운 쿠키를 고른다.
    // 3인칭이면 카메라가 괴물 뒤에 있으므로 최대 거리에 카메라~괴물 거리를 더한다.
    // 구조물 위의 쿠키(Request1009Plan.md §11): 올려다보는 조준선은 쿠키보다 구조물 모서리·윗면에 먼저 맞는다. 그래서 막힌 것으로
    // 보이는 쿠키도 괴물 눈 또는 손 높이에서 쿠키 가슴까지 직선이 비어 있으면 잡을 수 있다. 높이는 MaxGrabHeight까지.
    private void FindAimTarget()
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        GameSettingsSO settings = GameSettings.Current;
        Transform self = monsterPv.transform;
        float reachFromCenter = bodyFrontOffset + settings.GrabReachFromFront;
        float cameraToMonster = Vector3.Distance(cam.transform.position, self.position);
        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        int count = Physics.SphereCastNonAlloc(ray, settings.GrabAimRadius, aimHits, cameraToMonster + reachFromCenter,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        // 벽 등 막는 물체가 있으면 그 뒤의 쿠키는 잡을 수 없다.
        float blockDistance = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            Collider c = aimHits[i].collider;
            if (c.transform.IsChildOf(self) || c.GetComponentInParent<HideOrSeekPlayer>() != null || c.GetComponentInParent<DecoyView>() != null) continue;
            if (aimHits[i].distance > 0f) blockDistance = Mathf.Min(blockDistance, aimHits[i].distance);
        }

        float bestDistance = float.MaxValue;
        Vector3 center = self.position;
        for (int i = 0; i < count; i++)
        {
            if (aimHits[i].distance >= bestDistance) continue;
            Collider hit = aimHits[i].collider;
            var cookie = hit.GetComponentInParent<HideOrSeekPlayer>();
            DecoyView decoy = cookie == null ? hit.GetComponentInParent<DecoyView>() : null;
            Transform body = cookie != null ? cookie.transform : decoy != null ? decoy.transform : null;
            if (body == null) continue;
            if (cookie != null ? !IsCatchable(cookie) : !decoy.IsCatchable) continue;
            if (!InReach(center, body.position, reachFromCenter, settings.MaxGrabHeight)) continue; // 몸 앞면에서 잡기 거리 밖·너무 높음
            if (aimHits[i].distance > blockDistance && !HasLineOfSight(self, body)) continue;

            AimTarget = cookie;
            AimDecoy = decoy;
            bestDistance = aimHits[i].distance;
        }
    }

    // 수평 거리는 몸 중심에서 reach 안, 높이는 쿠키 발이 괴물 발보다 maxHeight 이하(아래쪽은 제한 없음 — 경사·계단 아래).
    public static bool InReach(Vector3 monsterFeet, Vector3 cookieFeet, float reachFromCenter, float maxHeight)
    {
        Vector3 flat = cookieFeet - monsterFeet;
        float rise = flat.y;
        flat.y = 0f;
        return flat.sqrMagnitude <= reachFromCenter * reachFromCenter && rise <= maxHeight;
    }

    private bool HasLineOfSight(Transform self, Transform body)
    {
        Vector3 to = body.position + Vector3.up * CookieChestHeight;
        Vector3 eyePoint = eye != null ? eye.position : self.position + Vector3.up * FallbackEyeHeight;
        return LineClear(eyePoint, to, self, body) || LineClear(self.position + Vector3.up * HandHeight, to, self, body);
    }

    private bool LineClear(Vector3 from, Vector3 to, Transform self, Transform cookie)
    {
        Vector3 delta = to - from;
        float length = delta.magnitude;
        if (length < 0.01f) return true;
        int count = Physics.RaycastNonAlloc(from, delta / length, sightHits, length, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Transform t = sightHits[i].collider.transform;
            if (t.IsChildOf(self) || t.IsChildOf(cookie)) continue;
            return false;
        }
        return true;
    }

    private static bool IsCatchable(HideOrSeekPlayer cookie)
    {
        NetEntity view = cookie.View;
        if (view == null || view.Owner == null || RoomState.IsBroken(view.Owner) || cookie.IsBroken) return false;
        if (cookie.IsDodgeInvulnerable) return false; // 구르는 중(§69 C3)
        if (EscapeSessions.Current.IsVehicleProtected(view.Owner.ActorNumber)) return false; // 호박 마차·콜라/하늘 대포 탑승 보호(Request1202Plan #5, 판정은 GrabKillAuthority)
        // 감옥 풍선 안의 쿠키는 잡지 못한다(Request1009Plan.md §25.5 J). 헬리콥터 모자로 높이 오른 쿠키는 잡기 높이 검사가 막는다.
        return !cookie.TryGetComponent(out StunReceiver stun) || !stun.IsJailed;
    }

    // 상호작용 키로 조준 대상을 잡는다. 잡기를 시작했으면 true(CharacterInteractor가 문 등보다 먼저 호출, F1-1).
    // Request1202 P1 #8: 바로 요청하지 않고 선딜레이(GrabTiming.WindupSeconds)를 시작한다 — 끝나는 순간 Strike()가 요청한다.
    // Request1207 #1: 잡기 동작이 시작됐으면 잡힌 것이다 — 시작한 순간의 술래·대상 위치와 시각을 저장해 두고 그 값으로 요청한다.
    public bool TryGrabAimTarget()
    {
        if (!monsterController.CanInteract || onCooldown || monsterPv == null || !monsterPv.IsMine) return false;
        if (monsterController.IsSkillSealed) return false; // Request1202 P1 #9 봉인 중에는 잡기를 시작하지 않는다
        DecoyView decoy = AimDecoy;
        HideOrSeekPlayer cookie = decoy == null ? AimTarget : null;
        if (decoy != null ? !decoy.IsCatchable : cookie == null || !IsCatchable(cookie)) return false;
        if (!monsterController.Actions.TryEnter(MonsterActionKind.Grab, Time.time, GrabGateSeconds)) return false; // §109 B 로켓 비행 중·직후에는 잡지 않는다

        onCooldown = true;
        pendingCookie = cookie;
        pendingDecoy = decoy;
        pendingMonsterAt = monsterPv.transform.position;
        pendingTargetAt = cookie != null ? cookie.transform.position : decoy.RoutePosition; // AI는 요청에 싣는 경로 위치(DecoyView.RoutePosition)
        pendingStamp = decoy != null ? decoy.RouteStamp : Net.Clock.Stamp; // Request1207 #1: the decoy route position and its stamp come from the same moment
        MarkTarget(cookie, decoy);
        monsterController.BeginGrabWindup();
        return true;
    }

    // 선딜레이 중인 좌클릭 잡기의 대상과 시작한 순간(본인 화면).
    private HideOrSeekPlayer pendingCookie;
    private DecoyView pendingDecoy;
    private Vector3 pendingMonsterAt;
    private Vector3 pendingTargetAt;
    private int pendingStamp;

    // 지금 잡는 동작의 대상(본인 화면) — 늦게 온 다른 대상의 거절이 이 잡기를 끊지 않게 한다(Request1207 #1).
    private int targetCookieViewId;
    private int targetDecoyId = NoDecoy;
    private const int NoDecoy = int.MinValue;

    public bool IsGrabbingCookie(int cookieViewId) => cookieViewId != 0 && targetCookieViewId == cookieViewId;
    public bool IsGrabbingDecoy(int decoyId) => targetDecoyId != NoDecoy && targetDecoyId == decoyId;

    private void MarkTarget(HideOrSeekPlayer cookie, DecoyView decoy)
    {
        targetCookieViewId = cookie != null && cookie.View != null ? cookie.View.ViewID : 0;
        targetDecoyId = decoy != null ? decoy.Id : NoDecoy;
    }

    // 선딜레이가 끝난 순간(MonsterController가 부른다): 시작한 순간의 위치·시각으로 요청한다(Request1207 #1 — 그 사이 달아나거나 굴러도 범위를 다시 재지 않는다).
    // 대상 자체가 없어졌거나(사라짐·이미 부서짐) 술래가 기절·순간이동 연출·봉인에 걸렸으면 요청하지 않는다(동작·쿨다운은 그대로).
    public void Strike()
    {
        HideOrSeekPlayer cookie = pendingCookie;
        DecoyView decoy = pendingDecoy;
        pendingCookie = null;
        pendingDecoy = null;
        if (monsterPv == null || !monsterPv.IsMine || (cookie == null && decoy == null)) return;

        bool monsterReady = !monsterController.IsStunned && !monsterController.IsWarpLocked && !monsterController.IsSkillSealed; // 선딜레이 중 기절·순간이동 연출·봉인(Request1206 Q8, Request1202 P1 #9)
        if (!monsterReady)
        {
            Debug.Log("[MonsterGrabKill] Strike skipped: the monster was stunned, warp-locked or sealed during the windup.");
            return;
        }
        if (cookie != null && cookie.IsBroken) // 사라진 대상(파괴된 개체)은 위 null 검사가 걸러 낸다
        {
            Debug.Log("[MonsterGrabKill] Strike skipped: the target is gone (destroyed or already broken).");
            return;
        }
        if (cookie != null) SendGrabKill(cookie, pendingMonsterAt, pendingTargetAt, pendingStamp);
        else decoy.RequestCatch(pendingTargetAt, pendingStamp);
    }

    // AI 잡기: 진짜 쿠키와 같은 잡는 동작을 시작하고 방장에게 알린다. 방장이 잡힘(CaughtBy)을 쓰면 모든 화면의 DecoyView가
    // 이 괴물의 손을 따라가 눌리고 가루가 되어 사라진다.
    private bool TryGrabDecoy(DecoyView decoy)
    {
        if (onCooldown || decoy == null || !decoy.IsCatchable || !monsterPv.IsMine) return false;
        if (!monsterController.Actions.TryEnter(MonsterActionKind.Grab, Time.time, GrabGateSeconds)) return false; // §109 B 로켓 비행 중·직후에는 잡지 않는다
        onCooldown = true;
        MarkTarget(null, decoy);
        monsterController.PlayGrabKill();
        decoy.RequestCatch();
        return true;
    }

    // 처형 시작의 단일 진입점. 처형을 시작했으면 true.
    private float GrabGateSeconds => monsterController.GrabKillDuration + 1f; // 처형 동작 끝(또는 취소)을 못 받아도 이 뒤에는 풀린다

    public bool TryGrabKill(HideOrSeekPlayer cookie) => TryGrabKill(cookie, monsterPv != null ? monsterPv.transform.position : Vector3.zero);

    // monsterAt: 방장에게 알릴 술래 위치(보통은 지금 위치, 돌진 접촉이면 멈출 자리).
    public bool TryGrabKill(HideOrSeekPlayer cookie, Vector3 monsterAt)
    {
        if (onCooldown || cookie == null) return false;
        if (!monsterPv.IsMine) return false; // 판정 시도는 괴물 소유 클라이언트만

        var cookiePv = cookie.GetComponent<NetEntity>();
        if (cookiePv == null || cookiePv.Owner == null) return false;

        // 이미 파괴된 쿠키(렌더러만 꺼진 시체)가 쿨다운을 소모하지 않도록 제외한다(research.md §8.11).
        if (RoomState.IsBroken(cookiePv.Owner)) return false;
        if (!monsterController.Actions.TryEnter(MonsterActionKind.Grab, Time.time, GrabGateSeconds)) return false; // §109 B 로켓 비행 중·직후에는 잡지 않는다

        onCooldown = true;
        MarkTarget(cookie, null);
        monsterController.PlayGrabKill(); // 상태 동기화로 전원에게 GrabKill 애니메이션 전파(진행 중인 돌진은 여기서 끊긴다)
        SendGrabKill(cookie, monsterAt, cookie.transform.position, Net.Clock.Stamp);
        return true;
    }

    // 방장(과 모든 화면)에게 잡기를 알린다 — 돌진 접촉은 닿은 즉시, 좌클릭은 선딜레이가 끝난 순간(Strike).
    // monsterAt·cookieAt·seenStamp: 잡기를 시작한 순간의 두 위치와 시각(돌진 접촉은 닿은 순간, 좌클릭은 선딜레이를 시작한 순간 — Request1207 #1).
    private void SendGrabKill(HideOrSeekPlayer cookie, Vector3 monsterAt, Vector3 cookieAt, int seenStamp)
    {
        var cookiePv = cookie.GetComponent<NetEntity>();
        if (cookiePv == null || cookiePv.Owner == null || RoomState.IsBroken(cookiePv.Owner)) return;

        // 전원에게 보낸다: 모든 클라이언트가 쿠키를 이 괴물의 Grab_Socket에 붙여 처형 연출을 보여야 하므로 괴물 ViewID를 함께 넘긴다.
        // 파괴 확정(HitCount)은 여전히 피해자 본인 클라이언트만 한다(소유권 원칙, Bug-fix-plan.md §36).
        // 이 화면이 잡기를 시작한 순간의 두 위치와 시각을 함께 보낸다 — 방장이 그 순간으로 되돌려 잰다(§46.2 GK1, 칸은 그대로).
        NetRpc.ToAll(cookiePv.ViewID, HideOrSeekPlayer.OpRequestGrabKill, monsterPv.ViewID,
            monsterAt, cookieAt, seenStamp); // §115 S4a
        // 파괴·잡은 횟수는 방장이 거리·단계를 검증한 뒤 쓴다(GrabKillAuthority, AuditFixPlan.md §8.1).
    }

    // GrabKill 애니메이션 재생이 끝나는 시점에 MonsterController가 호출한다(확정, GameRule.md v3.5).
    public void ResetTrigger()
    {
        onCooldown = false;
        pendingCookie = null;
        pendingDecoy = null;
        targetCookieViewId = 0;
        targetDecoyId = NoDecoy;
    }
}
