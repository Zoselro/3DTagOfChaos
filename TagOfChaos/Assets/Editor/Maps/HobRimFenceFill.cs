using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Request1009Plan.md §107 — 하늘 빵집 섬 둘레 왕관 울타리 빈자리 채우기. 맵 빌더는 탈출구·나선 경사로 입구 양옆을 실제 통로보다 3~4 m 넓게 비웠다
// (큰 섬 8곳, 각 15 m — 보이지 않는 벽만 있거나 경사로 옆은 벽도 없이 1 m가 뚫려 있었다). 끊긴 자리마다 양쪽 끝에서 같은 간격(2.15 m)으로
// 통로(탈출구 기둥·바닥판, 경사로)에 닿기 직전까지 울타리를 이어 세우고, 새 울타리마다 충돌 상자를 붙인다. 다시 돌려도 같음(예전 채움은 지운다).
public static class HobRimFenceFill
{
    // 채운 울타리 이름: 원래 울타리와 같은 종류 이름(DestructibleCatalog.KindName → "HOB_CrownFence_2m")이 되게 " (9001)"부터 — 거대 괴물이 부수면 같은 조각 모델로 부서진다.
    public const string FenceKind = "HOB_CrownFence_2m";
    public const int FillNumberBase = 9001;
    public static bool IsFill(string name) => System.Text.RegularExpressions.Regex.IsMatch(name, @"^HOB_CrownFence_2m \(9\d{3}\)$");
    public const string WallName = "COL_FenceFill";   // 채운 울타리의 벽 — 울타리 옆(같은 묶음)에 따로 둔다: 울타리가 부서져도 벽은 남아 떨어지는 틈이 다시 생기지 않는다
    public const string SealName = "COL_RimSeal";   // 보이지 않는 벽 이음매·경사로 꼭대기 옆 틈(쿠키가 빠져 떨어지던 0.8~1.1 m)을 막는 상자
    public const float Spacing = 2.15f;        // 빌더의 큰 섬 간격(하늘 섬 2.1 m와 거의 같다)
    public const float GapToFill = 3.2f;       // 이웃 울타리 사이가 이보다 넓으면 빈자리
    public const float PassageBand = 2.5f;     // 울타리 선 안팎 이 거리 안에 경사로·탈출구 바닥이 있으면 통로
    public const float Clearance = 0.3f;       // 기둥·소품과 띄울 거리
    public const float WalkableAbove = 2.2f;   // 울타리 바닥 위 이 높이 안의 통로 면만 통로로 본다
    private static readonly Vector3 FenceSize = new Vector3(Spacing, 3f, 0.6f);   // 충돌 상자(빌더의 COL_Rim과 같은 높이·두께)

    [MenuItem("Tools/Maps/§107 HOB Rim Fence Fill")]
    public static void Menu() => Debug.Log(Apply(SceneManager.GetActiveScene()));

    public static string Apply(Scene scene)
    {
        if (!scene.name.Contains("HeavenOfBakery")) return "[HobRimFenceFill] open HeavenOfBakery first";
        List<Transform> all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToList();
        foreach (Transform t in all.Where(t => t != null && (IsFill(t.name) || t.name == WallName || t.name == SealName || t.name == "HOB_CrownFence_2m_Fill")).ToList()) if (t != null) Object.DestroyImmediate(t.gameObject);
        fillCount = 0;
        all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToList();
        Physics.SyncTransforms();

        doorways = ExitDoorways(all);
        var report = new List<string>();
        foreach (Transform group in all)
        {
            bool main = group.name == "Rim" && group.parent != null && group.parent.name == "Map";
            bool sub = group.name == "RimFence" && group.parent != null && group.parent.name.StartsWith("SubSlot_");
            if (!main && !sub) continue;
            Vector3 center = main ? Vector3.zero : group.parent.position;
            int added = FillGroup(group, center, out int gaps);
            Physics.SyncTransforms();
            int seals = SealHoles(group, center, main ? 76f : 62f, main ? 90f : 74f, main ? FenceRadiusMain : SubFenceRadius);
            report.Add($"{(main ? "MainRim" : group.parent.name)} +{added} fence(s) in {gaps} gap(s), {seals} hole(s) sealed");
        }
        EditorSceneManager.MarkSceneDirty(scene);
        return "[HobRimFenceFill] " + string.Join(", ", report);
    }

    // 탈출구 문길: 문(큰 섬 안쪽 r 77 m)에서 가장자리 쪽으로 곧게 난 길 — 탈출구 방향 ± (두 기둥 사이 거리의 반 + 여유).
    // 문 뒤 보이지 않는 벽(COL_PadL·R·Back) 자리는 울타리를 세워도 된다(겉으로는 비어 보였다). 이 길에만 세우지 않는다.
    private static List<(float deg, float half)> doorways = new List<(float, float)>();
    public const float DoorwayMargin = 0.3f;

    private static List<(float deg, float half)> ExitDoorways(List<Transform> all)
    {
        var list = new List<(float, float)>();
        foreach (Transform exit in all.Where(t => t.parent != null && t.parent.name == "Exits" && t.name.StartsWith("Exit_")))
        {
            Collider[] posts = exit.GetComponentsInChildren<Collider>(true).Where(c => c.name.StartsWith("COL_Post")).ToArray();
            float half = posts.Length >= 2 ? Flat(posts[0].bounds.center - posts[1].bounds.center).magnitude * 0.5f : 3f;
            list.Add((Deg(exit.position), half + DoorwayMargin));
        }
        return list;
    }

    // 울타리 한 칸(가운데 deg, 반 길이 Spacing/2)이 문길과 겹치는가(순수 계산 — 시험).
    public static bool InDoorway(float deg, float r, float doorDeg, float halfMeters) =>
        Mathf.Abs(Mathf.DeltaAngle(deg, doorDeg)) * Mathf.Deg2Rad * r < halfMeters + Spacing * 0.5f;

    private static float Deg(Vector3 p) => Mathf.Atan2(p.z, p.x) * Mathf.Rad2Deg;

    private static int fillCount;

    private static int FillGroup(Transform group, Vector3 center, out int gaps)
    {
        var fences = new List<(float deg, Transform t)>();
        foreach (Transform ch in group)
            if (ch.name.StartsWith("HOB_CrownFence_2m")) { Vector3 d = ch.position - center; fences.Add((Mathf.Atan2(d.z, d.x) * Mathf.Rad2Deg, ch)); }
        gaps = 0;
        if (fences.Count < 3) return 0;
        fences.Sort((a, b) => a.deg.CompareTo(b.deg));
        float r = fences.Average(f => Flat(f.t.position - center).magnitude);
        float step = Spacing / r * Mathf.Rad2Deg;
        int added = 0;
        for (int i = 0; i < fences.Count; i++)
        {
            (float a, Transform ta) = fences[i];
            (float b, Transform tb) = fences[(i + 1) % fences.Count];
            float span = Mathf.DeltaAngle(a, b); if (span < 0f) span += 360f;
            if (span * Mathf.Deg2Rad * r < GapToFill) continue;
            gaps++;
            int slots = Mathf.FloorToInt(span / step + 0.25f) - 1;   // 끝 울타리 사이에 들어갈 수 있는 자리
            if (slots <= 0) continue;
            float pitch = span / (slots + 1);
            var free = new bool[slots];
            for (int k = 0; k < slots; k++) free[k] = Free(center, r, a + pitch * (k + 1), ta.position.y, tb.position.y, (k + 1f) / (slots + 1f));
            // 양 끝에서 안쪽으로, 막힌 자리(통로)를 만나면 그쪽은 멈춘다 — 통로 너머로 건너뛰지 않는다
            int left = 0; while (left < slots && free[left]) left++;
            int right = slots - 1; while (right >= left && free[right]) right--;
            for (int k = 0; k < slots; k++)
                if (k < left || k > right) { Place(group, center, r, a + pitch * (k + 1), Mathf.Lerp(ta.position.y, tb.position.y, (k + 1f) / (slots + 1f)), ta); added++; }
        }
        return added;
    }

    // 이 각도에 울타리를 세워도 되는가: 기둥·소품과 겹치지 않고, 울타리 선 안팎 PassageBand 안 발밑에 경사로·탈출구 바닥이 없다.
    private static bool Free(Vector3 center, float r, float deg, float yA, float yB, float t)
    {
        if (center == Vector3.zero && doorways.Any(d => InDoorway(deg, r, d.deg, d.half))) return false;
        Vector3 dir = Polar(deg), tangent = new Vector3(-dir.z, 0f, dir.x);
        float y = Mathf.Lerp(yA, yB, t);
        Vector3 p = center + dir * r + Vector3.up * (y - center.y);
        p.y = y;
        foreach (float along in new[] { -Spacing * 0.5f, 0f, Spacing * 0.5f })
            for (float radial = -PassageBand; radial <= PassageBand + 0.01f; radial += 0.5f)
            {
                Vector3 q = p + tangent * along + dir * radial;
                foreach (RaycastHit hit in Physics.RaycastAll(q + Vector3.up * 12f, Vector3.down, 18f, ~(GameLayers.ItemSurfaceMask | GameLayers.ItemOnlyMask), QueryTriggerInteraction.Ignore))
                    if (IsPassage(hit.collider) && hit.point.y < y + WalkableAbove) return false;   // 울타리 높이에서 걸을 수 있는 통로만(머리 위로 지나가는 경사로 다리는 아님)
            }
        var half = new Vector3(Spacing * 0.5f + Clearance, 0.8f, 0.3f + Clearance);
        foreach (Collider c in Physics.OverlapBox(p + Vector3.up * 1.1f, half, Quaternion.LookRotation(dir), ~(GameLayers.ItemSurfaceMask | GameLayers.ItemOnlyMask), QueryTriggerInteraction.Ignore))
            if (!IsGroundOrWall(c)) return false;
        return true;
    }

    private static string PathOf(Transform t)
    {
        var parts = new List<string>();
        for (Transform x = t; x != null; x = x.parent) parts.Insert(0, x.name);
        return "/" + string.Join("/", parts);
    }

    // 통로(발밑 검사): 나선 경사로(모델·잘라 낸 꼭대기 판). 탈출구는 기둥·상인방·문이 겹침 검사로 막는다(바닥판은 문 받침일 뿐 길이 아니다).
    public static bool IsPassage(Collider c) { string p = PathOf(c.transform); return p.Contains("/Ramps/") || p.Contains("Ramp_"); }

    // 겹쳐도 되는 것: 섬 바닥·광장·하늘 섬 고원, 이미 있는 보이지 않는 벽(Colliders·COL_Rim), 다른 울타리
    public static bool IsGroundOrWall(Collider c)
    {
        string p = PathOf(c.transform);
        return p.Contains("/HOB_Island") || p.Contains("/HOB_RoundPlaza") || p.Contains("/Plateau_") || p.Contains("/Rim/Colliders") || c.name.StartsWith("COL_Rim") || c.name.StartsWith("COL_Fence") || c.name.StartsWith("COL_Pad") || c.name == WallName || c.name == SealName
            || p.Contains("HOB_CrownFence_2m");
    }

    private static void Place(Transform group, Vector3 center, float r, float deg, float y, Transform like)
    {
        Vector3 dir = Polar(deg);
        Vector3 p = center + dir * r; p.y = y;
        GameObject go = HeavenOfBakeryMapBuilder.Put(FenceKind, group, p, Quaternion.LookRotation(dir), false);
        if (go == null) return;
        go.name = $"{FenceKind} ({FillNumberBase + fillCount++})";
        go.transform.localScale = like.localScale;
        GameObjectUtility.SetStaticEditorFlags(go, GameObjectUtility.GetStaticEditorFlags(like.gameObject));
        var wall = new GameObject(WallName);
        wall.transform.SetParent(group, false);
        wall.transform.SetPositionAndRotation(p + Vector3.up * (FenceSize.y * 0.5f), Quaternion.LookRotation(dir));
        Vector3 s = wall.transform.lossyScale;
        wall.AddComponent<BoxCollider>().size = new Vector3(FenceSize.x / Mathf.Max(1e-3f, s.x), FenceSize.y / Mathf.Max(1e-3f, s.y), FenceSize.z / Mathf.Max(1e-3f, s.z));
    }

    public const float FenceRadiusMain = 81.4f, SubFenceRadius = 67.7f;   // 막는 상자를 세울 반지름(울타리 선·COL_Rim과 같은 줄)
    public const float ScanStep = 0.1f;

    // 섬 안쪽(rIn)에서 바깥(rOut)으로 쿠키 크기 캡슐을 밀어 아무것에도 막히지 않고 바깥에 바닥도 없는 각도(= 떨어지는 틈)를 찾아 상자로 막는다.
    private static int SealHoles(Transform group, Vector3 center, float rIn, float rOut, float sealR)
    {
        List<(float from, float to, float floorY)> holes = ScanHoles(center, rIn, rOut);
        foreach ((float from, float to, float floorY) in holes)
        {
            float mid = (from + to) * 0.5f;
            float arc = (to - from + ScanStep) * Mathf.Deg2Rad * sealR + 1.0f;   // 양쪽 0.5 m 더
            Vector3 dir = Polar(mid);
            var go = new GameObject(SealName);
            go.transform.SetParent(group, false);
            go.transform.SetPositionAndRotation(new Vector3(center.x, floorY, center.z) + dir * sealR + Vector3.up * 1.5f, Quaternion.LookRotation(dir));
            Vector3 sc = go.transform.lossyScale;
            go.AddComponent<BoxCollider>().size = new Vector3(arc / Mathf.Max(1e-3f, sc.x), 3f / Mathf.Max(1e-3f, sc.y), 0.6f / Mathf.Max(1e-3f, sc.z));
        }
        return holes.Count;
    }

    // 떨어지는 틈(순서대로 이어진 각도 구간, 그 자리 바닥 높이). 시험에서도 쓴다.
    public static List<(float from, float to, float floorY)> ScanHoles(Vector3 center, float rIn, float rOut)
    {
        int mask = ~(GameLayers.ItemSurfaceMask | GameLayers.ItemOnlyMask);
        var holes = new List<(float, float, float)>();
        float start = float.NaN, last = 0f, y = 0f;
        for (float a = 0f; a < 360f; a += ScanStep)
        {
            Vector3 d = Polar(a);
            bool hole = false;
            if (Physics.Raycast(center + d * rIn + Vector3.up * 5f, Vector3.down, out RaycastHit g, 12f, mask, QueryTriggerInteraction.Ignore))
            {
                bool blocked = Physics.CapsuleCast(g.point + Vector3.up * 0.45f, g.point + Vector3.up * 1.4f, 0.4f, d, rOut - rIn, mask, QueryTriggerInteraction.Ignore);
                bool floorOutside = Physics.Raycast(new Vector3(center.x, g.point.y, center.z) + d * rOut + Vector3.up * 5f, Vector3.down, 12f, mask, QueryTriggerInteraction.Ignore);
                hole = !blocked && !floorOutside;
                if (hole && float.IsNaN(start)) y = g.point.y;
            }
            if (hole) { if (float.IsNaN(start)) start = a; last = a; }
            else if (!float.IsNaN(start)) { holes.Add((start, last, y)); start = float.NaN; }
        }
        if (!float.IsNaN(start)) holes.Add((start, last, y));
        return holes;
    }

    private static Vector3 Polar(float deg) => new Vector3(Mathf.Cos(deg * Mathf.Deg2Rad), 0f, Mathf.Sin(deg * Mathf.Deg2Rad));
    private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
}
