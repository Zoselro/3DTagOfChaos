using System.Collections.Generic;
// using ExitGames.Client.Photon; // §115 S7
// using Photon.Pun; // §115 S7
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using TagOfChaos.Networking;

// 거대 괴물 연출(모든 화면, Request1009Plan.md §64.5·64.7). EscapeManager.Start가 붙인다. 위치·동작·마법진은 모두
// 방 속성(NetKeys.Giant = GiantState, 마녀 시각)과 공통 시계로 계산해 모든 화면이 같다.
// - 등장(§113): 세운 마법진(눈 → 가시 → 금 → 구체 → 시럽, GiantRules.CircleSeconds) → 괴물이 마법진을 통과해 걸어 나옴(RevealSeconds, 면 뒤는 잘라 그림) → 마법진 사라짐.
// - 걷기: GiantState 길. Walk 동작은 이동 속도에 맞춰 빨라진다(GiantRules.WalkAnimRate — 발이 미끄러지지 않게). 발 넷(Foot_FL·FR·BL·BR)이 땅에 닿을 때마다(FootstepClock — 동작 박자 FootGaits.GiantWalk) 그 발에서 쿵 소리(앞발은 흔들림도),
//   걸어간 자리에 시럽 웅덩이. 모델의 제자리걸음용 Puddle 뼈는 숨긴다(실제로 움직이면 발밑에서 미끄러져 보였다).
// - 밟기: StompAt부터 Monster_Stomp(0.9초)을 그 시각에 맞춰 재생, 발이 닿는 순간 쿵·흔들림·먼지.
// - 층 이동(§113): 몸 앞에 선 마법진으로 걸어 들어가고, 다른 곳 마법진에서 걸어 나온다(GiantState.Sink 0→1 = 들어간 정도). 마녀가 도착하면(걷기 끝) 0.5초 동안 사라진다.
// 동작은 Animator 컨트롤러 없이 PlayableGraph(Idle·Walk·Stomp 섞기)로 돌려 시각을 직접 정한다.
public class GiantPresenter : NetBehaviour /* §115 S7: 예전 MonoBehaviourPunCallbacks */
{
    private const float VanishSeconds = 0.5f;
    private const float WeightSpeed = 6f;        // 동작 섞기(초당)
    private const float TurnSpeed = 220f;        // 몸 돌리기(도/초)
    private const float StepShakeNear = 0.12f, StepShakeRange = 30f, StepShakeSeconds = 0.25f;
    private const float StompShakeNear = 0.45f, StompShakeRange = 45f, StompShakeSeconds = 0.5f;
    private const float DripInterval = 0.7f;

    public static GiantPresenter Current { get; private set; }

    private EscapeManager manager;
    private GiantSettingsSO settings;
    private Transform root, model;
    private Renderer[] renderers = new Renderer[0];
    private GiantSkin skin;
    private readonly List<Transform> puddleBones = new List<Transform>();
    private Transform head;
    private readonly Transform[] feet = new Transform[4];               // FootGaits.GiantWalk.Feet 순서
    private readonly FootstepClock steps = new FootstepClock(FootGaits.GiantWalk);
    private System.Action<int> onFootDown;
    private bool stepping;
    private readonly GiantGroundSnap snap = new GiantGroundSnap(1 << 0);   // §99.1 그리는 몸만 발밑 땅에(Default 레이어 — 캐릭터 레이어 제외)

    private PlayableGraph graph;
    private AnimationMixerPlayable mixer;
    // private AnimationClipPlayable idlePlayable, walkPlayable, stompPlayable;
    // private float idleTime, walkTime, wIdle = 1f, wWalk, wStomp;
    private AnimationClipPlayable idlePlayable, walkPlayable, stompPlayable, roarPlayable;
    private float idleTime, walkTime, wIdle = 1f, wWalk, wStomp, wRoar;
    private double roarStart;                              // 14부: 이번 등장의 포효 시작(공통 시계)
    private readonly GiantRoarCue roarCue = new GiantRoarCue();
    private const float RoarShakeNear = 0.3f, RoarShakeRange = 90f, RoarShakeSeconds = 2.8f;

    private MixedSummonPortal introPortal, warpFromPortal, warpToPortal;
    private GiantState state;
    private bool hasState;
    private float yaw;
    private bool placed;
    private double impactPlayedFor = -1;
    private float nextDrip;

    public bool IsShown => root != null && root.gameObject.activeSelf;
    public Vector3 HeadPosition => head != null ? head.position : root != null ? root.position + Vector3.up * GiantRules.Height * 0.8f : Vector3.zero;

    public void Init(EscapeManager owner)
    {
        manager = owner;
        settings = GiantSettingsSO.Current;
        Current = this;
        ReadState();
    }

    private void OnDestroy()
    {
        if (graph.IsValid()) graph.Destroy();
        if (Current == this) Current = null;
        skin?.Destroy();
    }

    // §115 S2: 예전 Photon 속성 콜백 자리 — 감싸는 층 공유 상태(Net.State)의 바뀜 알림을 받는다
    public override void OnEnable()
    {
        base.OnEnable();
        Net.State.RoomChanged += OnRoomStateChanged; // §115 S2
    }

    // §115 S2: 예전 Photon 속성 콜백 자리 — 감싸는 층 공유 상태(Net.State)의 바뀜 알림을 받는다
    public override void OnDisable()
    {
        base.OnDisable();
        Net.State.RoomChanged -= OnRoomStateChanged; // §115 S2
    }

    // public override void OnRoomPropertiesUpdate(Hashtable changed)
    private void OnRoomStateChanged(IReadOnlyDictionary<string, object> changed)
    {
        if (changed.ContainsKey(NetKeys.Giant)) ReadState();
    }

    public override void OnJoinedRoom() => ReadState();

    private void ReadState() => hasState = GiantState.TryGetCurrent(out state);

    private void Update()
    {
        stepping = false;
        if (!hasState || !WitchTimeline.TryGetAppearAt(out double appearAt) || RoomState.TryGetInt(NetKeys.GameResult, out _))
        {
            HideAll();
            return;
        }
        if (root == null && !Build()) { hasState = false; return; }

        double now = Net.Clock.Time;
        double walkStart = WitchTimeline.WalkStart(appearAt);
        double walkEnd = WitchTimeline.WalkEnd(appearAt);
        UpdateIntroPortal(now, appearAt);
        roarStart = GiantRules.RoarStart(appearAt);
        UpdateWarpPortals(now);

        // 보이는 정도: 마법진을 지나 나옴 → (마녀 도착) 사라짐
        float reveal = GiantRules.RevealProgress(now, appearAt);
        float vanish = now >= walkEnd ? Mathf.Clamp01((float)(now - walkEnd) / VanishSeconds) : 0f;
        if (reveal <= 0f || vanish >= 1f) { SetBodyVisible(false); return; }
        SetBodyVisible(true);

        GiantState.Pose pose = state.Sample(now, walkStart, RoomState.TimeAttackSeconds());
        GiantPassage passage = Passage(now, reveal, pose);
        if (passage.Active) { snap.Reset(); pose.Speed = passage.Speed; }   // 지나가는 동안은 새 자리에서 바로 맞춘다
        root.position = snap.Apply(passage.Active ? passage.Body : pose.Position, Time.deltaTime);   // §99.1
        yaw = placed ? Mathf.MoveTowardsAngle(yaw, pose.Yaw, TurnSpeed * Time.deltaTime) : pose.Yaw;
        placed = true;
        root.rotation = Quaternion.Euler(0f, yaw, 0f);
        skin.Apply(1f - vanish, passage.Active, passage.Plane);

        Animate(now, pose);
        Roar(now);
        double stompT = state.StompAt > 0 ? now - state.StompAt : -1;
        stepping = pose.Speed > 0f && !(stompT >= 0 && stompT < GiantRules.StompSeconds); // 밟기 중에는 발소리 없음(마법진을 지나며 걷는 동안은 남)
        if (pose.Speed > 0f) Footsteps(pose);
        StompImpact(now);
    }

    // ---------------- 동작 ----------------

    private void Animate(double now, GiantState.Pose pose)
    {
        float dt = Time.deltaTime;
        double stompT = state.StompAt > 0 ? now - state.StompAt : -1;
        bool stomping = stompT >= 0 && stompT < GiantRules.StompSeconds;
        bool walking = !stomping && pose.Speed > 0f;
        double roarT = roarPlayable.IsValid() ? now - roarStart : -1;
        bool roaring = !stomping && !walking && roarT >= 0 && roarT < GiantRules.RoarSeconds;
        if (roaring)
        {
            wRoar = 1f; wStomp = 0f; wWalk = 0f; wIdle = 0f; // 포효는 처음과 끝이 Idle 자세라 섞지 않아도 이어진다
            roarPlayable.SetTime(roarT);
        }
        else if (stomping)
        {
            wStomp = 1f; wWalk = 0f; wIdle = 0f; // 빠른 내리찍기 — 섞지 않고 바로
            stompPlayable.SetTime(stompT);
        }
        else
        {
            wStomp = Mathf.MoveTowards(wStomp, 0f, WeightSpeed * 2f * dt);
            wWalk = Mathf.MoveTowards(wWalk, walking ? 1f : 0f, WeightSpeed * dt);
            wRoar = Mathf.MoveTowards(wRoar, 0f, WeightSpeed * dt);
            // wIdle = Mathf.Max(0f, 1f - wWalk - wStomp);
            wIdle = Mathf.Max(0f, 1f - wWalk - wStomp - wRoar);
        }
        if (walking) walkTime += dt * GiantRules.WalkAnimRate(pose.Speed);
        idleTime += dt;
        walkPlayable.SetTime(Wrap(walkTime, settings.WalkClip));
        idlePlayable.SetTime(Wrap(idleTime, settings.IdleClip));
        mixer.SetInputWeight(0, wIdle);
        mixer.SetInputWeight(1, wWalk);
        mixer.SetInputWeight(2, wStomp);
        if (roarPlayable.IsValid()) mixer.SetInputWeight(3, wRoar);
    }

    private static double Wrap(float t, AnimationClip clip) => clip != null && clip.length > 0f ? t % clip.length : 0;

    private void LateUpdate()
    {
        foreach (Transform b in puddleBones) if (b != null) b.localScale = Vector3.zero; // 동작이 쓴 뒤에 숨긴다
        // 걷기 동작 시간(walkTime)은 걸을 때만 흐른다. 밟기·가라앉기 중에는 박자만 넘기고 소리는 내지 않는다.
        if (root != null && settings.WalkClip != null && settings.WalkClip.length > 0f)
        {
            if (onFootDown == null) onFootDown = FootDown;
            steps.Advance(walkTime / settings.WalkClip.length, stepping ? onFootDown : null);
        }
    }

    // 발 하나가 땅에 닿음: 그 발 자리에서 쿵. 앞발(0·1번)만 흔들림(너무 잦지 않게).
    private void FootDown(int foot)
    {
        Vector3 at = feet[foot] != null ? feet[foot].position : root.position;
        GameAudio.PlayAt(SoundId.GiantStep, at);
        if (foot < 2) Shake(at, StepShakeNear, StepShakeRange, StepShakeSeconds);
    }

    private void Footsteps(GiantState.Pose pose)
    {
        if (Time.time >= nextDrip && settings.SyrupColors != null && settings.SyrupColors.Length > 0)
        {
            nextDrip = Time.time + DripInterval;
            Vector2 r = Random.insideUnitCircle * 2.5f;
            GiantDeathFx.SyrupDrip(root.position + root.rotation * new Vector3(r.x, 0.2f, r.y), settings.SyrupColors[Random.Range(0, settings.SyrupColors.Length)]);
        }
    }

    private void StompImpact(double now)
    {
        if (state.StompAt <= 0 || state.StompAt == impactPlayedFor) return;
        double t = now - state.StompAt;
        if (t < GiantRules.StompImpactSeconds) return;
        impactPlayedFor = state.StompAt;
        if (t > GiantRules.StompImpactSeconds + 0.5) return; // 늦게 들어온 화면은 지난 밟기를 다시 보이지 않는다
        GameAudio.PlayAt(SoundId.GiantAttack, state.StompCenter); // 공격 소리 끝(0.4 s)의 쿵이 발이 닿는 순간과 맞도록 만든 클립
        Shake(state.StompCenter, StompShakeNear, StompShakeRange, StompShakeSeconds);
        ParticleSystem dust = EscapeVisuals.CreateParticles("GiantStompDust", null, new EscapeVisuals.ParticleStyle
        {
            Lifetime = new Vector2(0.7f, 1.1f), Speed = new Vector2(4f, 8f), Size = new Vector2(1.2f, 2.4f),
            Color = new Color(0.75f, 0.62f, 0.5f, 0.8f), MaxParticles = 30, EmissionOff = true,
            Shape = ParticleSystemShapeType.Circle, Radius = 1.5f, ShapeRotation = new Vector3(90f, 0f, 0f),
            GrowTo = 1.8f, FadeFrom = Color.white, FadeTo = Color.white, AlphaFrom = 0.7f, Once = true,
        });
        dust.transform.position = state.StompCenter + Vector3.up * 0.3f;
        dust.Emit(24);
        Destroy(dust.gameObject, 2f);
    }

    private static void Shake(Vector3 at, float near, float range, float seconds)
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        float k = 1f - Mathf.Clamp01(Vector3.Distance(cam.transform.position, at) / range);
        if (k > 0f) CameraShake.Add(near * k, seconds);
    }

    // 14부 Q6·Q7: 포효가 시작되는 순간 한 번 — 소리(2D, 모두 같은 크기)와 화면 흔들림. 위치·시각은 공통 시계로 각자 계산하므로
    // 네트워크로 보내는 것이 없다(Photon·Steam 어느 쪽이든 같다).
    private void Roar(double now)
    {
        if (!roarCue.Tick(now, roarStart)) return;
        GameAudio.Play(SoundId.GiantRoar);
        Shake(HeadPosition, RoarShakeNear, RoarShakeRange, RoarShakeSeconds);
    }

    // ---------------- 마법진(§113 세운 마법진) ----------------

    // 지금 마법진을 지나가는 중이면 몸 자리·자르는 면·걷는 속도(등장 걸어 나오기, 층 이동 들어가기·나오기)
    private struct GiantPassage
    {
        public bool Active;
        public Vector3 Body;
        public Vector4 Plane;
        public float Speed;
    }

    private GiantPassage Passage(double now, float reveal, GiantState.Pose pose)
    {
        if (reveal < 1f)
            return new GiantPassage
            {
                Active = true, Body = PortalPassage.Exiting(state.Spawn, state.SpawnYaw, reveal), Plane = introPortal.ClipPlane,
                Speed = PortalPassage.Speed(GiantRules.RevealSeconds),
            };
        double w = state.WarpAt > 0 ? now - state.WarpAt : -1;
        if (w < 0 || w >= GiantRules.WarpSeconds) return default;
        bool entering = w < GiantRules.WarpSinkSeconds;
        float k = entering ? pose.Sink : 1f - pose.Sink;              // 들어간 정도 / 나온 정도
        bool walking = k > 0f && k < 1f;
        float passSpeed = walking ? PortalPassage.Speed(GiantRules.WarpSinkSeconds - 1f) : 0f;
        return entering
            ? new GiantPassage { Active = true, Body = PortalPassage.Entering(state.WarpFrom, pose.Yaw, k), Plane = warpFromPortal.ClipPlane, Speed = passSpeed }
            : new GiantPassage { Active = true, Body = PortalPassage.Exiting(state.WarpTo, state.WarpYaw, k), Plane = warpToPortal.ClipPlane, Speed = passSpeed };
    }

    private void UpdateIntroPortal(double now, double appearAt)
    {
        if (introPortal == null) return;
        introPortal.Place(PortalPassage.ExitPortal(state.Spawn, state.SpawnYaw), state.SpawnYaw);
        float fade = 1f - Mathf.Clamp01((float)(now - GiantRules.RevealEnd(appearAt)) / GiantRules.CircleFadeSeconds);
        introPortal.Set(GiantRules.PortalDrawProgress(now, appearAt), fade);
    }

    // 들어가는 곳: 0~1초 그려짐(몸 앞, 몸 쪽을 봄), 다 들어간 뒤(2.5초) 1초 사라짐. 나오는 곳: 2.5~3.5초 그려짐, 다 나온 뒤(5초) 1초 사라짐.
    private void UpdateWarpPortals(double now)
    {
        if (warpFromPortal == null) return;
        double w = state.WarpAt > 0 ? now - state.WarpAt : -1;
        warpFromPortal.Place(PortalPassage.EnterPortal(state.WarpFrom, state.Yaw), PortalPassage.EnterPortalYaw(state.Yaw));
        warpToPortal.Place(PortalPassage.ExitPortal(state.WarpTo, state.WarpYaw), state.WarpYaw);
        DrawWarp(warpFromPortal, w, 0.0);
        DrawWarp(warpToPortal, w, GiantRules.WarpSinkSeconds);
    }

    private static void DrawWarp(MixedSummonPortal portal, double w, double start)
    {
        double t = w - start;
        if (w < 0 || t < 0 || t > GiantRules.WarpSinkSeconds + 1.0) { portal.Set(0f, 0f); return; }
        float draw = Mathf.Clamp01((float)(t / GiantRules.WarpPortalDrawSeconds));
        float alpha = 1f - Mathf.Clamp01((float)(t - GiantRules.WarpSinkSeconds));
        portal.Set(draw, alpha);
    }

    // ---------------- 모델 ----------------

    private bool Build()
    {
        if (settings.Model == null || settings.IdleClip == null || settings.WalkClip == null || settings.StompClip == null)
        {
            Debug.LogError("[Giant] GiantSettings is missing the model or clips.");
            return false;
        }
        introPortal = MixedSummonPortal.Create(transform, settings.PortalMaterial, settings.SyrupColors);
        warpFromPortal = MixedSummonPortal.Create(transform, settings.PortalMaterial, settings.SyrupColors);
        warpToPortal = MixedSummonPortal.Create(transform, settings.PortalMaterial, settings.SyrupColors);

        root = new GameObject("Giant").transform;
        root.SetParent(transform, false);
        model = Instantiate(settings.Model, root, false).transform;
        model.localScale = Vector3.one * GiantRules.Scale;
        foreach (Collider c in model.GetComponentsInChildren<Collider>(true)) Destroy(c);
        foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
        {
            if (t.name.StartsWith("Puddle_")) puddleBones.Add(t);
            else if (t.name == "Head") head = t;
            else { int foot = System.Array.IndexOf(FootGaits.GiantWalk.Feet, t.name); if (foot >= 0) feet[foot] = t; }
        }

        renderers = model.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer r in renderers)
            if (r is SkinnedMeshRenderer sk) sk.updateWhenOffscreen = true; // 5배로 커져 원래 경계 상자로는 잘려 보였다
        skin = new GiantSkin(renderers, settings.PortalClipMaterial);

        Animator animator = model.GetComponent<Animator>();
        if (animator == null) animator = model.gameObject.AddComponent<Animator>();
        animator.runtimeAnimatorController = null;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        graph = PlayableGraph.Create("Giant");
        graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
        // mixer = AnimationMixerPlayable.Create(graph, 3);
        mixer = AnimationMixerPlayable.Create(graph, 4);
        idlePlayable = Clip(settings.IdleClip, 0);
        walkPlayable = Clip(settings.WalkClip, 1);
        stompPlayable = Clip(settings.StompClip, 2);
        if (settings.RoarClip != null) roarPlayable = Clip(settings.RoarClip, 3); // 없으면 포효 없이 Idle(예전과 같음)
        mixer.SetInputWeight(0, 1f);
        AnimationPlayableOutput.Create(graph, "Giant", animator).SetSourcePlayable(mixer);
        graph.Play();
        root.gameObject.SetActive(false);
        return true;
    }

    private AnimationClipPlayable Clip(AnimationClip clip, int input)
    {
        AnimationClipPlayable p = AnimationClipPlayable.Create(graph, clip);
        p.SetSpeed(0); // 시각은 직접 정한다(공통 시계)
        p.SetApplyFootIK(false);
        graph.Connect(p, 0, mixer, input);
        return p;
    }

    private void SetBodyVisible(bool visible)
    {
        if (root != null && root.gameObject.activeSelf != visible) root.gameObject.SetActive(visible);
        if (!visible) placed = false;
    }

    private void HideAll()
    {
        SetBodyVisible(false);
        if (introPortal != null) introPortal.Set(0f, 0f);
        if (warpFromPortal != null) warpFromPortal.Set(0f, 0f);
        if (warpToPortal != null) warpToPortal.Set(0f, 0f);
    }
}
