// using Photon.Pun; // §115 S7
using UnityEngine;
using TagOfChaos.Networking;

// AI 하나의 모습: 방장이 정한 경로(DecoyRoute, Room Prop "DR_<id>")를 모든 화면이 같은 시각으로 따라간다(Request1009Plan.md §44.5).
// 걷기·달리기·서기·춤을 진짜 쿠키와 같은 Animator 상태로 틀고, 달릴 때 진짜 쿠키와 같은 발소리를 낸다(괴물이 소리로 구별하지 못하게).
// 높이는 경로 점 높이 + 0.2초마다 한 번 아래로 쏜 바닥 높이 차이(부드럽게). 녹음기가 붙으면 주인의 녹음 목소리를 5~20초 간격으로 3D로 낸다(DecoyVoice).
// 괴물은 진짜 쿠키와 똑같이 조준(빨간 표시) + E로 잡는다(MonsterGrabKillTrigger) — 흰 E 안내는 뜨지 않는다(진짜와 구별되지 않게).
// 잡히면 그 괴물의 GrabKill 동작(2.63초)에 맞춰 진짜 쿠키와 같은 순서로 Grab_Socket에 붙어 눌리고(소리) → 가루가 터지고(쿠키 가루 VFX·소리)
// → 사라진다(CookieLifeStatePresenter와 같은 진행도·같은 VFX 프리팹). 방장이 잡는 시간 뒤 상태에서 지운다(§26 H6).
public class DecoyView : MonoBehaviour
{
    private const float VoiceCheckSeconds = 0.25f;
    private const float BodyCenterHeight = 0.95f;
    private const float RequestRetrySeconds = 1f;
    private const float GroundCheckSeconds = 0.2f;
    private const float GroundProbeUp = 1f, GroundProbeDown = 2.5f, MaxGroundOffset = 0.6f;
    private const float TurnSpeed = 540f;
    private const float StepAudibleDistance = 25f;

    private static CookieLifeStatePresenter cookieLook; // 진짜 쿠키 프리팹의 가루 설정(VFX·개수·색)

    private EscapeManager manager;
    private int id;
    private AudioSource voice;
    private double playingStart = -1;
    private float nextVoiceCheck;
    private bool caught;
    private bool crushed;
    private bool squashPlayed;
    private bool crumbsSpawned;
    private bool grabStarted;
    private float requestedAt = -10f;
    private Vector3 originalScale;
    private Color crumbColor = new Color(0.55f, 0.30f, 0.12f);
    private Color[] crumbColors; // 캐릭터 가루 색(§45.10) — 있으면 이것만 쓴다
    private PlayerAnimationDriver driver;
    private float groundOffset;
    private float targetGroundOffset;
    private float nextGroundCheck;
    private readonly FootstepClock runSteps = new FootstepClock(FootGaits.CookieRun); // 쿠키와 같은 달리기 박자
    private bool footDown; // 이번 프레임에 발이 닿음
    private float yaw;
    private bool yawSet;

    // 경로가 늦게 도착해 위치가 튀면 그 차이를 짧게 줄여 가며 보탠다(§71 A2). 잡기 판정에는 경로 위치(보정 전)를 보낸다.
    private Vector3 correction;
    private int seenRouteRevision = -1;
    private const float BlendSeconds = 0.25f, BlendMin = 0.3f, BlendMax = 6f;
    public Vector3 RoutePosition => transform.position - correction;
    // RoutePosition을 계산한 순간의 서버 시각(Request1207 #1): 잡기 요청에는 위치와 이 시각을 짝으로 싣는다.
    // 화면이 멈췄다 돌아온 프레임(긴 프레임·에디터 정지)에는 지금 시각과 마지막으로 그린 위치가 어긋나 방장이 경로 오차로 거절했다.
    private int routeStamp;
    public int RouteStamp => routeStamp != 0 ? routeStamp : Net.Clock.Stamp;

    public int Id => id;
    // 괴물 조준에 잡히는지(아직 잡히지 않았고, 방금 잡기 요청을 보내지 않았고, 물풍선에 갇히지 않았다 — §76 A8).
    public bool IsCatchable => !caught && !IsJailed && EscapeManager.ActionsAllowed && Time.unscaledTime - requestedAt > RequestRetrySeconds;
    // 도구(스턴건·물풍선·섬광탄)에 맞을 수 있는지(§76 A2): 잡히는 중이 아니면.
    public bool IsHittable => !caught && !crushed;
    public bool IsJailed => stun != null && stun.IsJailed;
    public StunReceiver Stun => stun;

    // 화면에 있는 AI(번호 → 모습). 도구 명중(ToolHitReceiver)이 AI 번호로 찾는다(§76 A7).
    private static readonly System.Collections.Generic.Dictionary<int, DecoyView> live = new System.Collections.Generic.Dictionary<int, DecoyView>();
    public static bool TryFind(int decoyId, out DecoyView view) => live.TryGetValue(decoyId, out view) && view != null;
    private StunReceiver stun;
    public const float BodyHeight = 1.9f;

    public void Init(EscapeManager owner, int decoyId, Color[] characterCrumbs = null)
    {
        crumbColors = characterCrumbs != null && characterCrumbs.Length > 0 ? characterCrumbs : null;
        manager = owner;
        id = decoyId;
        originalScale = transform.localScale;
        live[decoyId] = this;
        stun = GetComponent<StunReceiver>();
        if (stun == null) stun = gameObject.AddComponent<StunReceiver>();
        stun.Init(BodyHeight);
        foreach (SkinnedMeshRenderer r in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            if (r.sharedMaterial != null && r.sharedMaterial.HasProperty("_Color")) { crumbColor = r.sharedMaterial.color; break; }
        Animator animator = GetComponentInChildren<Animator>(true);
        if (animator != null)
        {
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms; // 화면 밖 AI는 뼈를 돌리지 않는다(50마리)
            driver = new PlayerAnimationDriver(animator);
        }
    }

    // 돌진 접촉 잡기(선딜레이 없음): 지금 본 경로 위치·시각으로 요청한다.
    public void RequestCatch() => RequestCatch(RoutePosition, RouteStamp);

    // 좌클릭 잡기(Request1207 #1): 선딜레이가 시작된 순간에 본 경로 위치·시각으로 요청한다(§46.2 GK4, §71 A2).
    public void RequestCatch(Vector3 seenRoutePosition, int seenStamp)
    {
        requestedAt = Time.unscaledTime;
        manager.Request(EscapeOp.DecoyCatch, id, seenStamp, seenRoutePosition);
    }

    // Request1207 #2: 분신을 잡은 술래 본인 화면에만 "분신이었다!"를 한 번 띄운다.
    // 이 모습이 잡힘을 처음 볼 때 한 번만 따진다 — 방장이 바뀌어도 모습은 그대로라 다시 뜨지 않고,
    // 잡힌 지 오래된 분신을 처음 보는 화면(늦게 들어옴)에는 띄우지 않는다. 바주카 폭발(CaughtBy 음수)은 해당 없음.
    public const double CloneNoticeWindow = 3.0;
    public static bool ShowsCloneCaught(in EscapeState.Decoy d, int localActor, double now)
        => d.Clone && d.CaughtBy > 0 && d.CaughtBy == localActor && now - d.CaughtAt <= CloneNoticeWindow;
    private bool cloneNoticeChecked;
    private static int LocalActor => NetPlayer.Local != null ? Net.Session.LocalSlot() : -1;

    // 상태가 바뀔 때: 경로가 없는 AI만 상태의 자리에 놓는다(경로가 있으면 Tick이 따라간다).
    private void OnDestroy()
    {
        if (live.TryGetValue(id, out DecoyView v) && v == this) live.Remove(id);
    }

    // 물풍선에 갇힌 AI의 높이(§76 A7): 진짜 쿠키(WaterTrapMotion)와 같은 시각표 — 0.6초 동안 5 m 떠올라 머물고, 풀리면 떨어진다(FallStunSeconds).
    private float LiftNow()
    {
        if (stun == null || stun.JailStartedAt < 0f) return 0f;
        float t = Time.time;
        if (t < stun.JailReleaseAt) return WaterTrapMotion.LiftAt(t - stun.JailStartedAt);
        float fall = (t - stun.JailReleaseAt) / StunReceiver.FallStunSeconds;
        if (fall >= 1f) return 0f;
        float top = WaterTrapMotion.LiftAt(stun.JailReleaseAt - stun.JailStartedAt);
        return top * (1f - fall * fall);
    }

    public void Apply(EscapeState.Decoy d)
    {
        if (caught || manager.Routes.TryGet(d.Id, out _)) return;
        transform.position = manager.SnapToGround(d.Pos + Vector3.up);
        transform.rotation = Quaternion.Euler(0f, d.Yaw, 0f);
        yaw = d.Yaw;
        yawSet = true;
    }

    public void Tick(EscapeState.Decoy d, double now)
    {
        footDown = driver != null && runSteps.Tick(driver.Animator) > 0; // 매 프레임 읽어야 박자를 놓치지 않는다
        if (d.Caught) { NoticeCloneCaught(d, now); TickCaught(d); return; }
        Follow(d, now);
        if (d.VoiceAt <= 0 || Time.unscaledTime < nextVoiceCheck) return;
        nextVoiceCheck = Time.unscaledTime + VoiceCheckSeconds;
        AudioClip clip = VoiceStore.ClipFor(d.Owner);
        if (clip == null) return;
        if (!DecoyVoice.TryCurrentPlay(d.VoiceAt, d.Seed, clip.length, now, out double start) || start == playingStart) return;
        float offset = (float)(now - start);
        if (offset >= clip.length) return; // 지난 재생은 건너뛴다(늦게 들어온 화면)
        playingStart = start;
        EnsureVoice();
        voice.clip = clip;
        voice.time = Mathf.Clamp(offset, 0f, clip.length - 0.01f);
        voice.Play();
    }

    // 경로를 따라간다: 위치·방향·애니메이션·발소리.
    private void Follow(EscapeState.Decoy d, double now)
    {
        routeStamp = Net.Clock.Stamp;
        if (!manager.Routes.TryActive(d.Id, now, out DecoyRoute route)) { SetMotion(PlayerMoveState.Idle, 0); ApplyLiftOnly(); return; }
        DecoyRoute.Pose pose = DecoyRoute.Sample(route, now, yawSet ? yaw : d.Yaw);
        bool flyRoute = route.Gait == DecoyGait.Fly; // §89.24 하늘 대포: 경로 높이 그대로(땅 맞춤 없음), 병 안에서는 몸을 그리지 않는다
        SetHidden(pose.Hidden);
        if (flyRoute) { targetGroundOffset = 0f; groundOffset = 0f; nextGroundCheck = Time.time + GroundCheckSeconds; }

        if (!flyRoute && Time.time >= nextGroundCheck)
        {
            nextGroundCheck = Time.time + GroundCheckSeconds;
            // 몸 캡슐 안에서 쏘므로 자기 몸에는 맞지 않는다.
            if (Physics.Raycast(pose.Position + Vector3.up * GroundProbeUp, Vector3.down, out RaycastHit hit, GroundProbeUp + GroundProbeDown, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && hit.collider.GetComponentInParent<DecoyView>() == null)
                targetGroundOffset = Mathf.Clamp(hit.point.y - pose.Position.y, -MaxGroundOffset, MaxGroundOffset);
        }
        groundOffset = Mathf.MoveTowards(groundOffset, targetGroundOffset, Time.deltaTime * 2f);
        Vector3 target = pose.Position + Vector3.up * (groundOffset + LiftNow());
        appliedLift = 0f;
        if (manager.Routes.Revision != seenRouteRevision)
        {
            // 새 경로를 받았다: 화면 위치와 새 경로 위치의 차이를 이음(6 m 넘으면 진짜 순간이동으로 보고 그냥 옮김)
            seenRouteRevision = manager.Routes.Revision;
            Vector3 jump = transform.position - target;
            correction = jump.sqrMagnitude > BlendMin * BlendMin && jump.sqrMagnitude < BlendMax * BlendMax ? jump : Vector3.zero;
        }
        if (correction != Vector3.zero)
            correction = Vector3.MoveTowards(correction, Vector3.zero, (correction.magnitude / BlendSeconds + 0.5f) * Time.deltaTime);
        transform.position = target + correction;

        if (!yawSet) { yaw = pose.Yaw; yawSet = true; }
        yaw = Mathf.MoveTowardsAngle(yaw, pose.Yaw, TurnSpeed * Time.deltaTime);
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        if (flyRoute && pose.Moving && !pose.Hidden) { SetMotion(PlayerMoveState.Jump, 0); return; }   // §90 J9 하늘 대포로 나는 AI도 점프 동작
        if (pose.Moving)
        {
            bool run = pose.Running; // 지친 AI는 경로의 달리기 끝 지점부터 걷는다(§46.4)
            SetMotion(run ? PlayerMoveState.Run : PlayerMoveState.Walk, 0);
            if (run && footDown && NearListener(transform.position)) GameAudio.PlayAt(SoundId.CookieStep, transform.position);
        }
        else if (route.Gait == DecoyGait.Dance && now < route.StartAt + route.HoldUntil) SetMotion(PlayerMoveState.Dance, route.DanceId);
        else SetMotion(PlayerMoveState.Idle, 0);
    }

    // §89.24 대포 병 안: 그리기만 끈다(forceRenderingOff — 캐릭터 모델 교체가 꺼 둔 몸을 다시 켜지 않게, §69 B5와 같은 이유).
    private bool hiddenInCannon;
    private void SetHidden(bool hidden)
    {
        if (hiddenInCannon == hidden) return;
        hiddenInCannon = hidden;
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = hidden;
    }

    // 경로가 없는(서 있는) AI도 갇히면 떠오른다 — 지금 보탠 높이만 바꾼다.
    private float appliedLift;
    private void ApplyLiftOnly()
    {
        float lift = LiftNow();
        if (Mathf.Approximately(lift, appliedLift)) return;
        transform.position += Vector3.up * (lift - appliedLift);
        appliedLift = lift;
    }

    private void SetMotion(PlayerMoveState state, byte danceId)
    {
        if (driver == null) return;
        if (state == PlayerMoveState.Dance) driver.PlayDance(danceId);
        else driver.ChangeState(state);
    }

    private static bool NearListener(Vector3 p)
    {
        Camera cam = Camera.main;
        return cam == null || (cam.transform.position - p).sqrMagnitude < StepAudibleDistance * StepAudibleDistance;
    }

    private void EnsureVoice()
    {
        if (voice != null) return;
        voice = gameObject.AddComponent<AudioSource>();
        voice.spatialBlend = 1f;
        voice.rolloffMode = AudioRolloffMode.Linear;
        voice.maxDistance = 30f;
        voice.loop = false;
        voice.playOnAwake = false;
    }

    // 잡힘: 잡은 괴물의 손(Grab_Socket)을 따라가며 진짜 쿠키와 같은 진행도에 눌림 소리 → 가루 → 사라짐. 잡은 괴물 본인 화면은 동작을 시작한다.
    // §109 B2 잡힘 연출은 종류마다 다르다: 손으로 잡힘(괴물 손을 따라가 눌림) / 바주카 폭발(그 자리에서 부서짐 — 처형 동작 없음).
    private interface ICatchPresentation { void Tick(DecoyView view, EscapeState.Decoy d); }
    private sealed class GrabCatchPresentation : ICatchPresentation
    {
        public void Tick(DecoyView view, EscapeState.Decoy d) => view.TickGrabCaught(d);
    }
    private sealed class BlastCatchPresentation : ICatchPresentation
    {
        public void Tick(DecoyView view, EscapeState.Decoy d) => view.BreakOnSpot();
    }
    private ICatchPresentation catchFx;

    private void NoticeCloneCaught(EscapeState.Decoy d, double now)
    {
        if (cloneNoticeChecked) return;
        cloneNoticeChecked = true;
        if (ShowsCloneCaught(d, LocalActor, now)) EscapeHud.Toast(EscapeTextsSO.Current.cloneCaught);
    }

    private void TickCaught(EscapeState.Decoy d)
    {
        if (catchFx == null) catchFx = d.CaughtByBlast ? (ICatchPresentation)new BlastCatchPresentation() : new GrabCatchPresentation();
        catchFx.Tick(this, d);
    }

    // 폭발로 잡힘: 그 자리에서 가루가 되어 사라진다(한 번만).
    private void BreakOnSpot()
    {
        if (crushed) return;
        caught = true;
        if (voice != null) voice.Stop();
        foreach (Collider col in GetComponentsInChildren<Collider>()) col.enabled = false;
        Crush(null);
    }

    private void TickGrabCaught(EscapeState.Decoy d)
    {
        if (!caught)
        {
            caught = true;
            if (voice != null) voice.Stop();
            foreach (Collider col in GetComponentsInChildren<Collider>()) col.enabled = false; // 괴물 손에 들린 동안 부딪히지 않는다
            // 진짜 쿠키와 같은 잡힌 동작(Held — 매달려 버둥거림, §46 사용자 요청). 쿠키 본인 화면의 RequestGrabKill과 같은 상태.
            SetMotion(PlayerMoveState.Held, 0);
        }
        MonsterController monster = FindMonster(d.CaughtBy);
        if (monster == null || monster.GrabSocket == null) return;
        if (!grabStarted)
        {
            grabStarted = true;
            if (monster.IsLocallyControlled && !monster.IsGrabKilling) monster.PlayGrabKill(); // 동작 상태는 괴물 동기화로 모두에게 간다
        }
        if (crushed) return;
        float progress = monster.GrabKillProgress;
        if (progress >= monster.GrabKillCrushNormalizedTime) { Crush(monster); return; }
        if (!squashPlayed && progress >= monster.GrabKillSquashStart)
        {
            squashPlayed = true;
            GameAudio.PlayAt(SoundId.MonsterSquash, transform.position);
        }
        if (!crumbsSpawned && progress >= monster.GrabKillCrumbTime) SpawnCrumbs(monster);
        Vector3 scale = CookieLifeStatePresenter.CrushScale(monster, progress);
        Transform socket = monster.GrabSocket;
        Vector3 toMonster = Vector3.ProjectOnPlane(monster.transform.position - socket.position, Vector3.up);
        Quaternion facing = toMonster.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(toMonster) : transform.rotation;
        transform.localScale = Vector3.Scale(originalScale, scale);
        transform.SetPositionAndRotation(socket.position - Vector3.up * (BodyCenterHeight * scale.y), facing);
    }

    private static MonsterController FindMonster(int actor)
    {
        foreach (IGameCharacter c in CharacterRegistry.All)
            if (c is MonsterController m && CharacterRegistry.IsAlive(c) && c.View != null && c.View.Owner != null && c.View.Owner.ActorNumber == actor) return m;
        return null;
    }

    // 진짜 쿠키(CookieLifeStatePresenter.SpawnCrumbs)와 같은 가루: 같은 VFX 프리팹을 괴물 손 위치에서 괴물 앞쪽으로 터뜨리고, 조각마다 몸 색.
    private void SpawnCrumbs(MonsterController monster)
    {
        crumbsSpawned = true;
        GameAudio.PlayAt(SoundId.CookieCrumble, transform.position);
        CookieLifeStatePresenter look = CookieLook();
        if (look == null || look.BreakVfxPrefab == null) return;
        Vector3 position = monster != null ? monster.GrabSocket.position : transform.position + Vector3.up * BodyCenterHeight;
        Vector3 forward = monster != null ? Vector3.ProjectOnPlane(monster.transform.forward, Vector3.up) : transform.forward;
        Quaternion rotation = forward.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(forward) : Quaternion.identity;
        GameObject burst = Instantiate(look.BreakVfxPrefab, position, rotation);
        var particles = burst.GetComponent<ParticleSystem>();
        if (particles == null) return;
        var emit = new ParticleSystem.EmitParams();
        for (int i = 0; i < look.CrumbCount; i++)
        {
            emit.startColor = crumbColors != null ? crumbColors[i % crumbColors.Length] : i % 3 == 0 ? look.CrumbColor : crumbColor;
            particles.Emit(emit, 1);
        }
    }

    private static CookieLifeStatePresenter CookieLook()
    {
        if (cookieLook == null)
        {
            var prefab = Resources.Load<GameObject>("HideOrSeekPlayer");
            if (prefab != null) cookieLook = prefab.GetComponentInChildren<CookieLifeStatePresenter>(true);
        }
        return cookieLook;
    }

    private void Crush(MonsterController monster)
    {
        crushed = true;
        if (!crumbsSpawned) SpawnCrumbs(monster);
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true)) r.enabled = false;
    }

    // 상태에서 지워졌을 때: 잡혀서 이미 부서졌으면 조용히, 아니면(마녀 시간·주인이 잡힘) 가루와 함께 사라진다.
    public void Vanish()
    {
        if (!crushed)
        {
            crushed = true;
            SpawnCrumbs(null);
        }
        Destroy(gameObject);
    }
}
