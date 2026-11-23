using System.Collections.Generic;
using UnityEngine;

// 손에 든 도구 쓰기(EscapePlan.md §1.8). 맞힌 대상은 쓰는 사람 화면에서 고르고, 방장이 횟수·쿨다운을 확인해
// 모두에게 명중(ToolHit)을 알린다 — 기절·떨어뜨리기·색칠은 맞은 사람 본인이 처리한다(ToolHitReceiver).
// - 뿅망치(§45.5, §75 A4): 어깨에서 내려찍는 동안 망치 머리가 지나간 길(직전 → 지금 위치 캡슐)에 처음 닿은 대상 한 명.
//   물리 트리거 대신 매 프레임 길을 훑어, 프레임이 낮아도 빠른 휘두름을 놓치지 않는다. 방장 검사(거리·회피 무적)는 그대로.
// - 쓰는 순간 몸이 카메라가 보는 쪽(수평)으로 돌아선다(§75 B1). 스턴건은 우클릭으로 조준하는 동안 계속(§75 B2).
// - 스턴건: 카메라가 보는 방향 사거리(20 m, §45.6) 안 첫 대상. 우클릭을 누르고 있는 동안만 조준(조준점 + 약간 확대 + 조준 자세)되고, 그때 좌클릭해야 쏜다.
// - 물풍선·섬광탄(§70.3): 화면 가운데가 보는 곳으로 던진다(자동 조준 없음). 손을 떠나면 실제로 날아가 물풍선은 사람 몸에 닿으면 가두고
//   벽·바닥에 먼저 닿으면 그냥 터지며, 섬광탄은 튕기고 구르다 첫 충돌 2초 뒤 터진다. 들고 있는 동안 조준점과 점선 궤적이 보인다.
// - 권투 글러브(§68 GP3, §75 C1): 양손에 끼고 오른손 → 왼손 번갈아 친다. 뻗는 주먹이 지나간 길에 처음 닿은 쿠키 한 명(술래 제외).
// 괴물은 충돌 캡슐(반지름 약 0.31 m)이 몸 겉모습보다 훨씬 작으므로, 몸 크기의 트리거(잡기 범위 구)도 맞힘 판정에 넣는다.
public class ToolUser : MonoBehaviour
{
    private PlayerInventory inventory;
    private EscapeManager manager;
    private float readyAt;

    // 방장이 던지기를 받지 않았다(§71 T1): 쿨타임을 돌려준다.
    public void RefundCooldown() => readyAt = 0f;
    private readonly Collider[] overlap = new Collider[16];
    public const float AimZoom = 0.85f;           // 조준 중 시야각 배율(약하게 확대, §76 Q4 — 예전 0.72)
    private const float AimZoomSpeed = 8f;
    private float baseFov = -1f;
    private float zoom = 1f;

    // 로컬 플레이어가 스턴건을 조준하는 중인지(조준 자세 동기화용).
    public static bool Aiming { get; private set; }
    // 1인칭 조준 중인지(스턴건·물풍선·섬광탄, §76 F4) — 우클릭으로 켜고 끈다(설정: 누르고 있는 동안만).
    public static bool AimView { get; private set; }
    private bool aimOn;
    private ItemSO aimItem;
    private StunReceiver selfStun;
    private CookieAimCamera aimCamera;

    // 우클릭 1인칭 조준을 쓰는 도구(§76 요청 2).
    // public static bool IsAimTool(ToolKind kind) => kind == ToolKind.StunGun || kind == ToolKind.WaterBalloon || kind == ToolKind.Flashbang;
    public static bool IsAimTool(ToolKind kind) => kind == ToolKind.StunGun || kind == ToolKind.WaterBalloon || kind == ToolKind.Flashbang || kind == ToolKind.GumTrap;

    private AudioHandle aimHum;
    private PlayerActionPose pose;
    private HideOrSeekPlayer cookie;
    private HeldItemPresenter held;
    private HideOrSeekPlayer Cookie => cookie != null ? cookie : cookie = GetComponent<HideOrSeekPlayer>();
    private HeldItemPresenter Held => held != null ? held : held = GetComponent<HeldItemPresenter>();
    private const float AimFaceRefresh = 0.2f;   // 스턴건 조준 중 몸을 돌려 두는 시간(매 프레임 다시 늘린다)
    // private bool lastPunchWasRight;   // §90 G6 권투 글러브 폐기
    // private float lastPunchAt = -10f;

    public void Init(PlayerInventory owner, EscapeManager escape)
    {
        inventory = owner;
        manager = escape;
        ProjectileSystem.ThrowRejected -= OnThrowRejected;
        ProjectileSystem.ThrowRejected += OnThrowRejected;
    }

    private void OnThrowRejected(ItemSO item, ThrowReject why)
    {
        if (inventory != null && PlayerInventory.Local == inventory && item != null && item.IsTool && item.Tool.Kind != ToolKind.SearchBomb) RefundCooldown();
    }

    private void Update()
    {
        if (inventory == null || PlayerInventory.Local != inventory) return;
        ItemSO held = inventory.HeldItem;
        if (selfStun == null) selfStun = GetComponent<StunReceiver>();
        bool locked = selfStun != null && (selfStun.IsStunned || selfStun.IsJailed);
        bool canAim = held != null && held.IsTool && IsAimTool(held.Tool.Kind)
                      && !PlayerInput.IsGameplaySuppressed && EscapeManager.ActionsAllowed && !locked;
        // 우클릭 한 번 = 켜기/끄기(기본), 설정에서 "누르고 있는 동안"(§76 Q1). 칸을 바꾸거나 쓸 수 없게 되면 끈다.
        if (!canAim || held != aimItem) aimOn = false;
        aimItem = held;
        if (canAim) aimOn = AimModeSetting.Next(aimOn, AimModeSetting.HoldToAim, PlayerInput.CameraRotateHeld, PlayerInput.CameraRotatePressed);
        AimView = aimOn;
        Aiming = aimOn && held.Tool.Kind == ToolKind.StunGun;
        if (pose == null) pose = GetComponent<PlayerActionPose>();
        if (pose != null) pose.SetAiming(aimOn); // 조준 자세(§45.4 AN0, §77 TP1): 스턴건 = 겨눔, 물풍선·섬광탄 = 던지기 준비
        Camera cam = Camera.main;
        if (cam != null)
        {
            if (baseFov < 0f) baseFov = cam.fieldOfView;
            zoom = Mathf.MoveTowards(zoom, aimOn ? AimZoom : 1f, AimZoomSpeed * Time.deltaTime);
            cam.fieldOfView = baseFov * zoom;
            if (aimCamera == null) aimCamera = CookieAimCamera.For(cam);
            aimCamera.Track(transform);
            aimCamera.Want = aimOn; // 0.5초에 걸쳐 1인칭으로(§76 F1)
        }
        if (aimOn && cam != null && Cookie != null) Cookie.FaceAim(cam.transform.forward, AimFaceRefresh); // 조준 쪽으로 몸을 돌린다(§75 B2)
        UpdateAimHum(Aiming);
        UpdateRecorderTarget(held, cam);
    }

    // 물풍선·섬광탄은 들고 있는 동안 점선·조준점을 그리지 않는다(§71 — §70.3.6의 미리보기는 시험용이었다). 수색 폭탄 궤적은 NoiseBombPresenter.

    // 손을 떠나는 순간(던지기 동작 0.35초) 그때 보는 곳으로 던진다. 그사이 다른 칸으로 바꿨으면 던지지 않는다.
    private System.Collections.IEnumerator ReleaseThrow(int slot, ItemSO item)
    {
        yield return new WaitForSeconds(PlayerActionPose.ThrowRelease);
        if (inventory == null || inventory.HeldItem != item || ProjectileSystem.Instance == null) yield break;
        ThrowAim aim = ThrowAim.FromCamera(Camera.main, ToolShotFx.HandPosition(transform), transform.forward, item.Tool.Projectile);
        ProjectileSystem.Instance.Throw(item, slot, Random.Range(0, 10), aim, transform);
    }

    // ---------------- 녹음기: 조준한 내 AI(§69 B3) ----------------
    public const float RecorderAimRange = 20f;
    private const float RecorderAimAngle = 12f;
    private BalloonAimPreview recorderMarker;
    private int recorderTarget = -1;
    private static readonly Color RecorderColor = new Color(0.45f, 1f, 0.55f, 0.9f);

    private void UpdateRecorderTarget(ItemSO held, Camera cam)
    {
        bool recorder = held != null && held.IsTool && held.Tool.Kind == ToolKind.Recorder && !PlayerInput.IsGameplaySuppressed && EscapeManager.ActionsAllowed;
        recorderTarget = -1;
        DecoyView picked = recorder ? PickOwnDecoy(cam) : null;
        if (picked == null) { if (recorderMarker != null) recorderMarker.Hide(); return; }
        recorderTarget = picked.Id;
        if (recorderMarker == null) recorderMarker = BalloonAimPreview.Create();
        recorderMarker.ShowRingOnly(picked.transform, RecorderColor);
    }

    // 화면 가운데에 가장 가까운(각도) 내 AI — RecorderAimRange 안, 녹음기가 아직 없고, 잡히지 않은 것.
    private DecoyPresenter decoyViews; // AI 화면 목록(V-14)

    private DecoyView PickOwnDecoy(Camera cam)
    {
        EscapeState s = manager != null ? manager.State : null;
        if (s == null || cam == null || Photon.Pun.PhotonNetwork.LocalPlayer == null) return null;
        int me = Photon.Pun.PhotonNetwork.LocalPlayer.ActorNumber;
        Vector3 eye = cam.transform.position, fwd = cam.transform.forward;
        if (decoyViews == null) decoyViews = manager.GetComponent<DecoyPresenter>();
        if (decoyViews == null) return null;
        DecoyView best = null;
        float bestAngle = RecorderAimAngle;
        foreach (DecoyView v in decoyViews.Views)
        {
            if (v == null) continue;
            int i = s.DecoyIndex(v.Id);
            if (i < 0 || s.Decoys[i].Owner != me || s.Decoys[i].Caught || s.Decoys[i].VoiceAt > 0) continue;
            Vector3 body = v.transform.position + Vector3.up * 1f;
            if (Flat(body - transform.position) > RecorderAimRange) continue;
            float angle = Vector3.Angle(fwd, body - eye);
            if (angle < bestAngle) { bestAngle = angle; best = v; }
        }
        return best;
    }

    // 스턴건을 조준하는 동안 윙 소리 반복(본인 2D, S5).
    private void UpdateAimHum(bool aiming)
    {
        if (aiming && !aimHum.IsPlaying) aimHum = GameAudio.StartLoop(SoundId.StunAimHum, null);
        else if (!aiming && aimHum.IsPlaying) { aimHum.Stop(); aimHum = default; }
    }

    // 도구를 쓰는 순간의 소리(던지기·발사·휘두르기). ToolHitReceiver도 다른 사람 화면에서 같은 소리를 쓴다.
    public static SoundId UseSound(ToolKind kind)
    {
        switch (kind)
        {
            case ToolKind.Hammer: return SoundId.HammerSwing;
            // case ToolKind.BoxingGlove: return SoundId.CookieDodge; // 주먹 휘두르는 소리(임시) — §90 G6 폐기
            case ToolKind.StunGun: return SoundId.StunFire;
            case ToolKind.Skates: return SoundId.CookieDodge;   // 임시음(Request1009Plan.md §25.6 소리)
            case ToolKind.Pumpkin: return SoundId.PortalOpen;
            case ToolKind.ColaCannon: return SoundId.PortalOpen;
            case ToolKind.Recorder: return SoundId.UiConfirm;
            case ToolKind.NoiseBomb: return SoundId.UiToastAlert;
            case ToolKind.Bazooka: return SoundId.BazookaFire;   // §90 B3
            default: return SoundId.BalloonThrow;
        }
    }

    private void OnDestroy()
    {
        ProjectileSystem.ThrowRejected -= OnThrowRejected;
        aimHum.Stop();
        Camera cam = Camera.main;
        if (cam != null && baseFov > 0f) cam.fieldOfView = baseFov;
        if (aimCamera != null) aimCamera.Want = false;
        Aiming = false;
        AimView = false;
    }

    // (3인칭 스턴건 십자선은 없앴다 — §76 F5. 1인칭 조준의 가운데 점은 CookieAimCamera가 그린다.)

    public void Use(int slot, ItemSO item)
    {
        if (Time.time < readyAt || item == null || !item.IsTool || !item.Tool.UsedByClick) return;
        ToolSO tool = item.Tool;
        if (tool.Kind == ToolKind.StunGun && !Aiming) return; // 스턴건은 우클릭으로 조준한 상태에서만 쏜다
        readyAt = Time.time + tool.CooldownSeconds;
        GameAudio.Play(UseSound(tool.Kind)); // 쓴 사람은 누르는 순간 바로(2D). 다른 사람은 승인된 ToolHit에서 3D로 듣는다(S5)

        Vector3 origin = transform.position + Vector3.up * 1.1f;
        Camera cam = Camera.main;
        Vector3 aim = cam != null ? cam.transform.forward : transform.forward;
        var targets = new List<int>();
        Vector3 point;

        switch (tool.Kind)
        {
            case ToolKind.Hammer:
                // 보는 쪽으로 돌아서며 내려찍고, 망치 머리가 지나간 길을 훑어 대상을 고른다(§75 A3·A4)
                if (Cookie != null) Cookie.FaceAim(aim, PlayerActionPose.SwingSeconds);
                if (pose == null) pose = GetComponent<PlayerActionPose>();
                if (pose != null) pose.Play(PlayerActionPose.OneShot.Swing);
                StartCoroutine(Sweep(slot, tool, false, false));
                return;
            // §90 G6 권투 글러브 폐기(상자에서 빠짐) — 주먹 원투는 주석으로 남긴다
            // case ToolKind.BoxingGlove:
            // {
            //     // 오른손부터, 이어 치면 왼손·오른손 번갈아(§75 C1). 어느 손인지는 요청 B 칸으로 다른 화면에 간다.
            //     bool left = AimMotion.NextPunchIsLeft(lastPunchWasRight, Time.time - lastPunchAt);
            //     lastPunchWasRight = !left;
            //     lastPunchAt = Time.time;
            //     if (Cookie != null) Cookie.FaceAim(aim, PlayerActionPose.PunchSeconds + 0.1f);
            //     if (pose == null) pose = GetComponent<PlayerActionPose>();
            //     if (pose != null) pose.Play(left ? PlayerActionPose.OneShot.PunchL : PlayerActionPose.OneShot.PunchR);
            //     StartCoroutine(Sweep(slot, tool, true, left));
            //     return;
            // }
            case ToolKind.Flashbang:
            case ToolKind.WaterBalloon:
            case ToolKind.GumTrap:   // §90 G6 껌 수류탄: 물풍선과 같은 손 동작·조준
                if (tool.Projectile == null) { readyAt = 0f; return; }
                if (Cookie != null) Cookie.FaceAim(aim, PlayerActionPose.ThrowSeconds); // 던지는 쪽으로 돌아선다(§75 B1)
                if (pose == null) pose = GetComponent<PlayerActionPose>();
                if (pose != null) pose.Play(PlayerActionPose.OneShot.Throw);
                StartCoroutine(ReleaseThrow(slot, item)); // 대상은 날아가 닿을 때 방장이 정한다(§70.3)
                return;
            case ToolKind.StunGun:
            {
                if (pose == null) pose = GetComponent<PlayerActionPose>();
                if (pose != null) pose.Kick(); // 반동(§77 TP2) — 다른 화면은 ToolHit에서
                Ray ray = cam != null ? cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f)) : new Ray(origin, aim);
                float camOffset = cam != null ? Vector3.Distance(cam.transform.position, origin) : 0f;
                point = ray.origin + ray.direction * (tool.Range + camOffset);
                foreach (RaycastHit hit in SortedHits(ray, tool.HitRadius, tool.Range + camOffset))
                {
                    IGameCharacter c = hit.collider.GetComponentInParent<IGameCharacter>();
                    if (c != null && c.gameObject == gameObject) continue; // 자기 몸은 지나친다
                    if (c == null && hit.collider.isTrigger) continue;      // 캐릭터가 아닌 트리거는 무시
                    point = hit.point;
                    DecoyView decoy = c == null ? hit.collider.GetComponentInParent<DecoyView>() : null;
                    if (decoy != null)
                    {
                        // AI도 맞는다(§76 A2) — 진짜 쿠키와 같은 사거리(몸 중심까지 수평 20 m)
                        if (decoy.IsHittable && Flat(decoy.transform.position - transform.position) <= tool.Range) targets.Add(DecoyHit.ToTarget(decoy.Id));
                        break;
                    }
                    // 전방 20 m 안에 있는 대상만(몸 겉면이 아니라 몸 중심까지의 수평 거리, §45.6) — 큰 괴물 몸 겉면이 먼저 닿아도 멀면 빗나간다
                    if (c != null && c.View != null && Flat(c.gameObject.transform.position - transform.position) <= tool.Range) targets.Add(c.View.ViewID);
                    break;                                                  // 처음 맞은 것(벽 포함)에서 멈춘다
                }
                break;
            }
            case ToolKind.Recorder:
                // 녹음한 목소리가 없으면 쓸 수 없다(§26 H7 — 방장도 HasVoice로 다시 확인한다)
                if (!VoiceStore.HasLocal) { EscapeHud.Toast(EscapeTextsSO.Current.noRecording); UiSoundCues.Error(); readyAt = 0f; return; }
                // 조준한 내 AI에 붙인다(§69 B3). 조준한 AI가 없으면 안내만.
                if (recorderTarget < 0) { EscapeHud.Toast(EscapeTextsSO.Current.recorderAim); UiSoundCues.Error(); readyAt = 0f; return; }
                point = transform.position;
                targets.Add(recorderTarget);
                break;
            case ToolKind.Skates:
                point = transform.position; // 나에게 쓰는 아이템 — 대상은 방장이 정한다(§25.5 I)
                break;
            case ToolKind.Pumpkin:
            {
                // 호박 마차 소환(§68.7): 보는 쪽 앞 빈 바닥(막히면 옆·뒤)에 문이 나를 보게 — 방장은 자리만 다시 확인한다.
                // 순간이동할 곳은 탄 뒤 방장이 정한다(맵 안 무작위, §25.3 Q7 그대로).
                if (!PumpkinCarriagePresenter.TryFindSummonSpot(manager, transform.position, aim, out point, out float yaw))
                {
                    EscapeHud.Toast(EscapeTextsSO.Current.carriageNoRoom);
                    UiSoundCues.Error();
                    readyAt = 0f;
                    return;
                }
                manager.Request(EscapeOp.ToolUse, slot, Mathf.RoundToInt(yaw), point, new int[0]);
                return;
            }
            case ToolKind.ColaCannon:
            {
                // 콜라 대포 설치(§68.9): 보는 쪽 앞 빈 바닥에 뒤 계단이 나를 보게. 날아갈 곳은 E로 탈 때 그 방향으로 방장이 정한다.
                if (!ColaCannonPresenter.TryFindSummonSpot(manager, transform.position, aim, out point, out float yaw))
                {
                    EscapeHud.Toast(EscapeTextsSO.Current.cannonNoRoom);
                    UiSoundCues.Error();
                    readyAt = 0f;
                    return;
                }
                manager.Request(EscapeOp.ToolUse, slot, Mathf.RoundToInt(yaw), point, new int[0]);
                return;
            }
            default:
            {
                Ray ray = cam != null ? cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f)) : new Ray(origin, aim);
                float camOffset = cam != null ? Vector3.Distance(cam.transform.position, origin) : 0f;
                point = Physics.Raycast(ray, out RaycastHit hit, tool.Range + camOffset, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    ? hit.point : ray.origin + ray.direction * (tool.Range + camOffset);
                // 앞쪽 사거리(10 m) 안에서 땅에 떨어진다: 너무 멀면 당기고, 허공이면 그 아래 땅으로
                Vector3 flat = point - origin;
                flat.y = 0f;
                if (flat.magnitude > tool.Range) point = new Vector3(origin.x, point.y, origin.z) + flat.normalized * tool.Range;
                if (Physics.Raycast(point + Vector3.up * 2f, Vector3.down, out RaycastHit ground, 30f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    && ground.point.y < point.y + 0.1f)
                    point = ground.point;
                CollectInSphere(point, tool.HitRadius, targets, 8, tool.CanHitMonster);
                break;
            }
        }

        int color = Random.Range(0, 10); // 물풍선 색(팔레트 번호, 받는 쪽에서 범위를 확인)
        manager.Request(EscapeOp.ToolUse, slot, color, point, targets.ToArray());
    }

    // 훑는 구간(동작 시작부터 초): 뿅망치는 머리 위에서 내려오기 시작해 땅에 닿을 때까지, 주먹은 뻗는 동안.
    public const float HammerSweepFrom = 0.18f, HammerSweepTo = 0.48f;
    // public const float GloveSweepFrom = 0.03f, GloveSweepTo = 0.26f;
    public const float FistRadius = 0.32f;

    // 뿅망치 머리·주먹이 지나간 길을 매 프레임 캡슐로 훑어 처음 닿은 한 명을 방장에게 보낸다(§75 A4). 못 맞히면 빈 대상으로(쿨타임·소리는 같다).
    private System.Collections.IEnumerator Sweep(int slot, ToolSO tool, bool glove, bool left)
    {
        // float from = glove ? GloveSweepFrom : HammerSweepFrom, to = glove ? GloveSweepTo : HammerSweepTo;
        float from = HammerSweepFrom, to = HammerSweepTo; // §91 권투 글러브 완전 삭제
        bool have = TryTip(glove, left, out Vector3 last, out float radius);
        float t = 0f;
        IGameCharacter hit = null;
        while (t < to && hit == null)
        {
            yield return null;
            t += Time.deltaTime;
            if (!TryTip(glove, left, out Vector3 now, out radius)) { have = false; break; } // 그사이 다른 칸으로 바꿨다
            if (have && t >= from) hit = FirstInPath(last, now, radius, tool.CanHitMonster);
            last = now;
            have = true;
        }
        Vector3 point = hit != null ? hit.gameObject.transform.position + Vector3.up : have ? last : transform.position + transform.forward;
        manager.Request(EscapeOp.ToolUse, slot, left ? 1 : 0, point, hit != null ? new[] { hit.View.ViewID } : new int[0]);
    }

    private bool TryTip(bool glove, bool left, out Vector3 tip, out float radius)
    {
        radius = FistRadius;
        tip = default;
        if (Held == null) return false;
        // if (glove) return Held.TryGetFist(left, out tip);
        return Held.TryGetHammerHead(out tip, out radius);
    }

    // a → b 캡슐(반지름 r)에 닿은 캐릭터 중 b에 가장 가까운 것(나·부서진·나간 사람 제외, includeMonsters=false면 괴물 제외).
    private IGameCharacter FirstInPath(Vector3 a, Vector3 b, float r, bool includeMonsters)
    {
        int n = Physics.OverlapCapsuleNonAlloc(a, b, r, overlap, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
        IGameCharacter best = null;
        float bestDistance = float.MaxValue;
        for (int i = 0; i < n; i++)
        {
            IGameCharacter c = overlap[i].GetComponentInParent<IGameCharacter>();
            if (!IsHittable(c, includeMonsters)) continue;
            float d = (overlap[i].ClosestPoint(b) - b).sqrMagnitude;
            if (d < bestDistance) { bestDistance = d; best = c; }
        }
        return best;
    }

    private bool IsHittable(IGameCharacter c, bool includeMonsters)
    {
        if (c == null || !CharacterRegistry.IsAlive(c) || c.gameObject == gameObject || c.View == null || c.View.Owner == null) return false;
        if (c is HideOrSeekPlayer other && other.IsBroken) return false;
        if (!includeMonsters && c.Role == CharacterRole.Monster) return false;
        return !EscapeManager.HasLeftMap(c.View.Owner.ActorNumber);
    }

    // 앞 부채꼴 안의 가장 가까운 캐릭터(나·부서진·나간 사람 제외). 몸 방향이 아니라 카메라가 보는 수평 방향 기준.
    // includeMonsters=false(스턴건이 아닌 도구, §59 AT2)면 괴물을 건너뛰어 그 뒤의 쿠키를 고른다.
    public IGameCharacter PickTarget(Vector3 aim, float range, float halfAngle, bool includeMonsters = true)
    {
        candidates.Clear();
        candidatePoints.Clear();
        foreach (IGameCharacter c in CharacterRegistry.All)
        {
            if (!CharacterRegistry.IsAlive(c) || c.gameObject == gameObject || c.View == null || c.View.Owner == null) continue;
            if (c is HideOrSeekPlayer cookie && cookie.IsBroken) continue;
            if (!includeMonsters && c.Role == CharacterRole.Monster) continue;
            if (EscapeManager.HasLeftMap(c.View.Owner.ActorNumber)) continue;
            candidates.Add(c);
            candidatePoints.Add(c.gameObject.transform.position);
        }
        int i = ToolAim.PickInCone(transform.position, aim, candidatePoints.ToArray(), range, halfAngle);
        return i >= 0 ? candidates[i] : null;
    }

    private readonly List<IGameCharacter> candidates = new List<IGameCharacter>();
    private readonly List<Vector3> candidatePoints = new List<Vector3>();

    private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

    private static RaycastHit[] SortedHits(Ray ray, float radius, float distance)
    {
        RaycastHit[] hits = Physics.SphereCastAll(ray, radius, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        return hits;
    }

    private void CollectInSphere(Vector3 center, float radius, List<int> targets, int max, bool includeMonsters)
    {
        int n = Physics.OverlapSphereNonAlloc(center, radius, overlap, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
        for (int i = 0; i < n && targets.Count < max; i++)
        {
            IGameCharacter c = overlap[i].GetComponentInParent<IGameCharacter>();
            if (c == null || c.gameObject == gameObject || c.View == null || targets.Contains(c.View.ViewID)) continue;
            if (!includeMonsters && c.Role == CharacterRole.Monster) continue;
            targets.Add(c.View.ViewID);
        }
    }
}
