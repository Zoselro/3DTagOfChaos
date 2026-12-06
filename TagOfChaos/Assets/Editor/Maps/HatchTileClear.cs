using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// 술래 해치(MonsterCloset Kind.Hatch) 자리의 바닥 타일 비우기(Request1202Plan.md §5 Request1206). 타일·이끼·바닥 판이 해치 판(바닥 + 3 cm)과
// 문짝(바닥 + 15 cm) 사이·위로 3~28 mm에 깔려 z-fighting·뚫고 나옴이 보였다(빵집 섬 타일 48.13~48.19, 사탕숲 CF_Tile_Moss 등).
// 씬의 해치 위치를 읽어(Q1~Q4 자리는 P90MapSetup, Q5는 FifthBuildingTool이 놓는다) 그 칸 안의 납작한 바닥 메시 삼각형을 지운 사본으로 바꾼다.
//  - 납작한 것만(경계 높이 MaxCoverHeight 이하, 해치 바닥 높이 ±) — 땅 몸체·건물·소품은 건드리지 않는다.
//  - 해치 틀(둥근 판) 밖으로 조금이라도 나간 삼각형은 남긴다(구멍이 해치 밖으로 보이지 않게) — 세 꼭짓점이 모두 틀 반지름 + Margin(2 cm) 안일 때만 지운다.
//    (처음에는 사각 범위 + 0.6 m까지 지워 틀 밖·네 모서리에 구멍이 보였다 — 에디터 단계 캡처에서 고침.)
//  - 늘 원본 메시(이름에서 _HatchCut_… 를 뗀 에셋)에서 다시 자른다 — 규칙이 바뀌어도 다시 돌리면 맞춰진다.
//  - 땅 몸체(경계 가로·세로가 MaxCoverSpan 넘는 큰 바닥, 예: HOB_SubGround)는 건드리지 않는다.
//  - 지운 사본은 GeneratedRoot/<씬>/<이름>_<경로 해시>.asset(이미 있으면 내용만 덮어씀). 다시 돌려도 더 지울 것이 없으면 그대로.
public static class HatchTileClear
{
    public const string GeneratedRoot = "Assets/09. Environment/Escape/Generated/HatchTileCut";
    public const float Margin = 0.02f, MaxCoverHeight = 0.5f, MaxCoverSpan = 100f, Below = 0.1f, Above = 0.35f;
    public static readonly string[] Maps = { "CandyForest", "ChocolateFactory", "CursedCandyCarnival", "GingerbreadVillage", "HeavenOfBakery" };

    [MenuItem("Tools/TagOfChaos/Maps/Clear Floor Tiles Under Monster Hatches (All Maps)")]
    public static void Menu() => Debug.Log(ApplyAll());

    public static string ApplyAll()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "[HatchTileClear] stop Play Mode first";
        var report = new List<string>();
        foreach (string map in Maps)
        {
            Scene scene = EditorSceneManager.OpenScene($"Assets/Scenes/Maps/{map}.unity", OpenSceneMode.Single);
            report.Add($"{map} {Apply(scene)}");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        AssetDatabase.SaveAssets();
        return "[HatchTileClear] " + string.Join(" | ", report);
    }

    // 해치 자리(벽장 뿌리 로컬 XZ): 해치 틀 메시 꼭짓점 범위
    public readonly struct Spot
    {
        public readonly Transform Closet; public readonly Rect Area; public readonly Vector2 Centre; public readonly float Radius;
        public Spot(Transform closet, Rect area, Vector2 centre, float radius) { Closet = closet; Area = area; Centre = centre; Radius = radius; }
        public float GroundY => Closet.position.y;
    }

    public static List<Spot> Spots(Scene scene)
    {
        var spots = new List<Spot>();
        foreach (MonsterCloset c in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MonsterCloset>(true)))
        {
            if (c.Type != MonsterCloset.Kind.Hatch) continue;
            MeshFilter frame = c.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(f => f.name == "SK_MonsterHatch" && f.sharedMesh != null);
            if (frame == null) continue;
            Matrix4x4 m = c.transform.worldToLocalMatrix * frame.transform.localToWorldMatrix;
            float x0 = float.MaxValue, x1 = float.MinValue, z0 = float.MaxValue, z1 = float.MinValue;
            foreach (Vector3 v in frame.sharedMesh.vertices)
            {
                Vector3 p = m.MultiplyPoint3x4(v);
                x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x); z0 = Mathf.Min(z0, p.z); z1 = Mathf.Max(z1, p.z);
            }
            var centre = new Vector2((x0 + x1) / 2f, (z0 + z1) / 2f);
            float radius = 0f;
            foreach (Vector3 v in frame.sharedMesh.vertices)
            {
                Vector3 p = m.MultiplyPoint3x4(v);
                radius = Mathf.Max(radius, Vector2.Distance(new Vector2(p.x, p.z), centre));
            }
            spots.Add(new Spot(c.transform, Rect.MinMaxRect(x0, z0, x1, z1), centre, radius));
        }
        return spots;
    }

    // 지울 삼각형인지(순수 계산 — 시험). 셋 다 벽장 뿌리 로컬 XZ. centre·radius = 해치 틀(둥근 판)의 가운데·바깥 반지름.
    public static bool ShouldCut(Vector2 a, Vector2 b, Vector2 c, Vector2 centre, float radius)
    {
        float r = radius + Margin;
        return (a - centre).sqrMagnitude <= r * r && (b - centre).sqrMagnitude <= r * r && (c - centre).sqrMagnitude <= r * r;
    }

    private static Rect Grow(Rect r, float d) => Rect.MinMaxRect(r.xMin - d, r.yMin - d, r.xMax + d, r.yMax + d);

    // 해치 자리에 걸친 납작한 바닥 렌더러(벽장 자신 제외)
    public static IEnumerable<MeshFilter> Candidates(Scene scene, Spot spot)
    {
        Bounds zone = WorldZone(spot);
        foreach (MeshRenderer r in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MeshRenderer>(true)))
        {
            if (!r.enabled || !r.gameObject.activeInHierarchy || r.transform.IsChildOf(spot.Closet)) continue;
            if (r.GetComponentInParent<MonsterCloset>() != null) continue;
            Bounds b = r.bounds;
            if (b.size.y > MaxCoverHeight || b.size.x > MaxCoverSpan || b.size.z > MaxCoverSpan || !b.Intersects(zone)) continue;
            var f = r.GetComponent<MeshFilter>();
            if (f != null && f.sharedMesh != null) yield return f;
        }
    }

    private static Bounds WorldZone(Spot s)
    {
        Rect a = Grow(s.Area, Margin);
        var b = new Bounds(s.Closet.TransformPoint(new Vector3(a.center.x, 0f, a.center.y)), Vector3.zero);
        foreach (Vector2 c in new[] { new Vector2(a.xMin, a.yMin), new Vector2(a.xMax, a.yMin), new Vector2(a.xMin, a.yMax), new Vector2(a.xMax, a.yMax) })
            b.Encapsulate(s.Closet.TransformPoint(new Vector3(c.x, 0f, c.y)));
        b.min = new Vector3(b.min.x, s.GroundY - Below, b.min.z);
        b.max = new Vector3(b.max.x, s.GroundY + Above, b.max.z);
        return b;
    }

    // 씬 하나: 지운 삼각형 수
    public static int Apply(Scene scene)
    {
        List<Spot> spots = Spots(scene);
        var targets = new Dictionary<MeshFilter, List<Spot>>();
        foreach (Spot s in spots)
            foreach (MeshFilter f in Candidates(scene, s))
            {
                if (!targets.TryGetValue(f, out List<Spot> list)) targets[f] = list = new List<Spot>();
                list.Add(s);
            }
        int removed = 0;
        foreach (var kv in targets)
        {
            Mesh original = Original(kv.Key.sharedMesh);
            Mesh cut = Cut(kv.Key, original, kv.Value, out int n);
            if (cut == null)
            {
                if (kv.Key.sharedMesh != original) { kv.Key.sharedMesh = original; EditorUtility.SetDirty(kv.Key); }
                continue;
            }
            if (IsEmpty(cut))
            {
                // 통째로 해치 안에 든 조각(빵집 체크 타일 등): 빈 메시는 충돌 메시가 될 수 없어(MeshCollider 오류) 사본 대신 렌더러를 끈다
                Object.DestroyImmediate(cut);
                kv.Key.sharedMesh = original;
                var renderer = kv.Key.GetComponent<MeshRenderer>();
                if (renderer != null) { renderer.enabled = false; EditorUtility.SetDirty(renderer); }
                EditorUtility.SetDirty(kv.Key);
                removed += n;
                continue;
            }
            string folder = $"{GeneratedRoot}/{scene.name}";
            kv.Key.sharedMesh = MeshEditKit.Save(cut, $"{folder}/{cut.name}.asset");
            EditorUtility.SetDirty(kv.Key);
            removed += n;
        }
        return removed;
    }

    public static bool IsEmpty(Mesh m)
    {
        for (int sub = 0; sub < m.subMeshCount; sub++) if (m.GetIndexCount(sub) > 0) return false;
        return true;
    }

    // 남은 지울 삼각형 수(시험 — 0이어야 한다)
    public static int Remaining(Scene scene)
    {
        int left = 0;
        foreach (Spot s in Spots(scene))
            foreach (MeshFilter f in Candidates(scene, s))
                left += Count(f, new List<Spot> { s });
        return left;
    }

    private static int Count(MeshFilter f, List<Spot> spots)
    {
        Mesh cut = Cut(f, f.sharedMesh, spots, out int n);
        if (cut != null) Object.DestroyImmediate(cut);
        return n;
    }

    // 잘라 낸 사본이면 원본 메시 에셋(이름 = _HatchCut 앞부분)을 찾아 돌려준다. 못 찾으면 지금 메시.
    public static Mesh Original(Mesh mesh)
    {
        if (mesh == null) return null;
        int at = mesh.name.LastIndexOf("_HatchCut");
        if (at < 0) return mesh;
        string baseName = mesh.name.Substring(0, at);
        foreach (string guid in AssetDatabase.FindAssets(baseName + " t:Mesh"))
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(guid)))
                if (o is Mesh m && m.name == baseName) return m;
        Debug.LogWarning($"[HatchTileClear] original mesh '{baseName}' not found — cutting the copy");
        return mesh;
    }

    private static Mesh Cut(MeshFilter f, Mesh source, List<Spot> spots, out int removed)
    {
        removed = 0;
        var edit = new MeshEdit(source);
        var toLocal = spots.Select(s => s.Closet.worldToLocalMatrix * f.transform.localToWorldMatrix).ToArray();
        for (int sub = 0; sub < edit.SubMeshCount; sub++)
        {
            List<int> tris = edit.Triangles(sub);
            var keep = new List<int>(tris.Count);
            for (int i = 0; i < tris.Count; i += 3)
            {
                bool cut = false;
                for (int k = 0; k < spots.Count && !cut; k++)
                {
                    Vector3 a = toLocal[k].MultiplyPoint3x4(edit.Position(tris[i])), b = toLocal[k].MultiplyPoint3x4(edit.Position(tris[i + 1])), c = toLocal[k].MultiplyPoint3x4(edit.Position(tris[i + 2]));
                    float y = (a.y + b.y + c.y) / 3f;
                    if (y < -Below || y > Above) continue;
                    cut = ShouldCut(new Vector2(a.x, a.z), new Vector2(b.x, b.z), new Vector2(c.x, c.z), spots[k].Centre, spots[k].Radius);
                }
                if (cut) { removed++; continue; }
                keep.Add(tris[i]); keep.Add(tris[i + 1]); keep.Add(tris[i + 2]);
            }
            tris.Clear(); tris.AddRange(keep);
        }
        if (removed == 0) return null;
        string baseName = source.name;
        int hash = baseName.LastIndexOf("_HatchCut");
        if (hash >= 0) baseName = baseName.Substring(0, hash);
        return edit.ToMesh(baseName + "_HatchCut_" + MeshEditKit.StableName(f.transform).Split('_').Last());
    }
}
