using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// §110 T 거대 괴물이 걸어 올라갈 경사로를 찾는 방법(추상화 — GiantRampLinks가 Sources를 돈다).
public struct RampShape
{
    public string Name;
    public List<Vector3> Mid;        // 가운데 선(아래 → 위)
    public bool RequireBothEnds;     // 두 끝이 모두 거대 괴물 길에 닿아야 쓰는가
}

public interface IRampSource
{
    IEnumerable<RampShape> Find(Scene scene);
}

// 공통 뼈대(상속): 씬의 콜라이더 모으기
public abstract class RampSourceBase : IRampSource
{
    public abstract IEnumerable<RampShape> Find(Scene scene);

    protected static List<Collider> SolidColliders(Transform t)
    {
        var list = new List<Collider>();
        foreach (Collider c in t.GetComponentsInChildren<Collider>(true)) if (!c.isTrigger && c.enabled) list.Add(c);
        return list;
    }

    protected static IEnumerable<Transform> AllTransforms(Scene scene)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) yield return t;
    }
}

// 하늘 빵집(§92-2): "Ramps" 묶음 아래 경사로 — 위에서 격자로 잰 윗면 가운데 선(예전 방식 그대로)
public sealed class GroupRampSource : RampSourceBase
{
    public override IEnumerable<RampShape> Find(Scene scene)
    {
        foreach (Transform t in AllTransforms(scene))
        {
            if (t.name != GiantRampLinks.GroupName) continue;
            for (int i = 0; i < t.childCount; i++)
            {
                List<Collider> cols = SolidColliders(t.GetChild(i));
                if (cols.Count == 0) continue;
                yield return new RampShape { Name = t.GetChild(i).name, Mid = GiantRampLinks.CenterLine(cols), RequireBothEnds = true };
            }
        }
    }
}

// 진저브레드 시계탑 나선(§110 T, 사용자 요청: 거대 괴물도 나선 지형으로 올 수 있게): Helix_n/Ramp 콜라이더.
// 나선은 여러 바퀴가 위아래로 겹쳐 격자 방식은 쓸 수 없다 — 가운데 기둥 둘레 길 가운데 반지름에서 각도를 조금씩 돌며
// 바로 앞 높이보다 조금 낮은 윗면을 따라 내려가 가운데 선을 만든다. 위 끝은 시계탑 안(거대 괴물 길 없음)이라 아래 끝만 잇는다.
public sealed class HelixRampSource : RampSourceBase
{
    public const string Prefix = "Helix_";
    public const float StepDegrees = 6f, MaxDropPerStep = 1.6f;

    public override IEnumerable<RampShape> Find(Scene scene)
    {
        foreach (Transform t in AllTransforms(scene))
        {
            if (!t.name.StartsWith(Prefix) || (t.parent != null && t.parent.name.StartsWith(Prefix))) continue;
            Transform rampT = t.Find("Ramp");
            Collider ramp = rampT != null ? rampT.GetComponent<Collider>() : null;
            if (ramp == null) continue;
            List<Vector3> mid = Trace(ramp);
            if (mid.Count >= 2) yield return new RampShape { Name = t.name, Mid = mid, RequireBothEnds = false };
        }
    }

    // 나선 가운데 선(아래 → 위)
    public static List<Vector3> Trace(Collider ramp)
    {
        Bounds b = ramp.bounds;
        Vector3 axis = new Vector3(b.center.x, 0f, b.center.z);
        float rIn, rOut;
        if (!Band(ramp, axis, out rIn, out rOut)) return new List<Vector3>();
        float r = (rIn + rOut) * 0.5f;
        // 가장 높은 윗면에서 시작
        float bestY = float.MinValue, bestA = 0f;
        for (float a = 0f; a < 360f; a += StepDegrees)
            foreach (float y in Levels(ramp, At(axis, r, a, b.max.y + 1f), b.min.y - 1f))
                if (y > bestY) { bestY = y; bestA = a; }
        if (bestY == float.MinValue) return new List<Vector3>();
        // 내려가는 방향(시계/반시계) 고르기
        int dir = NextLevel(ramp, axis, r, bestA + StepDegrees, bestY, b, out _) ? 1 : -1;
        var down = new List<Vector3> { At(axis, r, bestA, bestY) };
        float ang = bestA, cur = bestY;
        for (int guard = 0; guard < 2000; guard++)
        {
            ang += dir * StepDegrees;
            if (!NextLevel(ramp, axis, r, ang, cur, b, out float y)) break;
            cur = y;
            down.Add(At(axis, r, ang, y));
        }
        down.Reverse();   // 아래 → 위
        return GiantRampLinks.Simplify(down, 0.4f);
    }

    private static Vector3 At(Vector3 axis, float r, float deg, float y) =>
        new Vector3(axis.x + Mathf.Cos(deg * Mathf.Deg2Rad) * r, y, axis.z + Mathf.Sin(deg * Mathf.Deg2Rad) * r);

    // 이 자리 바로 앞 높이(cur)보다 같거나 조금 낮은 윗면(가장 가까운 것)
    private static bool NextLevel(Collider ramp, Vector3 axis, float r, float deg, float cur, Bounds b, out float y)
    {
        y = 0f; float best = float.MaxValue; bool found = false;
        foreach (float ly in Levels(ramp, At(axis, r, deg, b.max.y + 1f), b.min.y - 1f))
        {
            float drop = cur - ly;
            if (drop < -0.05f || drop > MaxDropPerStep) continue;
            if (drop < best) { best = drop; y = ly; found = true; }
        }
        return found;
    }

    // 위에서 아래로 쏘아 이 기둥 위치의 모든 윗면 높이(겹친 바퀴마다 하나)
    public static List<float> Levels(Collider c, Vector3 top, float bottomY)
    {
        var ys = new List<float>();
        Vector3 o = top;
        for (int i = 0; i < 20 && o.y > bottomY; i++)
        {
            if (!c.Raycast(new Ray(o, Vector3.down), out RaycastHit hit, o.y - bottomY)) break;
            if (hit.normal.y > 0.5f) ys.Add(hit.point.y);
            o = hit.point + Vector3.down * 0.4f;
        }
        return ys;
    }

    // 길이 있는 반지름 띠(안쪽·바깥쪽)
    private static bool Band(Collider c, Vector3 axis, out float rIn, out float rOut)
    {
        rIn = float.MaxValue; rOut = 0f;
        Bounds b = c.bounds;
        for (float r = 0.5f; r < b.extents.x + 1f; r += 0.5f)
        {
            int hits = 0;
            for (float a = 0f; a < 360f; a += 30f)
                if (Levels(c, At(axis, r, a, b.max.y + 1f), b.min.y - 1f).Count > 0) hits++;
            if (hits >= 10) { rIn = Mathf.Min(rIn, r); rOut = Mathf.Max(rOut, r); }
        }
        return rOut > rIn;
    }
}
