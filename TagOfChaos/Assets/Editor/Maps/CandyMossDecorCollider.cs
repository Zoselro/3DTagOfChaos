using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 사탕 숲 풀밭 타일(CF_Tile_Moss) 위 수풀·버섯에 충돌체(Request1009Plan.md §104 — 사용자 보고: 버린 아이템이 수풀·버섯 속에 가려진다).
// 타일은 메시 하나(10 × 9 m, 장식 높이 최대 0.9 m × 1.4배)이고 충돌체가 없어, 바닥 아이템이 땅(0 m)에 놓여 장식 속에 묻혔다.
// 타일 메시에서 바닥보다 DecorHeight 넘게 솟은 삼각형만 뽑은 메시를 프리팹 Model 아래 COL_Decor(MeshCollider)로 붙인다 —
// 아이템은 그 위에 놓이고(EscapeManager.SnapToGround가 맨 윗면을 고른다) 1.0 m 넘는 수풀·버섯(COL_Decor)은 플레이어·술래·AI 모두에게 단단한 장애물,
// 그보다 낮은 풀 혹(COL_DecorLow)은 아이템만 올라앉고 캐릭터는 지나간다(카메라는 둘 다 무시).
// 건물 밑 바닥 메움(FloorPatch)의 이끼 사본은 평소 꺼져 있으므로 충돌체를 뺀다(숨은 혹이 생기지 않게).
public static class CandyMossDecorCollider
{
    public const float DecorHeight = 0.12f;   // 이보다 솟은 장식에 아이템이 올라앉는다(타일 모델 높이 — 맵에서 × 1.4)
    // 이보다 솟은 수풀·버섯만 캐릭터를 막는다(타일 모델 높이 — 맵에서 × 1.4 ≈ 1.0 m). 타일 덩어리 높이는 맵 0.35·0.36·0.41·0.70·1.18 m —
    // 0.25(맵 0.35 m)였을 때 무릎 높이 덤불까지 쿠키를 막아 걸렸다(Request1202Plan.md #1). 사용자 결정: 0.70 m 덤불도 지나가고 가장 큰 1.18 m 덤불만 막는다.
    // 삼각형 단위라 큰 덤불은 윗부분(맵 약 0.77~1.18 m)만 막는 껍데기가 되지만, 키 2 m 캡슐은 그 옆면에 걸린다.
    public const float SolidHeight = 0.72f;
    public const string ChildName = "COL_Decor", LowChildName = "COL_DecorLow", BushPrefix = "COL_Bush_";
    public const string MeshPath = CandyForestAssets.Root + "/Models/CF_Tile_Moss_DecorCol.asset";
    public const string LowMeshPath = CandyForestAssets.Root + "/Models/CF_Tile_Moss_DecorLowCol.asset";

    [MenuItem("Tools/TagOfChaos/Maps/Candy Forest/§104 Moss Decor Colliders")]
    public static void Menu() => Debug.Log(Apply());

    // 층: ItemSurface(13) = 수풀·버섯, 모든 층과 부딪힘(플레이어 포함) / ItemOnly(14) = 낮은 풀 혹, 어느 층과도 부딪히지 않고 레이캐스트(아이템 높이)에만 걸림
    public static void EnsureLayer()
    {
        var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty layers = tm.FindProperty("layers");
        bool dirty = false;
        foreach (var (index, name) in new[] { (GameLayers.ItemSurface, GameLayers.ItemSurfaceName), (GameLayers.ItemOnly, GameLayers.ItemOnlyName) })
        {
            SerializedProperty slot = layers.GetArrayElementAtIndex(index);
            if (slot.stringValue != name) { slot.stringValue = name; dirty = true; }
        }
        if (dirty) tm.ApplyModifiedPropertiesWithoutUndo();
        for (int l = 0; l < 32; l++)
        {
            Physics.IgnoreLayerCollision(GameLayers.ItemSurface, l, false);
            Physics.IgnoreLayerCollision(GameLayers.ItemOnly, l, true);
        }
        AssetDatabase.SaveAssets();
    }

    public static string Apply()
    {
        EnsureLayer();
        string path = CandyForestAssets.PrefabPath("CF_Tile_Moss");
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        int tris, lowTris, bushCount = 0;
        try
        {
            MeshFilter mf = root.GetComponentsInChildren<MeshFilter>(true).First(m => m.name == "Model");
            Mesh solid = Extract(mf, root.transform, SolidHeight, float.MaxValue, out tris);
            Mesh low = Extract(mf, root.transform, DecorHeight, SolidHeight, out lowTris);
            low.name = "CF_Tile_Moss_DecorLowCol";
            AssetDatabase.DeleteAsset(MeshPath); AssetDatabase.CreateAsset(solid, MeshPath);
            AssetDatabase.DeleteAsset(LowMeshPath); AssetDatabase.CreateAsset(low, LowMeshPath);
            foreach (string n in new[] { ChildName, LowChildName })
            {
                Transform old = mf.transform.Find(n);
                if (old != null) Object.DestroyImmediate(old.gameObject);
            }
            var lowGo = new GameObject(LowChildName);
            lowGo.transform.SetParent(mf.transform, false);
            lowGo.AddComponent<MeshCollider>().sharedMesh = low;
            lowGo.layer = GameLayers.ItemOnly;
            GameObjectUtility.SetStaticEditorFlags(lowGo, StaticEditorFlags.BatchingStatic);
            // 수풀·버섯은 덩어리마다 따로(맵에서 구조물에 붙은 것만 하나씩 풀 수 있게)
            var group = new GameObject(ChildName);
            group.transform.SetParent(mf.transform, false);
            group.AddComponent<DashPassable>();   // §106 D1 술래 돌진은 수풀·버섯을 뚫는다
            foreach (string old2 in AssetDatabase.FindAssets("CF_Tile_Moss_Bush_ t:Mesh", new[] { CandyForestAssets.Root + "/Models" })) AssetDatabase.DeleteAsset(AssetDatabase.GUIDToAssetPath(old2));
            List<Mesh> bushes = SplitClusters(solid, "CF_Tile_Moss_Bush_");
            for (int b = 0; b < bushes.Count; b++)
            {
                AssetDatabase.CreateAsset(bushes[b], $"{CandyForestAssets.Root}/Models/{bushes[b].name}.asset");
                var bg = new GameObject(BushPrefix + b);
                bg.transform.SetParent(group.transform, false);
                bg.AddComponent<MeshCollider>().sharedMesh = bushes[b];
                bg.layer = GameLayers.ItemSurface;
                GameObjectUtility.SetStaticEditorFlags(bg, StaticEditorFlags.BatchingStatic);
            }
            bushCount = bushes.Count;
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }

        // 맵: 바닥 메움(FloorPatch) 사본의 충돌체는 뺀다
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Maps/CandyForest.unity", OpenSceneMode.Single);
        int opened = OpenGaps(scene);
        int stripped = 0, live = 0;
        foreach (Transform t in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).Where(t => t.name == LowChildName || t.name.StartsWith(BushPrefix)).ToList())
        {
            bool inPatch = t.GetComponentsInParent<Transform>(true).Any(p => p.name == BrokenGroundFill.ObjectName);
            if (inPatch) { Object.DestroyImmediate(t.GetComponent<Collider>()); stripped++; }
            else if (t.name == LowChildName) live++;
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        return $"[CandyMossDecorCollider] {tris} solid triangles in {bushCount} bushes + {lowTris} low, {live} tiles with colliders, {stripped} floor-patch copies without, {opened} tiles near structures let characters through";
    }

    public const float StructureClear = 1.2f;   // 구조물(건물 벽·울타리 등)에서 이만큼 안에 수풀이 있으면 그 타일 수풀은 캐릭터를 막지 않는다

    // 수풀이 건물·울타리 사이 틈을 메워 길을 끊었다(사탕 숲 Q2 마당 입구) — 구조물 가까이 수풀이 있는 타일은 수풀 충돌체를 ItemOnly 층으로
    // (아이템은 여전히 위에 앉고 캐릭터는 지나간다). 구조물 = 수풀 높이(0.6~1.6 m)에서 걸리는, 이 타일 장식이 아닌 충돌체.
    public static int OpenGaps(UnityEngine.SceneManagement.Scene scene)
    {
        Physics.SyncTransforms();
        int n = 0;
        int structures = ~(GameLayers.ItemSurfaceMask | GameLayers.ItemOnlyMask);
        foreach (MeshCollider col in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MeshCollider>(true)).Where(c => c.name.StartsWith(BushPrefix)).ToList())
        {
            col.gameObject.layer = GameLayers.ItemSurface;   // 다시 돌릴 때 처음부터
            Bounds bb = col.bounds;
            float ground = col.transform.root.position.y;
            var center = new Vector3(bb.center.x, ground + 1.1f, bb.center.z);
            var half = new Vector3(bb.extents.x + StructureClear, 0.5f, bb.extents.z + StructureClear);   // 땅(0.6 m 아래)은 걸리지 않는다
            bool near = Physics.OverlapBox(center, half, Quaternion.identity, structures, QueryTriggerInteraction.Ignore).Any(h => h.GetComponentInParent<IGameCharacter>() == null);
            if (near) { col.gameObject.layer = GameLayers.ItemOnly; n++; }
        }
        return n;
    }

    // 이어진(꼭짓점을 나눠 쓰는) 삼각형끼리 한 덩어리 — 수풀·버섯 하나(순수 계산 — 시험)
    public static List<Mesh> SplitClusters(Mesh src, string prefix)
    {
        Vector3[] v = src.vertices; int[] t = src.triangles;
        var key = new Dictionary<Vector3Int, int>();
        var parent = new int[v.Length];
        for (int i = 0; i < v.Length; i++) parent[i] = i;
        int Find(int x) { while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; } return x; }
        void Union(int a2, int b2) { a2 = Find(a2); b2 = Find(b2); if (a2 != b2) parent[a2] = b2; }
        for (int i = 0; i < v.Length; i++)
        {
            var k = new Vector3Int(Mathf.RoundToInt(v[i].x * 1000f), Mathf.RoundToInt(v[i].y * 1000f), Mathf.RoundToInt(v[i].z * 1000f));
            if (key.TryGetValue(k, out int other)) Union(i, other); else key[k] = i;
        }
        for (int i = 0; i < t.Length; i += 3) { Union(t[i], t[i + 1]); Union(t[i], t[i + 2]); }
        var groups = new Dictionary<int, List<int>>();
        for (int i = 0; i < t.Length; i += 3)
        {
            int r = Find(t[i]);
            if (!groups.TryGetValue(r, out var l)) groups[r] = l = new List<int>();
            l.Add(t[i]); l.Add(t[i + 1]); l.Add(t[i + 2]);
        }
        var result = new List<Mesh>();
        foreach (List<int> tris in groups.Values.OrderByDescending(g => g.Count))
        {
            var m = new Mesh { name = prefix + result.Count };
            m.SetVertices(v);
            m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            result.Add(m);
        }
        return result;
    }

    // 타일 뿌리 기준 삼각형의 가장 높은 꼭짓점이 (minHeight, maxHeight] 안인 삼각형(순수 계산 — 시험). 결과 메시는 mf 로컬 좌표.
    public static Mesh Extract(MeshFilter mf, Transform root, float minHeight, float maxHeight, out int tris)
    {
        Mesh src = mf.sharedMesh;
        Matrix4x4 toRoot = root.worldToLocalMatrix * mf.transform.localToWorldMatrix;
        Vector3[] v = src.vertices;
        int[] t = src.triangles;
        var keep = new List<int>();
        for (int i = 0; i < t.Length; i += 3)
        {
            float h = Mathf.Max(toRoot.MultiplyPoint3x4(v[t[i]]).y, Mathf.Max(toRoot.MultiplyPoint3x4(v[t[i + 1]]).y, toRoot.MultiplyPoint3x4(v[t[i + 2]]).y));
            if (h > minHeight && h <= maxHeight) { keep.Add(t[i]); keep.Add(t[i + 1]); keep.Add(t[i + 2]); }
        }
        tris = keep.Count / 3;
        var m = new Mesh { name = "CF_Tile_Moss_DecorCol" };
        m.SetVertices(v);
        m.SetTriangles(keep, 0);
        m.RecalculateBounds();
        return m;
    }
}
