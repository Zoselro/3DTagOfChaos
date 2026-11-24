using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// 천상의 빵집 상자 자리(Request1009Plan.md §103.4): 1층 큰 섬(딸기잼 공장)은 빼고 2층 섬 4개에 섬마다 PerIsland곳을 고르게.
// 예전에는 큰 섬 15 + 섬마다 8곳이 공장 앞뒤에 몰려 있었다(아몬드 x −213~−161, 밀가루 x 133~215).
// 섬 윗면 후보(2 m 격자) 중 "이미 고른 곳에서 가장 먼 곳"을 차례로 고른다(farthest-point) — 섬 가운데에서 MinR~MaxR,
// 서로 MinSpacing 이상, 건물·경사로·다리 입구·하늘 대포에서 떨어지고, 평평하고(법선 y ≥ 0.95) 상자 크기만큼 비어 있는 곳.
// 상자는 섬(SubMap_*/Chests) 아래라 섬 순서를 섞어도 섬을 따라 움직인다. 이름을 CHEST_Slot_00~ 으로 다시 매기고 EscapeManager에 다시 묶는다.
public static class HobChestSpots
{
    public const int PerIsland = 12;
    public const float MinR = 10f, MaxR = 60f, MinSpacing = 12f, Step = 2f;
    public const float BuildingMargin = 4f, LandingClear = 16f, CannonClear = 7f;   // 경사로 꼭대기 판에서 16 m(섬 안쪽 12 m 넘게 — 입구 앞을 비운다)
    private static readonly string[] Islands = { "SubMap_Almond", "SubMap_Chocolate", "SubMap_Flour", "SubMap_Butter" };

    [MenuItem("Tools/TagOfChaos/Maps/HOB Spread Chests (4 islands)")]
    public static void Menu() => Debug.Log(Apply());

    public static string Apply()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "HeavenOfBakery") return "[HobChestSpots] open HeavenOfBakery first";
        var all = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToList();
        EscapeManager manager = Object.FindFirstObjectByType<EscapeManager>();
        Transform template = all.FirstOrDefault(t => t.name.StartsWith("CHEST_Slot_") && t.GetComponent<MaterialChest>() != null);
        if (manager == null || template == null) return "[HobChestSpots] no manager or chest template";
        var templateCopy = Object.Instantiate(template.gameObject);   // 지우기 전에 복사본
        templateCopy.SetActive(false);

        // 방해물: 건물 경계, 경사로·다리 끝, 하늘 대포
        var blockers = new List<Bounds>();
        foreach (QuadrantBuilding q in Object.FindObjectsByType<QuadrantBuilding>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (TryBounds(q.transform, out Bounds b)) { b.Expand(BuildingMargin * 2f); blockers.Add(b); }
        var points = new List<(Vector3 p, float r)>();
        foreach (Transform t in all)
        {
            if (t.name.StartsWith("SkyCannon")) points.Add((t.position, CannonClear));
            if (t.name.StartsWith("Ramp_") && TryLanding(t, out Vector3 landing)) points.Add((landing, LandingClear));   // 섬에 닿는 꼭대기 판(메시 윗부분 평균)
            if ((t.name.StartsWith("Span_") || t.name.StartsWith("Stairs_")) && TryBounds(t, out Bounds rb))
                foreach (Vector3 end in Ends(rb)) points.Add((end, LandingClear));
        }

        int removed = 0;
        foreach (Transform t in all.Where(t => t != null && t.name.StartsWith("CHEST_Slot_")).ToList())
        {
            Object.DestroyImmediate(t.gameObject);
            removed++;
        }
        Physics.SyncTransforms();

        var report = new List<string>();
        var made = new List<Transform>();
        var rng = new System.Random(103);
        foreach (string name in Islands)
        {
            Transform island = all.FirstOrDefault(t => t != null && t.name == name);
            if (island == null) { report.Add(name + " missing"); continue; }
            Transform group = island.Find("Chests");
            if (group == null) { group = new GameObject("Chests").transform; group.SetParent(island, false); }
            List<Vector3> picks = Pick(island.position, blockers, points, rng);
            foreach (Vector3 p in picks)
            {
                GameObject chest = Object.Instantiate(templateCopy, group);
                chest.SetActive(true);
                Vector3 face = island.position - p; face.y = 0f;
                chest.transform.SetPositionAndRotation(p, face.sqrMagnitude > 0.01f ? Quaternion.LookRotation(face.normalized) : Quaternion.identity);
                made.Add(chest.transform);
            }
            report.Add($"{name.Substring(7)} {picks.Count}");
        }
        Object.DestroyImmediate(templateCopy);

        for (int i = 0; i < made.Count; i++) made[i].name = $"CHEST_Slot_{i:00}";
        var so = new SerializedObject(manager);
        SerializedProperty arr = so.FindProperty("chestAnchors");
        arr.arraySize = made.Count;
        for (int i = 0; i < made.Count; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = made[i];
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);
        return $"[HobChestSpots] removed {removed}, placed {made.Count}: {string.Join(", ", report)}";
    }

    // 섬 윗면 후보 → farthest-point
    public static List<Vector3> Pick(Vector3 center, List<Bounds> blockers, List<(Vector3 p, float r)> points, System.Random rng)
    {
        var cands = new List<Vector3>();
        for (float x = -MaxR; x <= MaxR; x += Step)
            for (float z = -MaxR; z <= MaxR; z += Step)
            {
                float r = new Vector2(x, z).magnitude;
                if (r < MinR || r > MaxR) continue;
                Vector3 top = center + new Vector3(x, 30f, z);
                if (!Physics.Raycast(top, Vector3.down, out RaycastHit hit, 60f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                if (hit.normal.y < 0.95f || Mathf.Abs(hit.point.y - center.y) > 1.2f) continue;   // 섬 윗면(지붕·소품 위가 아님)
                Vector3 p = hit.point;
                if (Physics.CheckBox(p + Vector3.up * 0.75f, new Vector3(0.9f, 0.5f, 0.9f), Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                if (blockers.Any(b => b.Contains(new Vector3(p.x, b.center.y, p.z)))) continue;
                if (points.Any(q => Flat(q.p - p) < q.r)) continue;
                cands.Add(p);
            }
        var picks = new List<Vector3>();
        if (cands.Count == 0) return picks;
        picks.Add(cands[rng.Next(cands.Count)]);
        while (picks.Count < PerIsland)
        {
            Vector3 best = default; float bestD = -1f;
            foreach (Vector3 c in cands)
            {
                float d = picks.Min(p => Flat(p - c));
                if (d > bestD) { bestD = d; best = c; }
            }
            if (bestD < MinSpacing) break;
            picks.Add(best);
        }
        return picks;
    }

    // 경사로 메시의 가장 높은 부분(꼭대기 판) 꼭짓점 평균 = 섬에 닿는 자리
    private static bool TryLanding(Transform ramp, out Vector3 landing)
    {
        landing = default;
        MeshFilter mf = ramp.GetComponentInChildren<MeshFilter>();
        if (mf == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) return false;
        Matrix4x4 m = mf.transform.localToWorldMatrix;
        Vector3[] v = mf.sharedMesh.vertices;
        float maxY = float.MinValue;
        foreach (Vector3 p in v) maxY = Mathf.Max(maxY, m.MultiplyPoint3x4(p).y);
        Vector3 sum = Vector3.zero; int n = 0;
        foreach (Vector3 p in v) { Vector3 w = m.MultiplyPoint3x4(p); if (w.y > maxY - 2.5f) { sum += w; n++; } }
        if (n == 0) return false;
        landing = sum / n;
        return true;
    }

    private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

    private static bool TryBounds(Transform t, out Bounds b)
    {
        b = default;
        var rs = t.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0) return false;
        b = rs[0].bounds;
        foreach (Renderer r in rs) b.Encapsulate(r.bounds);
        return true;
    }

    // 경사로·다리 경계의 긴 축 양 끝(높은 쪽·낮은 쪽 모두)
    private static IEnumerable<Vector3> Ends(Bounds b)
    {
        bool alongX = b.size.x > b.size.z;
        Vector3 c = b.center;
        if (alongX) { yield return new Vector3(b.min.x, b.max.y, c.z); yield return new Vector3(b.max.x, b.max.y, c.z); }
        else { yield return new Vector3(c.x, b.max.y, b.min.z); yield return new Vector3(c.x, b.max.y, b.max.z); }
    }
}
