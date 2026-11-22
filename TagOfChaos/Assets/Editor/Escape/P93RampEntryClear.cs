using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Request1009Plan.md §93-2 하늘 섬 경사로 입구의 걸림돌 치우기.
// 고원 모델(HOB_Plateau_Sky68, 세 섬이 같은 메시를 돌려 쓴다) 가장자리에 붙은 바위·꽃 조각이 경사로가 섬에 닿는 자리를 막았다
// (메시 충돌체라 쿠키·술래·AI가 걸린다). 메시를 복사해, 경사로 입구 둘레의 작은 덩어리(따로 떨어진 메시 조각)만 지운 새 메시를
// 세 고원의 MeshFilter·MeshCollider에 넣는다. 땅 윗면처럼 큰 덩어리는 그대로 둔다. 원본 FBX는 건드리지 않는다.
public static class P93RampEntryClear
{
    public const string MeshPath = "Assets/09. Environment/HeavenOfBakery/HQ/Models/HOB_Plateau_Sky68_RampClear.asset";
    public const float ClearRadius = 8f;     // 경사로 입구 둘레(m)
    public const float MaxPiece = 9f;        // 이보다 큰 덩어리(땅·가장자리 띠)는 지우지 않는다(m, 수평 크기)

    [MenuItem("Tools/TagOfChaos/Maps/Heaven Of Bakery/§93 Clear Ramp Entries")]
    public static void Menu()
    {
        if (EditorApplication.isPlaying) { Debug.LogWarning("[P93RampEntryClear] Stop Play Mode first."); return; }
        Debug.Log(Apply(true));
    }

    public static string Apply(bool save)
    {
        Transform map = GameObject.Find("Map").transform;
        var plateaus = map.Find("Ground/Slots").Cast<Transform>().Where(t => t.name.StartsWith("Plateau_")).Select(t => t.Find("Model")).Where(t => t != null).ToList();
        if (plateaus.Count == 0) return "[P93RampEntryClear] no plateaus";
        var tops = RampTops(map.Find("Ground/Ramps"));
        MeshFilter first = plateaus[0].GetComponent<MeshFilter>();
        Mesh src = first.sharedMesh;
        if (src.name.EndsWith("_RampClear")) src = SourceMesh(src);
        float scale = plateaus[0].lossyScale.x;   // 모델 크기(100) — 메시 단위 → m
        // 메시 좌표의 입구 자리: 각 고원에서 가까운 경사로 꼭대기
        var entries = new List<Vector3>();
        foreach (Transform p in plateaus)
            foreach (Vector3 t in tops)
            {
                Vector3 l = p.InverseTransformPoint(t);
                if (new Vector2(l.x, l.y).magnitude * scale < 90f) entries.Add(l);
            }

        Vector3[] v = src.vertices;
        int subs = src.subMeshCount;
        var tris = new List<int[]>();
        for (int s = 0; s < subs; s++) tris.Add(src.GetTriangles(s));
        // 같은 자리 꼭짓점을 묶어(가장자리 이음새) 삼각형으로 이어진 덩어리를 찾는다
        var weld = new Dictionary<Vector3Int, int>();
        var root = new int[v.Length];
        for (int i = 0; i < v.Length; i++)
        {
            var key = new Vector3Int(Mathf.RoundToInt(v[i].x * 1e5f), Mathf.RoundToInt(v[i].y * 1e5f), Mathf.RoundToInt(v[i].z * 1e5f));
            if (!weld.TryGetValue(key, out int w)) weld[key] = w = i;
            root[i] = w;
        }
        var parent = Enumerable.Range(0, v.Length).ToArray();
        int Find(int a) { while (parent[a] != a) { parent[a] = parent[parent[a]]; a = parent[a]; } return a; }
        void Union(int a, int b) { a = Find(a); b = Find(b); if (a != b) parent[a] = b; }
        foreach (int[] t in tris)
            for (int i = 0; i < t.Length; i += 3) { Union(root[t[i]], root[t[i + 1]]); Union(root[t[i]], root[t[i + 2]]); }
        var bounds = new Dictionary<int, Bounds>();
        for (int i = 0; i < v.Length; i++)
        {
            int c = Find(root[i]);
            if (bounds.TryGetValue(c, out Bounds b)) { b.Encapsulate(v[i]); bounds[c] = b; }
            else bounds[c] = new Bounds(v[i], Vector3.zero);
        }
        // 지울 덩어리: 작고(수평 MaxPiece 아래), 입구 둘레(ClearRadius)에 걸치고, 윗면 높이 근처(바닥 아래쪽 절벽 장식은 두기)
        var remove = new HashSet<int>();
        foreach (var kv in bounds)
        {
            Bounds b = kv.Value;
            if (Mathf.Max(b.size.x, b.size.y) * scale > MaxPiece) continue;
            foreach (Vector3 e in entries)
            {
                float dx = Mathf.Max(b.min.x - e.x, 0f, e.x - b.max.x), dy = Mathf.Max(b.min.y - e.y, 0f, e.y - b.max.y);
                if (Mathf.Sqrt(dx * dx + dy * dy) * scale > ClearRadius) continue;
                if ((b.max.z - e.z) * scale < -0.6f) continue;   // 윗면보다 아래(옆 절벽)
                remove.Add(kv.Key);
                break;
            }
        }
        var mesh = Object.Instantiate(src);
        mesh.name = src.name + "_RampClear";
        int removedTris = 0;
        for (int s = 0; s < subs; s++)
        {
            int[] t = tris[s];
            var keep = new List<int>(t.Length);
            for (int i = 0; i < t.Length; i += 3)
            {
                if (remove.Contains(Find(root[t[i]]))) { removedTris++; continue; }
                keep.Add(t[i]); keep.Add(t[i + 1]); keep.Add(t[i + 2]);
            }
            mesh.SetTriangles(keep, s, false);
        }
        mesh.RecalculateBounds();
        AssetDatabase.DeleteAsset(MeshPath);
        AssetDatabase.CreateAsset(mesh, MeshPath);
        AssetDatabase.SaveAssets();
        mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
        foreach (Transform p in plateaus)
        {
            var mf = p.GetComponent<MeshFilter>(); mf.sharedMesh = mesh; EditorUtility.SetDirty(mf);
            var mc = p.GetComponent<MeshCollider>(); if (mc != null) { mc.sharedMesh = null; mc.sharedMesh = mesh; EditorUtility.SetDirty(mc); }
        }
        Physics.SyncTransforms();
        var scene = plateaus[0].gameObject.scene;
        string bake = DecoyNavMeshBaker.BakeScene(scene) + " | " + GiantNavMeshBaker.BakeScene(scene, null);
        EditorSceneManager.MarkSceneDirty(scene);
        if (save) EditorSceneManager.SaveScene(scene);
        return $"[P93RampEntryClear] entries {entries.Count}, pieces {bounds.Count}, removed {remove.Count} pieces / {removedTris} tris | {bake}";
    }

    // 경사로마다 가장 높은 곳(윗 끝 3 m 안 꼭짓점의 가운데) = 섬에 닿는 입구.
    public static List<Vector3> RampTops(Transform ramps)
    {
        var tops = new List<Vector3>();
        foreach (Transform r in ramps)
        {
            var pts = new List<Vector3>();
            foreach (MeshFilter mf in r.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                foreach (Vector3 lv in mf.sharedMesh.vertices) pts.Add(mf.transform.TransformPoint(lv));
            }
            if (pts.Count == 0) continue;
            float top = pts.Max(p => p.y);
            var near = pts.Where(p => p.y > top - 3f).ToList();
            tops.Add(near.Aggregate(Vector3.zero, (a, b) => a + b) / near.Count);
        }
        return tops;
    }

    private static Mesh SourceMesh(Mesh cleared)
    {
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath("Assets/09. Environment/HeavenOfBakery/HQ/Models/HOB_Plateau_Sky68.fbx"))
            if (o is Mesh m) return m;
        return cleared;
    }
}
