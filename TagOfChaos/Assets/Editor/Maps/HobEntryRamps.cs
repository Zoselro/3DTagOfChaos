using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// 천상의 빵집 재료 건물 바깥 → 안 계단에서 몸이 묻혀 보임(Request1009Plan.md §103 추가 — 사용자 보고).
// 원인(실측): 건물 충돌 메시(COL_*_Room)의 입구 경사가 보이는 계단보다 훨씬 완만·길다 — 아몬드 공장은 계단이 3.5 m 안에 0.65 → 2.14 m 오르는데
// 충돌 경사는 10 m에 걸쳐 0.11 → 2.07 m라, 계단 위에서 발이 최대 1.35 m 계단 속에 있었다(초콜릿 공장도 약 1 m).
// 고침: 보이는 계단의 턱 앞 모서리 점들로 선을 맞춰, 그 위를 걷는 보이지 않는 경사판(COL_EntryRamp)을 건물 안에 둔다
// (건물이 부서지면 함께 꺼진다). 입구 방향·폭·높이는 건물마다 메시에서 잰다(여러 번 돌려도 같은 결과).
public static class HobEntryRamps
{
    public const string RampName = "COL_EntryRamp";
    public const float Thickness = 1.0f, StepJump = 0.12f, Sample = 0.25f;

    public struct Profile { public float D; public float Vis; public float Phys; }

    [MenuItem("Tools/TagOfChaos/Maps/Heaven Of Bakery/§103 Entry Stair Ramps")]
    public static void Menu() => Debug.Log(Apply());

    public static string Apply()
    {
        var report = new List<string>();
        foreach (QuadrantBuilding q in Object.FindObjectsByType<QuadrantBuilding>(FindObjectsInactive.Include, FindObjectsSortMode.None).OrderBy(x => x.name))
        {
            if (q.gameObject.scene.name != "HeavenOfBakery") continue;   // 다섯 재료 건물 모두 재어 본다(묻히지 않으면 경사판을 두지 않는다)
            string r = ApplyOne(q);
            report.Add($"{q.name}: {r}, buried after {BuriedAfter(q):F2} m");
        }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        return "[HobEntryRamps] " + string.Join(" | ", report);
    }

    private static string ApplyOne(QuadrantBuilding q)
    {
        Transform old = q.transform.Find(RampName);
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var temp = VisualColliders(q);
        try
        {
            float ground = q.transform.position.y;
            // 입구 찾기: 네 방향 × 옆으로 −14~14 m(0.5 m 간격) 줄마다 계단 맞추기 → "계단 3턱 이상, 길이 2~8 m, 15~40°, 발이 0.25 m 넘게 묻힘"인 줄.
            // 같은 방향에서 계단 시작이 비슷한(±0.75 m) 이웃 줄을 한 계단으로 묶어 폭·가운데를 정하고, 가장 넓은 묶음을 고른다.
            Candidate pick = null; int pickCount = 0; float pickLat0 = 0f, pickLat1 = 0f;
            foreach (Vector3 axis in new[] { q.transform.forward, -q.transform.forward, q.transform.right, -q.transform.right })
            {
                Vector3 dir = new Vector3(axis.x, 0f, axis.z).normalized, sideAxis = Vector3.Cross(Vector3.up, dir);
                var row = new List<Candidate>();
                for (float lat = -14f; lat <= 14f; lat += 0.5f)
                    row.Add(Evaluate(Measure(q.transform.position, dir, sideAxis * lat, ground, temp), dir, lat));
                for (int i = 0; i < row.Count; i++)
                {
                    if (row[i] == null) continue;
                    int j = i;
                    while (j + 1 < row.Count && SameStair(row[j + 1], row[i])) j++;
                    int count = j - i + 1;
                    if (count > pickCount) { pickCount = count; pick = row[(i + j) / 2]; pickLat0 = row[i].Lat; pickLat1 = row[j].Lat; }
                    i = j;
                }
            }
            if (pick == null || pickCount < 3) return "no buried entrance stairs (OK)";
            Vector3 bestDir = pick.Dir, bestOff = Vector3.Cross(Vector3.up, pick.Dir) * ((pickLat0 + pickLat1) / 2f);
            float dStart = pick.DStart, dTop = pick.DTop, top = pick.Top; int steps = pick.Steps;
            List<Profile> best = pick.Profile;
            Vector3 side = Vector3.Cross(Vector3.up, bestDir);
            float width = (pickLat1 - pickLat0) + 0.5f;   // 묶인 줄들의 폭(0.5 m 간격)
            Vector3 low = q.transform.position + bestOff + bestDir * (dStart + 0.3f); low.y = ground - 0.05f;
            Vector3 high = q.transform.position + bestOff + bestDir * dTop; high.y = ground + top;
            // 꼭대기에서 안쪽으로 짧은 평판(층계참 위로 이어지게)
            Plate(q.transform, low, high, width, RampName);
            float landing = LandingLength(best, dTop, top);
            Plate(q.transform.Find(RampName), high, high - bestDir * landing, width, RampName + "_Top", world: true);
            return $"steps {steps}, run {dStart - dTop:F1} m, rise {top:F2} m ({Mathf.Atan2(top, dStart - dTop) * Mathf.Rad2Deg:F0}°), width {width:F1} m, buried before {pick.Buried:F2} m, lanes {pickCount}, landing {landing:F1} m";
        }
        finally { foreach (Collider c in temp) if (c != null) Object.DestroyImmediate(c.gameObject); }
    }

    public sealed class Candidate
    {
        public Vector3 Dir; public float Lat, DStart, DTop, Top, Buried; public int Steps; public List<Profile> Profile;
    }

    // 같은 계단의 이웃 줄: 턱 수·꼭대기 높이·시작이 같다(계단 옆 받침 블록은 턱 수·높이가 달라 빠진다)
    public static bool SameStair(Candidate a, Candidate b) =>
        a != null && b != null && a.Steps == b.Steps && Mathf.Abs(a.Top - b.Top) < 0.3f && Mathf.Abs(a.DStart - b.DStart) < 0.75f;

    // 경사판을 놓은 뒤 확인(시험·보고용): 경사판 가운데 줄·양 끝(폭 −0.4 m)을 따라 보이는 계단 높이 − 걷는 면 높이의 최대값(묻힘)
    public static float BuriedAfter(QuadrantBuilding q)
    {
        Transform ramp = q.transform.Find(RampName);
        if (ramp == null) return 0f;
        var box = ramp.GetComponent<BoxCollider>();
        var temp = VisualColliders(q);
        try
        {
            var set = new HashSet<Collider>(temp);
            float worst = 0f, ground = q.transform.position.y;
            foreach (float w in new[] { -0.5f, 0f, 0.5f })
            {
                float walk = ground;
                for (float u = -0.5f; u <= 0.5f; u += 0.05f)   // 낮은 끝 → 높은 끝(걷듯이)
                {
                    Vector3 local = new Vector3(w * (box.size.x - 0.8f), box.size.y / 2f, u * box.size.z);
                    Vector3 p = ramp.TransformPoint(local);
                    if (Heights(p, walk, set, out float vis, out float phys)) { worst = Mathf.Max(worst, vis - phys); walk = phys; }
                }
            }
            return worst;
        }
        finally { foreach (Collider c in temp) if (c != null) Object.DestroyImmediate(c.gameObject); }
    }

    private static List<Collider> VisualColliders(QuadrantBuilding q)
    {
        // 건물 메시 + 건물 둘레(+4 m)의 다른 소품(계단 옆 받침 블록·화분 등 — 계단 메시가 그 밑까지 이어져 있어 폭을 잴 때 빼야 한다)
        var temp = new List<Collider>();
        Bounds area = default; bool any = false;
        foreach (MeshRenderer r in q.GetComponentsInChildren<MeshRenderer>(false)) { if (!any) { area = r.bounds; any = true; } else area.Encapsulate(r.bounds); }
        area.Expand(8f);
        var near = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)
            .Where(r => r.transform.IsChildOf(q.transform) || (area.Intersects(r.bounds) && r.bounds.size.magnitude < 30f && !r.name.StartsWith("Tiles_")));
        foreach (MeshRenderer mr in near)
        {
            MeshFilter mf = mr.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null || mr.name.StartsWith("ESC_Glow")) continue;
            var go = new GameObject("TMP_VIS");
            go.transform.SetParent(mr.transform, false);
            var mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = mf.sharedMesh;
            temp.Add(mc);
        }
        Physics.SyncTransforms();
        return temp;
    }

    // 꼭대기 평판 길이: 층계참에서 안쪽으로, 건물 충돌 바닥이 층계참 높이(−0.08 m)에 닿는 곳까지(+0.3 m) — 충돌 경사가 층계참보다 안쪽까지 낮게 이어져
    // 내려올 때 그 사이 구덩이에 빠지지 않게(아몬드 공장: 층계참 안쪽 1.4 m에서 1 m 낮았다). 최소 1.2 m, 최대 8 m.
    public static float LandingLength(List<Profile> p, float dTop, float top)
    {
        float deepest = dTop;
        foreach (Profile x in p.Where(x => x.D < dTop).OrderByDescending(x => x.D))
        {
            deepest = x.D;
            if (x.Phys >= top - 0.08f) break;
        }
        return Mathf.Clamp(dTop - deepest + 0.3f, 1.2f, 8f);
    }

    public const float MinRun = 2f, MaxRun = 10f, MinSlope = 15f, MaxSlope = 40f, MinBuried = 0.25f;

    // 한 줄이 "묻히는 입구 계단"이면 후보, 아니면 null(순수 계산 — 시험)
    public static Candidate Evaluate(List<Profile> p, Vector3 dir, float lat)
    {
        if (!FitNosing(p, out float ds, out float dt, out float top, out int steps) || steps < 3) return null;
        float run = ds - dt, slope = Mathf.Atan2(top, run) * Mathf.Rad2Deg;
        if (run < MinRun || run > MaxRun || slope < MinSlope || slope > MaxSlope) return null;
        float buried = p.Where(x => x.D <= ds && x.D >= dt).Select(x => x.Vis - x.Phys).DefaultIfEmpty(0f).Max();
        if (buried < MinBuried) return null;
        return new Candidate { Dir = dir, Lat = lat, DStart = ds, DTop = dt, Top = top, Steps = steps, Buried = buried, Profile = p };
    }

    public const float Head = 2.2f;   // 걷는 사람 머리 높이 — 이 위(문틀·차양·천장·2층 바닥)는 보지 않는다

    // 걷듯이 잰다: 직전 걷는 면 + Head에서 아래로 — 걷는 면(phys) = 보이는 메시가 아닌 첫 충돌체, 보이는 발밑(vis) = 그 아래 범위의 가장 높은 보이는 면
    public static bool Heights(Vector3 p, float from, HashSet<Collider> visual, out float vis, out float phys)
    {
        vis = phys = float.MinValue;
        RaycastHit[] hits = Physics.RaycastAll(new Vector3(p.x, from + Head, p.z), Vector3.down, Head + 6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        foreach (RaycastHit h in hits) if (visual.Contains(h.collider)) vis = Mathf.Max(vis, h.point.y); else phys = Mathf.Max(phys, h.point.y);
        return vis > float.MinValue && phys > float.MinValue;
    }

    // 건물 가운데에서 dir 쪽으로 d = 34 → 3 m, 보이는 면(temp)·걷는 면(그 밖의 충돌체) 높이(땅 기준)
    public static List<Profile> Measure(Vector3 origin, Vector3 dir, Vector3 offset, float ground, List<Collider> visual)
    {
        var list = new List<Profile>();
        var set = new HashSet<Collider>(visual);
        float walk = ground;   // 바깥(땅)에서 시작
        for (float d = 34f; d >= 3f; d -= Sample)
        {
            Vector3 p = origin + dir * d + offset;
            if (Heights(p, walk, set, out float vis, out float phys)) { list.Add(new Profile { D = d, Vis = vis - ground, Phys = phys - ground }); walk = phys; }
        }
        return list;
    }

    // 입구다운 정도: 바깥에서 안으로 갈수록 걷는 면이 땅(≤0.3)에서 층계참(≥1.5)까지 끊기지 않고 오르는 구간 길이
    public static float EntryScore(List<Profile> p)
    {
        float bestRun = 0f;
        for (int i = 0; i < p.Count; i++)
        {
            if (p[i].Phys > 0.3f) continue;
            int j = i;
            while (j + 1 < p.Count && p[j + 1].Phys >= p[j].Phys - 0.02f && p[j + 1].Phys - p[j].Phys < 0.5f && Mathf.Abs(p[j + 1].D - p[j].D) < Sample * 1.5f) j++;
            if (p[j].Phys >= 1.5f) bestRun = Mathf.Max(bestRun, p[i].D - p[j].D);
        }
        return bestRun;
    }

    // 보이는 계단: 바깥에서 안으로 보이는 높이가 StepJump 넘게 오를 때마다 그 자리·높이가 턱 앞 모서리. 첫 턱 ~ 마지막 턱(층계참).
    // 턱 앞 모서리 점들(d, 높이)에 직선을 맞춘다(최소제곱) → 그 선이 땅(0)에 닿는 d0와 꼭대기(dTop, top). 경사판 윗면 = 이 선(턱 모서리를 지난다).
    public static bool FitNosing(List<Profile> p, out float dStart, out float dTop, out float top, out int steps)
    {
        // §104 시작 턱 후보를 모두 시도해 턱이 가장 많은 계단을 고른다 — 예전엔 바깥에서 처음 만난 턱(화분 등)에서 시작해
        // 12 m 규칙에 걸려 진짜 계단(밀 공장 입구 턱 4개)을 놓쳤다.
        dStart = dTop = top = 0f; steps = 0;
        bool found = false;
        for (int s0 = 0; s0 < p.Count; s0++)
        {
            if (p[s0].Vis <= 0.15f || p[s0].Vis >= 2.0f) continue;
            if (s0 > 0 && p[s0].Vis - p[s0 - 1].Vis <= StepJump) continue;   // 턱 앞 모서리에서만 시작
            if (!FitFrom(p, s0, out float ds, out float dt, out float tp, out int st)) continue;
            float run = ds - dt, slope = Mathf.Atan2(tp, Mathf.Max(0.01f, run)) * Mathf.Rad2Deg;
            if (run < MinRun || run > MaxRun || slope < MinSlope || slope > MaxSlope) continue;   // 계단다운 맞춤만
            if (st > steps) { steps = st; dStart = ds; dTop = dt; top = tp; found = true; }
        }
        return found;
    }

    private static bool FitFrom(List<Profile> p, int i0, out float dStart, out float dTop, out float top, out int steps)
    {
        dStart = dTop = top = 0f; steps = 0;
        var pts = new List<Vector2> { new Vector2(p[i0].D, p[i0].Vis) };
        float level = p[i0].Vis; dTop = p[i0].D; top = level;
        for (int i = i0 + 1; i < p.Count; i++)
        {
            float jump = p[i].Vis - level;
            if (jump > StepJump && jump < 1.2f) { level = p[i].Vis; dTop = p[i].D; top = level; pts.Add(new Vector2(p[i].D, level)); }
            else if (jump < -0.4f || p[i0].D - p[i].D > 12f) break;   // 계단이 끝났다(층계참 뒤 문·벽)
        }
        steps = pts.Count;
        if (steps < 2) return false;
        float mx = pts.Average(v => v.x), my = pts.Average(v => v.y);
        float sxx = pts.Sum(v => (v.x - mx) * (v.x - mx)), sxy = pts.Sum(v => (v.x - mx) * (v.y - my));
        if (sxx < 1e-4f) return false;
        float b = sxy / sxx, a = my - b * mx;   // 높이 = a + b·d (b < 0: 안쪽일수록 높다)
        if (b > -0.05f) return false;
        dStart = (0f - a) / b;                 // 선이 땅에 닿는 곳
        dTop = (top - a) / b;                  // 선이 층계참 높이에 닿는 곳
        return dStart > dTop;
    }

    private static float Width(Vector3 center, Vector3 side, float ground, List<Collider> visual)
    {
        var set = new HashSet<Collider>(visual);
        float Height(float lat)
        {
            Vector3 p = center + side * lat; float vis = float.MinValue;
            foreach (RaycastHit h in Physics.RaycastAll(new Vector3(p.x, ground + 6f, p.z), Vector3.down, 8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (set.Contains(h.collider) && h.point.y < ground + 3.4f) vis = Mathf.Max(vis, h.point.y - ground);
            return vis;
        }
        float h0 = Height(0f);
        float l = 0f, r = 0f;
        while (l < 8f && Mathf.Abs(Height(-(l + 0.25f)) - h0) < 0.35f) l += 0.25f;
        while (r < 8f && Mathf.Abs(Height(r + 0.25f) - h0) < 0.35f) r += 0.25f;
        return Mathf.Max(1.5f, Mathf.Min(l, r) * 2f - 0.2f);
    }

    // a → b를 윗면 가운데 줄로 하는 보이지 않는 판(두께 Thickness, 아래로). parent 아래 이름 name.
    private static void Plate(Transform parent, Vector3 a, Vector3 b, float width, string name, bool world = true)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, true);
        Vector3 along = (b - a).normalized;
        Vector3 right = Vector3.Cross(Vector3.up, new Vector3(along.x, 0f, along.z)).normalized;
        Quaternion tilt = Quaternion.LookRotation(along, Vector3.Cross(along, right));
        t.SetPositionAndRotation((a + b) / 2f - tilt * Vector3.up * (Thickness / 2f), tilt);
        t.localScale = Vector3.one;
        var box = t.gameObject.AddComponent<BoxCollider>();
        Vector3 s = new Vector3(width, Thickness, (b - a).magnitude);
        Vector3 ls = t.lossyScale;
        box.size = new Vector3(s.x / ls.x, s.y / ls.y, s.z / ls.z);
    }
}
