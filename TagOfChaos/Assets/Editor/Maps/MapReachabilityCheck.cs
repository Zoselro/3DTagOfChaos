using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

// §110.13 P 길이 끊기지 않는 맵(사용자 원칙): 거대 괴물이 부술 수 있는 것을 모두 부순 뒤에도
// 시작 자리에서 모든 상자·건물 재료 자리·출구·스파이 로켓 자리·무지개 상자 자리까지 쿠키(AI 분신 길)로 걸어갈 수 있어야 한다.
// 편집기에서 쿠키 길(NavMesh)을 그 자리에서 구워 확인한다 — ① 지금 모습 ② 모든 부서지는 물체를 SetBroken한 모습(끝나면 되돌림).
// 출구 문은 열린 것으로(문 충돌 끔) 본다.
public interface IReachTarget
{
    string Name { get; }
    Vector3 Position { get; }
    float Reach { get; }                 // 이 수평 거리 안에 서면 쓸 수 있다(게임의 E 판정과 같게)
    bool Accepts(Vector3 standPoint);    // 이 자리에 서면 쓸 수 있는가
}

// 게임의 E 판정(CharacterInteractor): 수평 거리 ≤ 사물 범위, 높이 차 ≤ 2.5 m
public class TransformTarget : IReachTarget
{
    public const float MaxHeightDifference = 2.5f;   // CharacterInteractor.MaxHeightDifference와 같게
    public const float DefaultReach = 2.2f;           // 편집기에 사물이 아직 없을 때(상자는 실행 중에 생긴다) — MaterialChest 기본값
    protected readonly Transform t; private readonly string kind;
    public TransformTarget(string kind, Transform t) { this.kind = kind; this.t = t; }
    public string Name => kind + ":" + t.name;
    public virtual Vector3 Position => Interactable != null ? Interactable.InteractionPoint : t.position;
    public virtual float Reach => Interactable != null ? Interactable.InteractionRange : DefaultReach;
    private IInteractable Interactable => t.GetComponentInParent<IInteractable>();
    public virtual bool Accepts(Vector3 p)
    {
        Vector3 d = p - Position;
        if (Mathf.Abs(d.y) > MaxHeightDifference) return false;
        d.y = 0f;
        return d.magnitude <= Reach;
    }
}

// 출구: 트리거 자리에서 수평 ExitTouchRadius 안에 들어가면 나간다(EscapeGate.InExit)
public sealed class ExitTarget : TransformTarget
{
    public ExitTarget(string kind, Transform t) : base(kind, t) { }
    public override Vector3 Position => t.position;
    public override float Reach => EscapeGate.ExitTouchRadius;
}

// 목적지 목록을 맵에서 모은다(추상화 — 종류마다 하나)
public interface IReachTargetSource { IEnumerable<IReachTarget> Collect(EscapeManager m, Scene scene); }

public abstract class FieldTargetSource : IReachTargetSource
{
    protected abstract string Field { get; }
    protected abstract string Kind { get; }
    public IEnumerable<IReachTarget> Collect(EscapeManager m, Scene scene)
    {
        var f = typeof(EscapeManager).GetField(Field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (!(f?.GetValue(m) is Transform[] arr)) yield break;
        foreach (Transform t in arr) if (t != null) yield return new TransformTarget(Kind, t);
    }
}
public sealed class ChestTargets : FieldTargetSource { protected override string Field => "chestAnchors"; protected override string Kind => "Chest"; }
public sealed class RocketTargets : FieldTargetSource { protected override string Field => "rocketAnchors"; protected override string Kind => "Rocket"; }
public sealed class RainbowTargets : FieldTargetSource { protected override string Field => "rainbowAnchors"; protected override string Kind => "Rainbow"; }

public sealed class NamedTargets : IReachTargetSource
{
    private readonly string prefix, kind; private readonly bool exit;
    public NamedTargets(string prefix, string kind, bool exit = false) { this.prefix = prefix; this.kind = kind; this.exit = exit; }
    public IEnumerable<IReachTarget> Collect(EscapeManager m, Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Transform t in root.GetComponentsInChildren<Transform>(false))
                if (t.name.StartsWith(prefix)) yield return exit ? new ExitTarget(kind, t) : new TransformTarget(kind, t);
    }
}

// 부술 물체 고르기(추상화)
public interface IBreakScope
{
    IEnumerable<DestructibleUnit> Breakable(Scene scene, DestructibleCatalog catalog);
}

// 부서지는 목록 전부(가장 엄격 — 비교용)
public sealed class AllUnitsScope : IBreakScope
{
    public IEnumerable<DestructibleUnit> Breakable(Scene scene, DestructibleCatalog catalog) => catalog.Units;
}

// 거대 괴물 길(NavMesh)에 선 몸의 앞 상자(GiantDestruction.FrontBox)가 닿을 수 있는 물체만
public sealed class GiantReachScope : IBreakScope
{
    public const float FlatReach = GiantDestruction.BodyHalfWidth + GiantRules.FrontReach + 1.5f;   // 몸 반 폭 + 앞발 + 걸음 여유
    public const float TopReach = GiantDestruction.BodyHeight + 0.3f;                                // 앞 상자 윗면(몸 발 기준)

    public IEnumerable<DestructibleUnit> Breakable(Scene scene, DestructibleCatalog catalog)
    {
        if (!GiantNavMesh.HasAgentType) return catalog.Units;   // 거대 괴물 길 종류가 없으면 엄격하게 전부
        Physics.SyncTransforms();
        Bounds b = MapReachabilityCheck.SceneBoundsOf(scene);
        NavMeshBuildSettings s = MapNavMeshRules.GiantSettings();
        NavMeshData data = NavMeshBuilder.BuildNavMeshData(s, MapNavMeshRules.GiantSources(b, scene), b, Vector3.zero, Quaternion.identity);
        NavMeshDataInstance inst = NavMesh.AddNavMeshData(data);
        var list = new List<DestructibleUnit>();
        try
        {
            var filter = new NavMeshQueryFilter { agentTypeID = s.agentTypeID, areaMask = NavMesh.AllAreas };
            foreach (DestructibleUnit u in catalog.Units)
                if (Reaches(u.Bounds, filter)) list.Add(u);
        }
        finally { NavMesh.RemoveNavMeshData(inst); Object.DestroyImmediate(data); }
        return list;
    }

    public static bool Reaches(Bounds unit, NavMeshQueryFilter filter)
    {
        float radius = Mathf.Max(unit.extents.x, unit.extents.z) + FlatReach;
        Vector3 probe = new Vector3(unit.center.x, unit.min.y, unit.center.z);
        if (!NavMesh.SamplePosition(probe, out NavMeshHit hit, radius, filter)) return false;
        return GiantRules.FlatDistance(hit.position, unit.ClosestPoint(hit.position)) <= FlatReach && unit.min.y <= hit.position.y + TopReach;
    }
}

public static class MapReachabilityCheck
{
    public const float SampleRadius = 3f;

    // "모두 부순 모습"에서 무엇을 부술지(추상화) — 기본은 거대 괴물이 실제로 닿는 것만(하늘 섬 건물은 1층만 다니는 거대 괴물이 못 부순다)
    public static IBreakScope BreakScope = new GiantReachScope();

    public static readonly IReachTargetSource[] Sources =
    {
        new ChestTargets(), new RocketTargets(), new RainbowTargets(),
        new NamedTargets("Repair_Point", "Building"), new NamedTargets("ExitTrigger_", "Exit", true),
    };

    public struct Result { public string Map; public int Targets, Broken; public List<string> Unreachable, UnreachableBroken; }

    // 열린 씬 하나를 확인한다(씬은 저장하지 않는다 — 바꾼 것은 모두 되돌림)
    public static Result Check(Scene scene)
    {
        var res = new Result { Map = scene.name, Unreachable = new List<string>(), UnreachableBroken = new List<string>() };
        EscapeManager m = Object.FindFirstObjectByType<EscapeManager>();
        Transform spawn = FindByPrefix(scene, "PlayerSpawn");
        if (m == null || spawn == null) { res.Unreachable.Add("setup: manager/spawn missing"); return res; }
        var targets = Sources.SelectMany(s => s.Collect(m, scene)).ToList();
        res.Targets = targets.Count;

        var doors = new List<Collider>();   // 출구 문·건물 문은 열린 것으로
        foreach (EscapeGate g in Object.FindObjectsByType<EscapeGate>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            foreach (Transform t in g.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("Door_")) foreach (Collider c in t.GetComponentsInChildren<Collider>()) if (c.enabled) doors.Add(c);
        // 건물 문(InteractableDoor)도 사람이 E로 연다 — 열린 것으로
        foreach (InteractableDoor d in Object.FindObjectsByType<InteractableDoor>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            foreach (Collider c in d.GetComponentsInChildren<Collider>()) if (c.enabled && !c.isTrigger) doors.Add(c);
        foreach (Collider c in doors) c.enabled = false;
        try
        {
            res.Unreachable = Unreachable(scene, spawn.position, targets);
            Transform map = DestructibleCatalog.FindMap(scene);
            DestructibleCatalog cat = DestructibleCatalog.Build(map, DestructionRulesSO.Current);
            List<DestructibleUnit> broken = BreakScope.Breakable(scene, cat).ToList();
            res.Broken = broken.Count;
            foreach (DestructibleUnit u in broken) DestructionNet.SetBroken(u, true);
            try { res.UnreachableBroken = Unreachable(scene, spawn.position, targets); }
            finally { for (int i = broken.Count - 1; i >= 0; i--) DestructionNet.SetBroken(broken[i], false); }
        }
        finally { foreach (Collider c in doors) c.enabled = true; }
        return res;
    }

    private static List<string> Unreachable(Scene scene, Vector3 start, List<IReachTarget> targets)
    {
        Physics.SyncTransforms();
        Bounds b = SceneBounds(scene);
        NavMeshBuildSettings s = MapNavMeshRules.DecoySettings();
        List<NavMeshBuildSource> sources = MapNavMeshRules.DecoySources(b, null, 0f);
        NavMeshData data = NavMeshBuilder.BuildNavMeshData(s, sources, b, Vector3.zero, Quaternion.identity);
        NavMeshDataInstance inst = NavMesh.AddNavMeshData(data);
        var bad = new List<string>();
        try
        {
            var filter = new NavMeshQueryFilter { agentTypeID = s.agentTypeID, areaMask = NavMesh.AllAreas };
            if (!NavMesh.SamplePosition(start, out NavMeshHit from, SampleRadius, filter)) { bad.Add("start off mesh"); return bad; }
            var path = new NavMeshPath();
            foreach (IReachTarget t in targets)
            {
                if (!Reachable(from.position, t, filter, path, out string why)) bad.Add(t.Name + why);
            }
        }
        finally { NavMesh.RemoveNavMeshData(inst); Object.DestroyImmediate(data); }
        return bad;
    }

    // 목적지 근처 길까지 가는 길을 찾고, 끝난 자리에 서서 쓸 수 있으면 닿는 것으로 본다
    // (길이 목적지 바로 아래까지 안 가도 E 범위 안이면 된다 — 사람이 실제로 쓰는 기준)
    public static bool Reachable(Vector3 from, IReachTarget t, NavMeshQueryFilter filter, NavMeshPath path, out string why)
    {
        why = "";
        float radius = Mathf.Max(SampleRadius, t.Reach + TransformTarget.MaxHeightDifference);
        if (!NavMesh.SamplePosition(t.Position, out NavMeshHit to, radius, filter)) { why = " (no ground)"; return false; }
        if (!NavMesh.CalculatePath(from, to.position, filter, path) || path.corners.Length == 0) { why = " (no path)"; return false; }
        Vector3 end = path.corners[path.corners.Length - 1];
        if (t.Accepts(end)) return true;
        why = " (stops " + (end - t.Position).ToString("F1") + ")";
        return false;
    }

    public static Bounds SceneBoundsOf(Scene scene) => SceneBounds(scene);

    private static Bounds SceneBounds(Scene scene)
    {
        Bounds b = new Bounds(Vector3.zero, Vector3.zero); bool any = false;
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Collider c in root.GetComponentsInChildren<Collider>(false))
            {
                if (c.isTrigger || c.bounds.size.magnitude > 2000f) continue;
                if (!any) { b = c.bounds; any = true; } else b.Encapsulate(c.bounds);
            }
        b.Expand(4f);
        return b;
    }

    private static Transform FindByPrefix(Scene scene, string prefix)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) if (t.name.StartsWith(prefix)) return t;
        return null;
    }
}
