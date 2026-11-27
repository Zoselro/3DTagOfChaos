using System.Collections.Generic;
// using ExitGames.Client.Photon; // §115 S7
// using Photon.Pun; // §115 S7
// using Photon.Realtime; // §115 S7
using UnityEngine;
using UnityEngine.AI;
using TagOfChaos.Networking;

// 거대 괴물 두뇌(방장 전용, Request1009Plan.md §64.3·64.4). EscapeManager.Start가 붙인다.
// - 대상: 가장 가까운 산 사람(쿠키·스파이·술래). 한 번 정하면 TargetHoldSeconds 동안 유지하고, 다른 사람이 절반 거리보다 가까울 때만 바꾼다.
// - 길: 거대 괴물 NavMesh(GiantNavMesh — 건물은 돌아가고 소품은 통과). 대상 둘레의 거대 괴물 길 위 점(목표점)까지 걷는다.
//   대상이 건물 안이면 목표점 = 대상에게 가장 가까운 문 앞(쿠키 길로 잰다) → 문 쪽을 보고 기다린다(사용자 결정 A).
//   목표점까지 걸어갈 길이 없으면(다른 층·떨어진 구역) 마법진으로 가라앉았다가 목표점 둘레에서 솟아오른다(WarpCooldown마다 한 번).
// - 밟기: 대상이 앞발 자리에서 StompTriggerRange 안이면 빠르게 내리찍고, 발이 닿는 순간(StompImpactSeconds) 판정 원 안의 사람을 죽인다.
//   §93.B 몸통 기준: 매 프레임 산 사람 누구든 몸 중심 StompBodyTrigger 안이면 찍고, 발이 닿는 순간 몸 중심 StompBodyRadius 안이면 죽는다.
// - §93.A 경사로: 경사로에는 거대 괴물 길이 없다(연결만). 대상이 경사로 위면 가운데 선 위 그 자리까지 걸어가고(ChaseOnRamp),
//   대상 고르기는 수평 거리 대신 걷는 길이(경사로 펼침 포함)로 잰다.
// - 부수기(§66): 걷는 동안 몸 앞에 닿은 소품은 바로 부서지고, 앞을 막는 텐트·건물은 멈춰 밟아 한 단계씩 부순다(GiantDestruction).
//   서 있는 텐트·건물 안의 사람은 살고(붕괴 밟기도 판정이 먼저), 대상이 숨은 건물은 남은 단계만큼 쫓는 비용이 붙는다.
// - 계단(§68 GP6): 대상이 시계탑 계단 구역에 있으면 그 위로 가서 계단을 10번 밟아 부순다(지상·지하가 끊겨도 된다).
// - 10초 포기(§65): 갈 수도 부술 것도 없이 목표점에서 10초 기다리면 그 사람을 잠시 빼고 다른 사람을 쫓는다(GiantPatience).
// 상태는 Room Prop NetKeys.Giant(GiantState) 하나 — 방장이 바뀌면 새 방장이 거기서 이어 받는다.
public class GiantBrain : MonoBehaviour
{
    private const float ThinkSeconds = 0.25f;
    private const float RetargetDistance = 2.5f;   // 목표점이 이만큼 바뀌면 새 길
    private const float TargetHoldSeconds = 4f;
    private const float SwitchRatio = 0.5f;
    private const float WarpCooldown = 8f;
    private const float GoalReach = 10f;           // 대상에서 거대 괴물 길까지 이 거리 안이면 바깥에 있다고 본다
    private const float IndoorGap = 4f;            // 목표점이 대상에서 이만큼 넘게 떨어져 있으면 건물 안
    private const float DoorSearch = 30f;
    private const int SpawnTries = 80, WarpTries = 24; // §81 G1: 건물 안 후보를 버리므로 넉넉히
    private const float SweepSeconds = 0.1f;        // 걸으며 소품 부수기 검사 주기

    private EscapeManager manager;
    private GiantState state;
    private bool hasState;
    private double judgedStompAt = -1;
    private float nextThink;
    private int targetActor = -1;
    private float targetSince;
    private readonly List<IGameCharacter> targets = new List<IGameCharacter>();
    private NavMeshPath path;
    private readonly List<Vector3> rampTail = new List<Vector3>(); // §93.A 경사로 위 대상: 경사로 끝에서 대상 자리까지의 가운데 선(Walk가 뒤에 붙인다)
    private readonly List<Vector3> scratchTail = new List<Vector3>();
    private readonly Dictionary<int, RouteMemo> routeMemo = new Dictionary<int, RouteMemo>(); // §93.A-6 대상별 걷는 길이(잠시 기억)
    private const float RouteMemoSeconds = 0.5f;
    private const float UnreachableExtra = 1000f;  // 걸어서 못 가는 사람(마법진 이동) — 예전 "다른 층" 비용과 같은 값
    private const float OnMeshGap = 1.5f;          // 몸이 거대 괴물 길에서 이만큼 안이면 길 위
    private struct RouteMemo { public float At, Length; }
    private readonly List<Vector3> rampLead = new List<Vector3>(); // §92-2 경사로 위에서 길을 찾으면 끝까지의 가운데 선(Walk가 앞에 붙인다)
    private InteractableDoor[] doors;
    private readonly Collider[] overlap = new Collider[128];
    private readonly List<DestructibleUnit> hitProps = new List<DestructibleUnit>();
    private int stompUnit = -1;                    // 이번 밟기가 때리는 텐트·건물(방장만 기억)
    private float nextSweep;
    private readonly GiantPatience patience = new GiantPatience();
    private bool waitingNow;                       // 이번 생각에서 목표점에 서서 기다리기만 했는지
    private Vector3 targetPos;
    private readonly GiantChase chase = new GiantChase();   // §101.2 가까우면 앞질러 가로막기

    public void Init(EscapeManager owner) => manager = owner;

    private void Update()
    {
        if (!Net.Session.IsHost || manager == null)
        {
            hasState = false; // 방장이 되면 방 속성에서 다시 읽는다
            return;
        }
        if (!hasState)
        {
            if (!GiantState.TryGetCurrent(out state)) return;
            hasState = true;
            judgedStompAt = GiantRules.AdoptJudgedStomp(state.StompAt, judgedStompAt, Net.Clock.Time); // V-01 이전 방장이 판정한 밟기
        }
        if (!WitchTimeline.TryGetAppearAt(out double appearAt) || RoomState.TryGetInt(NetKeys.GameResult, out _)) return;

        double now = Net.Clock.Time;
        double walkStart = WitchTimeline.WalkStart(appearAt);
        if (now >= WitchTimeline.WalkEnd(appearAt)) return; // 마녀가 도착했다 — 거대 괴물은 사라진다(GiantPresenter)

        // 발이 닿는 순간 판정(매 프레임 — 생각 주기에 묶이지 않게)
        if (GiantRules.ShouldJudgeStomp(state.StompAt, judgedStompAt, now))
        {
            judgedStompAt = state.StompAt;
            Judge(state.StompCenter);
        }

        if (now >= walkStart && Time.time >= nextSweep)
        {
            nextSweep = Time.time + SweepSeconds;
            SweepProps(now, walkStart);
        }

        if (now >= walkStart && TryBodyStomp(now, walkStart)) return; // §93.B 몸통 둘레에 들어오면 생각 주기를 기다리지 않고 바로 찍는다

        if (now < walkStart || Time.time < nextThink) return;
        nextThink = Time.time + ThinkSeconds;
        if (state.WarpAt > 0 && now < state.WarpAt + GiantRules.WarpSeconds) return;
        if (state.StompAt > 0 && now < state.StompAt + GiantRules.StompSeconds + GiantRules.StompCooldown) return;
        Think(now, walkStart);
        if (targetActor >= 0 && patience.Tick(targetActor, waitingNow, targetPos, Time.time))
        {
            Debug.Log($"[Giant] Gave up on actor {targetActor} after {GiantPatience.GiveUpSeconds:F0} s (unreachable at {targetPos}).");
            targetActor = -1;
        }
    }

    private void Think(double now, double walkStart)
    {
        waitingNow = false;
        GiantState.Pose pose = state.Sample(now, walkStart, RoomState.TimeAttackSeconds());
        IGameCharacter target = PickTarget(pose.Position, pose.Speed);
        if (target == null)
        {
            if (pose.Speed > 0f) Stand(now, pose, pose.Yaw); // 쫓을 사람이 없으면 선다
            return;
        }
        Vector3 t = target.gameObject.transform.position;
        targetPos = t;

    //     // 밟기: 같은 높이(층)에서 앞발 자리 가까이
    //     if (GiantRules.ShouldStomp(pose.Position, t))
    //     {
    //         float yaw = GiantRules.YawTo(pose.Position, t, pose.Yaw);
    //         Stand(now, pose, yaw, commit: false);
    //         state.StompAt = now;
    //         state.StompCenter = GiantRules.StompCenter(pose.Position, yaw); // 높이 = 거대 괴물이 선 바닥(판정 ±StompHeight)
    //         stompUnit = GiantDestruction.ShelterOf(t, Units)?.Id ?? -1;    // 대상이 숨은 텐트·건물을 함께 때린다
    //         Commit();
    //         return;
    //     }

        // §93.B 밟기는 Update의 TryBodyStomp(몸통 기준, 매 프레임)로 옮김

        // 계단 구역에 숨은 대상: 그 위로 가서 계단을 밟는다
        DestructibleUnit stairs = GiantDestruction.StairsOf(t, Units);
        if (stairs != null)
        {
            if (GiantDestruction.CanHitStairs(pose.Position, stairs))
            {
                StompUnit(now, pose, stairs);
                return;
            }
            if (StairsGoal(pose.Position, stairs, out Vector3 sg) && ReachableOnFoot(pose.Position, sg))
            {
                bool still = !state.Moves || pose.Speed <= 0f;
                if (still && GiantRules.FlatDistance(pose.Position, sg) < 1f) { waitingNow = true; return; } // 더 가까이 못 감
                if (still || GiantRules.FlatDistance(state.End, sg) > RetargetDistance) Walk(now, pose, sg, GiantRules.YawTo(sg, stairs.Zone.center, state.Yaw));
                return;
            }
        }

        // §93.A-3 대상이 경사로 위(거대 괴물 길 밖): 가운데 선 위 그 자리까지 걸어간다. 못 가면 아래 예전 길(마법진 이동)로
        if (TargetOnRamp(t, out GiantRampLinks.Ramp tr, out float tAlong) && ChaseOnRamp(now, pose, t, tr, tAlong)) return;

        // §101.2 추격: 같은 층·바깥(거대 괴물 길 둘레)에서 30 m 안이면 대상이 가는 쪽 앞을 목표로(40 m 넘으면 풀림)
        Vector3 velocity = chase.Observe(targetActor, t, Time.time);
        bool outdoors = GiantNavMesh.Sample(t, GoalReach, out Vector3 near) && GiantRules.FlatDistance(near, t) <= IndoorGap && !GiantRules.OtherFloor(near.y, t.y);
        IGiantPursuit pursuit = chase.Decide(pose.Position, t, !GiantRules.OtherFloor(pose.Position.y, t.y), outdoors);
        Vector3 aim = pursuit.Goal(pose.Position, t, velocity);
        if (!TryGoal(aim, out Vector3 goal, out float faceYaw)) return;
        if (!ReachableOnFoot(pose.Position, goal))
        {
            // Request1127 6부 G7: 부서지는 물체 구역(부순 비닐하우스 등) 안의 대상은 구역 가장자리까지 걸어간다 — 바로 순간이동하지 않는다
            if (TryWalkToZoneEdge(now, pose, t)) return;
            Debug.Log($"[Giant] Unreachable goal {goal} for target {t} (path {(path != null ? path.status.ToString() : "-")}, outdoors {outdoors}, zone {(GiantWarpGuard.ZoneOf(t, Units)?.Root.name ?? "-")}).");
            if (state.WarpAt <= 0 || now >= state.WarpAt + GiantRules.WarpSeconds + WarpCooldown) StartWarp(now, pose, goal, t);
            return;
        }
        // 앞을 막는 텐트·건물: 멈춰서 밟아 부순다(걷던 방향, 서 있으면 길의 첫 꺾임 쪽)
        Vector3[] corners = path.corners;
        float moveYaw = pose.Speed > 0f ? pose.Yaw : corners.Length > 1 ? GiantRules.YawTo(pose.Position, corners[1], pose.Yaw) : pose.Yaw;
        DestructibleUnit block = GiantDestruction.Sweep(Catalog, pose.Position, moveYaw, GiantDestruction.Ahead(Mathf.Max(pose.Speed, GiantRules.BaseSpeed)), overlap, null);
        if (block != null)
        {
            StompUnit(now, pose, block);
            return;
        }
        bool idle = !state.Moves || pose.Speed <= 0f;
        if (idle && GiantRules.FlatDistance(pose.Position, goal) < 1f)
        {
            waitingNow = true; // 대상에게 더 못 감(부서지지 않는 곳) — 10초 뒤 포기
            if (Mathf.Abs(Mathf.DeltaAngle(state.Yaw, faceYaw)) > 10f) Stand(now, pose, faceYaw); // 문 앞: 문 쪽을 본다
            return;
        }
        if (idle || GiantRules.FlatDistance(state.End, goal) > pursuit.RetargetDistance) Walk(now, pose, goal, faceYaw);
    }

    // 대상 고르기(같은 사람 TargetHoldSeconds 유지, 절반 거리보다 가까운 사람이 생기면 바꿈).
    private IGameCharacter PickTarget(Vector3 from, float speed)
    {
        CollectTargets(targets);
        IGameCharacter nearest = null, current = null;
        float nearestD = float.MaxValue, currentD = float.MaxValue;
        foreach (IGameCharacter c in targets)
        {
            Vector3 p = c.gameObject.transform.position;
            if (patience.IsIgnored(c.View.Owner.ActorNumber, p, Time.time)) continue; // 10초 포기한 사람(잠시)
            // float d = GiantRules.FlatDistance(from, p) + (GiantRules.OtherFloor(from.y, p.y) ? 1000f : 0f) // 같은 층 먼저
            //           + GiantDestruction.AggroExtra(p, Units, speed);                                // 숨은 건물을 부수는 시간
            // §93.A-6 걷는 길이(경사로 펼침 포함 — 고원 위 사람이 150 m 경사로 너머여도 가깝게 보던 것), 못 가면 +1000
            float d = RouteDistance(c.View.Owner.ActorNumber, from, p) + GiantDestruction.AggroExtra(p, Units, speed);
            if (d < nearestD) { nearestD = d; nearest = c; }
            if (c.View.Owner.ActorNumber == targetActor) { current = c; currentD = d; }
        }
        bool keep = current != null && (Time.time - targetSince < TargetHoldSeconds || nearestD > currentD * SwitchRatio);
        IGameCharacter chosen = keep ? current : nearest;
        if (chosen != null && chosen.View.Owner.ActorNumber != targetActor)
        {
            targetActor = chosen.View.Owner.ActorNumber;
            targetSince = Time.time;
        }
        return chosen;
    }

    // 대상 둘레의 거대 괴물 길 위 목표점. 건물 안이면 대상에게 가장 가까운 문 앞(문 쪽을 바라봄).
    private bool TryGoal(Vector3 target, out Vector3 goal, out float faceYaw)
    {
        faceYaw = state.Yaw;
        if (GiantNavMesh.Sample(target, GoalReach, out goal) && !GiantRules.OtherFloor(goal.y, target.y)
            && GiantRules.FlatDistance(goal, target) <= IndoorGap)
        {
            faceYaw = GiantRules.YawTo(goal, target, state.Yaw);
            return true;
        }
        if (TryDoorFront(target, out goal, out faceYaw)) return true;
        return GiantNavMesh.Sample(target, GoalReach * 2f, out goal) && !GiantRules.OtherFloor(goal.y, target.y);
    }

    private bool TryDoorFront(Vector3 target, out Vector3 front, out float faceYaw)
    {
        front = default;
        faceYaw = state.Yaw;
        if (doors == null) doors = FindObjectsByType<InteractableDoor>(FindObjectsSortMode.None);
        if (path == null) path = new NavMeshPath();
        var cookie = new NavMeshQueryFilter { agentTypeID = 0, areaMask = NavMesh.AllAreas };
        if (!NavMesh.SamplePosition(target, out NavMeshHit from, 3f, cookie)) return false;
        float best = float.MaxValue;
        foreach (InteractableDoor door in doors)
        {
            if (door == null) continue;
            Vector3 d = door.transform.position;
            if (GiantRules.FlatDistance(d, target) > DoorSearch || GiantRules.OtherFloor(d.y, target.y)) continue;
            if (!GiantNavMesh.Sample(d, 9f, out Vector3 outside) || GiantRules.OtherFloor(outside.y, d.y)) continue;
            if (!NavMesh.SamplePosition(d, out NavMeshHit dh, 3f, cookie)) continue;
            if (!NavMesh.CalculatePath(from.position, dh.position, cookie, path) || path.status != NavMeshPathStatus.PathComplete) continue;
            float len = PathLength(path);
            if (len >= best) continue;
            best = len;
            front = outside;
            faceYaw = GiantRules.YawTo(outside, d, state.Yaw);
        }
        return best < float.MaxValue;
    }

    private static DestructibleCatalog Catalog => DestructionNet.Instance != null ? DestructionNet.Instance.Catalog : null;
    private static IReadOnlyList<DestructibleUnit> Units => Catalog?.Units;

    // 걷는 동안 몸 앞에 닿은 소품은 바로 부서진다(멈추지 않음, §66.4).
    private void SweepProps(double now, double walkStart)
    {
        DestructionNet net = DestructionNet.Instance;
        if (net == null || (state.WarpAt > 0 && now < state.WarpAt + GiantRules.WarpSeconds)) return;
        GiantState.Pose pose = state.Sample(now, walkStart, RoomState.TimeAttackSeconds());
        if (pose.Speed <= 0f) return;
        GiantDestruction.Sweep(net.Catalog, pose.Position, pose.Yaw, 0.5f, overlap, hitProps);
        foreach (DestructibleUnit u in hitProps) net.Hit(u.Id);
    }

    // 텐트·건물 하나를 밟는다(그쪽을 보고, 발이 닿는 순간 Judge가 한 단계 올린다).
    private void StompUnit(double now, GiantState.Pose pose, DestructibleUnit unit)
    {
        Vector3 aim = unit.Bounds.ClosestPoint(pose.Position);
        float yaw = GiantRules.FlatDistance(aim, pose.Position) > 0.5f ? GiantRules.YawTo(pose.Position, aim, pose.Yaw) : pose.Yaw;
        Stand(now, pose, yaw, commit: false);
        state.StompAt = now;
        state.StompCenter = GiantRules.StompCenter(pose.Position, yaw);
        stompUnit = unit.Id;
        Commit();
        Debug.Log($"[Giant] Stomp {unit.Grade} {unit.Root.name} (#{unit.Id}, {unit.Level + 1}/{unit.HitsToBreak}).");
    }

    // 계단 구역에서 가장 가까운, 지금 층의 거대 괴물 길 위 점
    private static bool StairsGoal(Vector3 body, DestructibleUnit stairs, out Vector3 goal)
    {
        Vector3 near = stairs.Zone.ClosestPoint(body);
        near.y = body.y;
        return GiantNavMesh.Sample(near, GiantDestruction.StairsReach + 8f, out goal) && !GiantRules.OtherFloor(goal.y, body.y);
    }

    // private bool ReachableOnFoot(Vector3 from, Vector3 goal)
    // {
    //     if (!GiantNavMesh.Sample(from, 4f, out Vector3 start)) return false;
    //     if (path == null) path = new NavMeshPath();
    //     return NavMesh.CalculatePath(start, goal, GiantNavMesh.Filter, path) && path.status == NavMeshPathStatus.PathComplete;
    // }
    // private bool ReachableOnFoot(Vector3 from, Vector3 goal)
    // {
    //     rampLead.Clear();
    //     if (path == null) path = new NavMeshPath();
    //     // §92-2 경사로(다리) 위: 거대 괴물 길이 없으니 가운데 선을 따라 한쪽 끝까지 가서 거기서 길을 찾는다
    //     if (GiantRampLinks.OnRamp(from, out GiantRampLinks.Ramp ramp, out int seg)) return LeaveRamp(ramp, seg, goal);
    //     // if (!GiantNavMesh.Sample(from, 4f, out Vector3 start)) return false;
    //     if (!GiantNavMesh.Sample(from, 4f, out Vector3 start))
    //     {
    //         // §93-1 경사로 양 끝 구간(가운데 선 끝 ↔ 거대 괴물 길): 길에서 4 m 넘게 떨어져 있어 "못 걷는 곳"으로 보고
    //         // 순간이동(가라앉았다 솟음)하던 자리. 경사로 위와 같이 가까운 끝까지 가운데 선을 따라간 뒤 길을 찾는다.
    //         if (GiantRampLinks.OnRampEnd(from, out GiantRampLinks.Ramp endRamp, out int endSeg)) return LeaveRamp(endRamp, endSeg, goal);
    //         return false;
    //     }
    //     return NavMesh.CalculatePath(start, goal, GiantNavMesh.Filter, path) && path.status == NavMeshPathStatus.PathComplete;
    // }

    // §93.A-4 몸이 거대 괴물 길 위(OnMeshGap 안)면 그대로 길 찾기. 아니고 경사로 위(Locate — 끝 구간·층참·U턴 포함)면
    // 가까운 끝까지 가운데 선을 따라간 뒤 길을 찾는다. 둘 다 아니면 4 m 안 길에서(예전과 같음).
    private bool ReachableOnFoot(Vector3 from, Vector3 goal)
    {
        rampLead.Clear();
        if (path == null) path = new NavMeshPath();
        bool sampled = GiantNavMesh.Sample(from, 4f, out Vector3 start);
        bool onMesh = sampled && GiantRules.FlatDistance(from, start) <= OnMeshGap && Mathf.Abs(from.y - start.y) <= OnMeshGap;
        if (!onMesh && GiantRampLinks.Locate(from, out GiantRampLinks.Ramp ramp, out _, out float along)) return LeaveRamp(ramp, along, goal);
        if (!sampled) return false;
        return NavMesh.CalculatePath(start, goal, GiantNavMesh.Filter, path) && path.status == NavMeshPathStatus.PathComplete;
    }

    // §93.A 경사로 위 along 자리 → 위·아래 끝 중 목표까지 더 짧은 쪽(가운데 선 + 끝에서 목표까지 펼친 길이).
    // 성공하면 path = 그 끝에서 목표까지, rampLead = 지금 자리에서 그 끝까지(가운데 선).
    private bool LeaveRamp(GiantRampLinks.Ramp ramp, float along, Vector3 goal)
    {
        float best = float.MaxValue;
        int bestSide = -1;
        for (int side = 0; side < 2; side++)
        {
            bool toTop = side == 1;
            if (!NavMesh.CalculatePath(toTop ? ramp.Top : ramp.Bottom, goal, GiantNavMesh.Filter, path) || path.status != NavMeshPathStatus.PathComplete) continue;
            float len = GiantRampLinks.PathLength(GiantRampLinks.Expand(path.corners)) + (toTop ? ramp.Length - along : along);
            if (len < best) { best = len; bestSide = side; }
        }
        if (bestSide < 0) return false;
        bool top = bestSide == 1;
        NavMesh.CalculatePath(top ? ramp.Top : ramp.Bottom, goal, GiantNavMesh.Filter, path);
        rampLead.AddRange(GiantRampLinks.LeadBetween(ramp, along, top ? ramp.Length : 0f));
        return true;
    }

    // // 경사로 위 → 위·아래 끝 중 목표까지 더 짧은 쪽. 성공하면 path = 그 끝에서 목표까지, rampLead = 지금 자리에서 그 끝까지.
    // private bool LeaveRamp(GiantRampLinks.Ramp ramp, int seg, Vector3 goal)
    // {
    //     float best = float.MaxValue;
    //     int bestSide = -1;
    //     for (int side = 0; side < 2; side++)
    //     {
    //         bool toTop = side == 1;
    //         if (!NavMesh.CalculatePath(toTop ? ramp.Top : ramp.Bottom, goal, GiantNavMesh.Filter, path) || path.status != NavMeshPathStatus.PathComplete) continue;
    //         // float len = PathLength(path) + GiantRampLinks.PathLength(GiantRampLinks.LeadTo(ramp, seg, toTop));
    //         // §93-1 길이 경사로 연결을 지나면 연결은 두 끝을 곧게 잇는 거리라 실제(굽은 경사로)보다 훨씬 짧다 — 그래서 경사로를
    //         // 오르던 중 다시 길을 찾으면 "아래로 내려가 연결을 타는 길"이 더 짧아 보여 되돌아 내려가고, 다시 오르기를 되풀이했다.
    //         // 가운데 선을 끼워 넣은(Expand) 실제 걷는 길이로 잰다.
    //         float len = GiantRampLinks.PathLength(GiantRampLinks.Expand(path.corners)) + GiantRampLinks.PathLength(GiantRampLinks.LeadTo(ramp, seg, toTop));
    //         if (len < best) { best = len; bestSide = side; }
    //     }
    //     if (bestSide < 0) return false;
    //     bool top = bestSide == 1;
    //     NavMesh.CalculatePath(top ? ramp.Top : ramp.Bottom, goal, GiantNavMesh.Filter, path);
    //     rampLead.AddRange(GiantRampLinks.LeadTo(ramp, seg, top));
    //     return true;
    // }

    // private void Walk(double now, GiantState.Pose pose, Vector3 goal, float faceYaw)
    // {
    //     // ReachableOnFoot이 방금 계산한 path를 쓴다
    //     // Vector3[] corners = path.corners;
    //     // int n = Mathf.Min(corners.Length, GiantState.MaxPoints);
    //     // var points = new Vector3[Mathf.Max(2, n)];
    //     // points[0] = pose.Position;
    //     // for (int i = 1; i < n; i++) points[i] = corners[i];
    //     // if (n < 2) points[1] = goal;
    //     // §92-2 경사로 연결을 지나는 길이면 가운데 선 점을 끼워 넣고, 경사로 위에서 출발하면 끝까지의 가운데 선을 앞에 붙인다
    //     Vector3[] corners = GiantRampLinks.Expand(path.corners);
    //     var list = new List<Vector3>(corners.Length + rampLead.Count + 1) { pose.Position };
    //     list.AddRange(rampLead);
    //     for (int i = 1; i < corners.Length; i++) list.Add(corners[i]);
    //     if (list.Count < 2) list.Add(goal);
    //     if (list.Count > GiantState.MaxPoints) list.RemoveRange(GiantState.MaxPoints, list.Count - GiantState.MaxPoints);
    //     Vector3[] points = list.ToArray();
    //     state.Points = points;
    //     state.MoveAt = now;
    //     state.Yaw = faceYaw;
    //     Commit();
    // }

    // §93.A tail: 길 끝 뒤에 붙일 점(경사로 끝 → 경사로 위 대상 자리). 없으면 null.
    private void Walk(double now, GiantState.Pose pose, Vector3 goal, float faceYaw, List<Vector3> tail = null)
    {
        // ReachableOnFoot(또는 RouteToRamp)이 방금 계산한 path·rampLead를 쓴다
        List<Vector3> list = BuildRoute(pose.Position, goal, tail);
        if (list.Count > GiantState.MaxPoints) list.RemoveRange(GiantState.MaxPoints, list.Count - GiantState.MaxPoints);
        state.Points = list.ToArray();
        state.MoveAt = now;
        state.Yaw = faceYaw;
        Commit();
    }

    // 지금 자리 → (경사로 위 출발이면 끝까지 가운데 선) → 길(경사로 연결은 가운데 선으로 펼침) → tail.
    private List<Vector3> BuildRoute(Vector3 from, Vector3 goal, List<Vector3> tail)
    {
        Vector3[] corners = GiantRampLinks.Expand(path.corners);
        var list = new List<Vector3>(corners.Length + rampLead.Count + (tail?.Count ?? 0) + 1) { from };
        list.AddRange(rampLead);
        for (int i = 1; i < corners.Length; i++) list.Add(corners[i]);
        if (tail != null) list.AddRange(tail);
        if (list.Count < 2) list.Add(goal);
        return list;
    }

    // ---------------- §93.A 경사로 위 대상 ----------------

    // 대상이 거대 괴물 길 밖(IndoorGap 넘게)이고 경사로 위(Locate)면 그 경사로·가운데 선 위 거리.
    private static bool TargetOnRamp(Vector3 target, out GiantRampLinks.Ramp ramp, out float along)
    {
        ramp = null;
        along = 0f;
        if (GiantNavMesh.Sample(target, IndoorGap, out Vector3 g) && !GiantRules.OtherFloor(g.y, target.y) && GiantRules.FlatDistance(g, target) <= IndoorGap) return false;
        return GiantRampLinks.Locate(target, out ramp, out _, out along);
    }

    // 거대 괴물 → 경사로 ramp 위 tAlong 자리까지 걷는 길. 성공하면 path·rampLead(+ tail)가 그 길이고 len = 길이.
    // 같은 경사로 위면 가운데 선만, 아니면 위·아래 끝 중 짧은 쪽까지 간 뒤 가운데 선을 따라 그 자리까지.
    private bool RouteToRamp(Vector3 from, GiantRampLinks.Ramp ramp, float tAlong, List<Vector3> tail, out float len)
    {
        tail.Clear();
        len = 0f;
        if (path == null) path = new NavMeshPath();
        bool sampled = GiantNavMesh.Sample(from, 4f, out Vector3 start);
        bool onMesh = sampled && GiantRules.FlatDistance(from, start) <= OnMeshGap && Mathf.Abs(from.y - start.y) <= OnMeshGap;
        if (!onMesh && GiantRampLinks.Locate(from, out GiantRampLinks.Ramp fr, out _, out float fAlong) && fr == ramp)
        {
            rampLead.Clear();
            path.ClearCorners();
            rampLead.AddRange(GiantRampLinks.LeadBetween(ramp, fAlong, tAlong));
            len = Mathf.Abs(tAlong - fAlong);
            return true;
        }
        float best = float.MaxValue;
        int bestSide = -1;
        for (int side = 0; side < 2; side++)
        {
            bool toTop = side == 1;
            if (!ReachableOnFoot(from, toTop ? ramp.Top : ramp.Bottom)) continue;
            float l = GiantRampLinks.PathLength(BuildRoute(from, toTop ? ramp.Top : ramp.Bottom, null)) + (toTop ? ramp.Length - tAlong : tAlong);
            if (l < best) { best = l; bestSide = side; }
        }
        if (bestSide < 0) return false;
        bool top = bestSide == 1;
        ReachableOnFoot(from, top ? ramp.Top : ramp.Bottom);
        tail.AddRange(GiantRampLinks.LeadBetween(ramp, top ? ramp.Length : 0f, tAlong));
        len = best;
        return true;
    }

    private bool ChaseOnRamp(double now, GiantState.Pose pose, Vector3 target, GiantRampLinks.Ramp ramp, float tAlong)
    {
        if (!RouteToRamp(pose.Position, ramp, tAlong, rampTail, out _)) return false;
        Vector3 goal = GiantRampLinks.PointAt(ramp, tAlong);
        float faceYaw = GiantRules.YawTo(goal, target, state.Yaw);
        bool idle = !state.Moves || pose.Speed <= 0f;
        if (idle && GiantRules.FlatDistance(pose.Position, goal) < 1f)
        {
            waitingNow = true;
            return true;
        }
        if (idle || GiantRules.FlatDistance(state.End, goal) > RetargetDistance) Walk(now, pose, goal, faceYaw, rampTail);
        return true;
    }

    // §93.A-6 대상 고르기용 걷는 길이(RouteMemoSeconds 동안 기억). path·rampLead를 덮어쓰므로 Think는 고른 뒤 다시 계산한다.
    private float RouteDistance(int actor, Vector3 from, Vector3 p)
    {
        if (routeMemo.TryGetValue(actor, out RouteMemo m) && Time.time - m.At < RouteMemoSeconds) return m.Length;
        float len = MeasureRoute(from, p);
        routeMemo[actor] = new RouteMemo { At = Time.time, Length = len };
        return len;
    }

    private float MeasureRoute(Vector3 from, Vector3 p)
    {
        if (TargetOnRamp(p, out GiantRampLinks.Ramp ramp, out float along) && RouteToRamp(from, ramp, along, scratchTail, out float rl))
            return rl + GiantRules.FlatDistance(GiantRampLinks.PointAt(ramp, along), p);
        if (GiantNavMesh.Sample(p, GoalReach * 2f, out Vector3 g) && !GiantRules.OtherFloor(g.y, p.y) && ReachableOnFoot(from, g))
            return GiantRampLinks.PathLength(BuildRoute(from, g, null)) + GiantRules.FlatDistance(g, p);
        return GiantRules.FlatDistance(from, p) + UnreachableExtra;
    }

    // ---------------- §93.B 몸통 기준 밟기 ----------------

    // 산 사람 누구든 몸 중심 StompBodyTrigger 안이면 가장 가까운 사람 쪽으로 바로 내리찍는다(마법진 이동·밟기·쿨타임 중이면 안 함).
    private bool TryBodyStomp(double now, double walkStart)
    {
        if (state.WarpAt > 0 && now < state.WarpAt + GiantRules.WarpSeconds) return false;
        if (state.StompAt > 0 && now < state.StompAt + GiantRules.StompSeconds + GiantRules.StompCooldown) return false;
        GiantState.Pose pose = state.Sample(now, walkStart, RoomState.TimeAttackSeconds());
        CollectTargets(targets);
        IGameCharacter nearest = null;
        float nearestD = float.MaxValue;
        foreach (IGameCharacter c in targets)
        {
            Vector3 p = c.gameObject.transform.position;
            if (!GiantRules.ShouldStompBody(pose.Position, p) || KillRules.IsShielded(c)) continue; // 보호 중인 사람 앞에서 헛밟기를 반복하지 않는다(V-04)
            float d = GiantRules.FlatDistance(pose.Position, p);
            if (d < nearestD) { nearestD = d; nearest = c; }
        }
        if (nearest == null) return false;
        Vector3 at = nearest.gameObject.transform.position;
        float yaw = nearestD > 0.5f ? GiantRules.YawTo(pose.Position, at, pose.Yaw) : pose.Yaw; // 앞발이 그 사람 쪽으로(모습만)
        Stand(now, pose, yaw, commit: false);
        state.StompAt = now;
        state.StompCenter = GiantRules.StompCenter(pose.Position, yaw); // 높이 = 거대 괴물이 선 바닥(판정 ±StompHeight)
        stompUnit = GiantDestruction.ShelterOf(at, Units)?.Id ?? -1;    // 그 사람이 숨은 텐트·건물을 함께 때린다
        Commit();
        return true;
    }

    private void Stand(double now, GiantState.Pose pose, float yaw, bool commit = true)
    {
        state.Points = new[] { pose.Position };
        state.MoveAt = now;
        state.Yaw = yaw;
        if (commit) Commit();
    }

    // Request1127 6부 G7: 대상이 부서지는 물체 구역 안이면(같은 층) 구역 둘레의 걸어갈 수 있는 점으로 걷는다. 걸었으면 true.
    private bool TryWalkToZoneEdge(double now, GiantState.Pose pose, Vector3 target)
    {
        DestructibleUnit zone = GiantWarpGuard.ZoneOf(target, Units);
        bool sameFloor = !GiantRules.OtherFloor(pose.Position.y, target.y);
        if (zone == null || !sameFloor) return false;
        foreach (Vector3 c in GiantWarpGuard.EdgeCandidates(zone.Zone, target))
        {
            if (!GiantNavMesh.Sample(c, 3f, out Vector3 edge) || GiantRules.OtherFloor(edge.y, target.y)) continue;
            if (!ReachableOnFoot(pose.Position, edge)) continue;
            if (GiantWarpGuard.ShouldWarp(false, sameFloor, true, true)) return false;
            bool still = !state.Moves || pose.Speed <= 0f;
            if (still && GiantRules.FlatDistance(pose.Position, edge) < 1f) { waitingNow = true; return true; } // 이미 가장자리 — 몸통 밟기를 기다린다
            if (still || GiantRules.FlatDistance(state.End, edge) > RetargetDistance) Walk(now, pose, edge, GiantRules.YawTo(edge, target, state.Yaw));
            Debug.Log($"[Giant] Target {target} is inside {zone.Root.name} — walking to its edge {edge} instead of warping.");
            return true;
        }
        return false;
    }

    // 걸어서 못 가는 목표점으로: 지금 자리에서 가라앉고, 목표점 둘레 빈 거대 괴물 길에서 솟아오른다.
    private void StartWarp(double now, GiantState.Pose pose, Vector3 goal, Vector3 target)
    {
        Vector3 to = WarpPoint(goal, target, (int)(now * 1000));
        float yaw = GiantRules.YawTo(to, target, pose.Yaw);
        state.WarpAt = now;
        state.WarpFrom = pose.Position;
        state.WarpTo = to;
        state.WarpYaw = yaw;
        state.Points = new[] { to };
        state.MoveAt = now + GiantRules.WarpSeconds;
        state.Yaw = yaw;
        Commit();
        Debug.Log($"[Giant] Warp {pose.Position} -> {to} (target {target}).");
    }

    // 목표점 둘레(대상에서 WarpMin~Max m, 같은 층)의 거대 괴물 길. 못 찾으면 목표점.
    private Vector3 WarpPoint(Vector3 goal, Vector3 target, int seed)
    {
        var rng = new System.Random(seed);
        for (int i = 0; i < WarpTries; i++)
        {
            float a = (float)rng.NextDouble() * 360f;
            float r = Mathf.Lerp(GiantRules.WarpMinDistance, GiantRules.WarpMaxDistance, (float)rng.NextDouble());
            Vector3 c = target + Quaternion.Euler(0f, a, 0f) * Vector3.forward * r;
            if (!GiantNavMesh.Sample(c, 3f, out Vector3 p) || GiantRules.OtherFloor(target.y, p.y) || manager.IsOutsideMap(p, -3f)) continue;
            if (!GiantSpawnRules.ClearOfBuildings(p, Units)) continue; // §81 G1(Q1): 큰 건물·계단 구역 안에 솟지 않는다
            if (!ReachableOnFoot(p, goal)) continue; // 내려선 곳에서 목표점까지 걸어갈 수 있어야 한다
            return p;
        }
        return goal;
    }

    // 밟힌 사람: 쿠키·스파이는 부서짐(HitCount 2), 술래는 사망 원인만(DeathCause.Giant — MonsterEscapeState가 숨기고 관전으로).
    private void Judge(Vector3 center)
    {
        CollectTargets(targets);
        int killed = 0;
        foreach (IGameCharacter c in targets)
        {
            Vector3 p = c.gameObject.transform.position;
            // if (!GiantRules.InStompRange(center, p)) continue;
            // if (!GiantRules.InStompZone(center, state.Yaw, p)) continue; // §93 몸통 밑으로 들어와도 밟힌다
            if (!GiantRules.InStompBody(GiantRules.BodyOfStomp(center, state.Yaw), p)) continue; // §93.B 몸 중심 둘레 StompBodyRadius
            if (KillRules.IsShielded(c)) // 호박 마차 안·대포 비행·회피 중은 밟혀도 산다(V-04, Q1)
            {
                Debug.Log($"[Giant] Actor {c.View.Owner.ActorNumber} was shielded (vehicle or dodge).");
                continue;
            }
            if (GiantDestruction.IsProtected(p, Units, out DestructibleUnit shelter))
            {
                Debug.Log($"[Giant] Actor {c.View.Owner.ActorNumber} survived inside {shelter.Root.name} ({shelter.Level}/{shelter.HitsToBreak}).");
                continue; // 아직 서 있는 벽이 막아 준다
            }
            NetPlayer owner = c.View.Owner;
            if (c.Role == CharacterRole.Monster)
                AuthorityProps.SetPlayer(owner.ActorNumber, new NetProps { { NetKeys.DeathCause, (int)DeathCause.Giant } });
            else
                AuthorityProps.SetPlayer(owner.ActorNumber, new NetProps { { NetKeys.HitCount, 2 }, { NetKeys.DeathCause, (int)DeathCause.Giant } });
            killed++;
            Debug.Log($"[Giant] Stomped actor {owner.ActorNumber} ({c.Role}) at {GiantRules.FlatDistance(center, p):F1} m from {center}.");
        }
        if (killed == 0) Debug.Log($"[Giant] Stomp at {center} hit nobody.");

        // 사람 판정 뒤에 물체: 때린 텐트·건물 한 단계 + 밟은 자리 둘레 소품(무너질 때 안의 사람은 살아서 드러난다 — 결정 3)
        DestructionNet net = DestructionNet.Instance;
        if (net == null) return;
        if (stompUnit >= 0) net.Hit(stompUnit);
        stompUnit = -1;
        GiantDestruction.PropsAround(net.Catalog, center, hitProps);
        foreach (DestructibleUnit u in hitProps) net.Hit(u.Id);
    }

    private void Commit()
    {
        state.Seq++;
        AuthorityProps.SetRoom(new NetProps { { NetKeys.Giant, state.Encode() } });
    }

    private static float PathLength(NavMeshPath p)
    {
        float l = 0f;
        Vector3[] c = p.corners;
        for (int i = 1; i < c.Length; i++) l += Vector3.Distance(c[i - 1], c[i]);
        return l;
    }

    // 쫓을 수 있는 사람: 맵에 남아 있고 살아 있는 쿠키·스파이, 살아 있는 술래.
    public static void CollectTargets(List<IGameCharacter> into)
    {
        into.Clear();
        foreach (IGameCharacter c in CharacterRegistry.All)
        {
            if (!CharacterRegistry.IsAlive(c) || c.View == null || c.View.Owner == null || !c.gameObject.activeInHierarchy) continue;
            NetPlayer owner = c.View.Owner;
            if (EscapeManager.HasLeftMap(owner.ActorNumber)) continue;
            if (RoomState.TryGetPlayerInt(owner, NetKeys.DeathCause, out int cause) && cause != (int)DeathCause.None) continue;
            if (c.Role == CharacterRole.Monster)
            {
                if (c is Behaviour b && !b.enabled) continue;
            }
            else if (RoomState.IsBroken(owner)) continue;
            into.Add(c);
        }
    }

    // ---------------- 등장(마녀 타이머 시작 때 방장, EscapeAuthority.StartWitchTimer) ----------------

    // 나올지 정한다: 오프라인 개발 방은 OfflineModeBootstrap 체크박스, 그 밖에는 확률(GiantSettingsSO.SpawnChance).
    public static bool RollSpawn(System.Random rng)
    {
        if (Net.Session.IsOffline && OfflineModeBootstrap.GiantOverride.HasValue) return OfflineModeBootstrap.GiantOverride.Value;
        return rng.NextDouble() < GiantSettingsSO.Current.SpawnChance;
    }

    // 나오는 자리(§81 R, 사용자 결정): 술래방 가운데 — 술래방을 부수며 나온다(MonsterRoomBreak). 맵 가운데를 바라본다.
    // 술래방이 없는 맵만 예전처럼 지상 거대 괴물 길 중 큰 건물·계단 구역 밖에서 모두에게서 가장 먼 곳.
    public static bool TryPickSpawn(EscapeManager manager, System.Random rng, out GiantState s)
    {
        s = default;
        if (manager == null || !GiantNavMesh.Ready) return false;
        Transform room = manager.MonsterRoom;
        if (room != null)
        {
            Vector3 at = room.position;
            if (GiantNavMesh.Sample(at, 6f, out Vector3 onMesh) && GiantRules.FlatDistance(onMesh, at) <= 4f) at = onMesh; // 엘리베이터 등을 비켜 길 위로
            Vector3 mid = new Vector3(manager.Area.Center.x, at.y, manager.Area.Center.y);
            float roomYaw = GiantRules.YawTo(at, mid, room.eulerAngles.y);
            s = new GiantState { Spawn = at, SpawnYaw = roomYaw, Points = new[] { at }, Yaw = roomYaw };
            return true;
        }
        GameObject spawn = SceneSpawnPoints.Find(SceneSpawnPoints.Cookie);
        float groundY = spawn != null ? spawn.transform.position.y : 0f;
        var people = new List<IGameCharacter>();
        CollectTargets(people);

        bool found = false;
        Vector3 bestPoint = default;
        float bestScore = -1f;
        for (int i = 0; i < SpawnTries; i++)
        {
            Vector2 xz = manager.Area.RandomPoint(rng, 15f);
            if (!GiantNavMesh.Sample(new Vector3(xz.x, groundY, xz.y), 4f, out Vector3 p)) continue;
            if (Mathf.Abs(p.y - groundY) > 4f || manager.InMonsterRoom(p)) continue;
            if (!GiantSpawnRules.ClearOfBuildings(p, Units)) continue; // §81 G1: 큰 건물·계단 구역 안에서 나오지 않는다
            float nearest = float.MaxValue;
            foreach (IGameCharacter c in people) nearest = Mathf.Min(nearest, GiantRules.FlatDistance(p, c.gameObject.transform.position));
            float score = Mathf.Min(nearest, GiantRules.SpawnMinDistance * 2f);
            if (score > bestScore) { bestScore = score; bestPoint = p; found = true; }
        }
        if (!found) return false;
        Vector3 center = new Vector3(manager.Area.Center.x, bestPoint.y, manager.Area.Center.y);
        float yaw = GiantRules.YawTo(bestPoint, center, 0f);
        s = new GiantState { Spawn = bestPoint, SpawnYaw = yaw, Points = new[] { bestPoint }, Yaw = yaw };
        return true;
    }
}
