using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 사탕 숲 풀밭 타일(CF_Tile_Moss) 위 수풀·버섯에 충돌체(Request1009Plan.md §104 — 사용자 보고: 버린 아이템이 수풀·버섯 속에 가려진다).
// 타일은 메시 하나(10 × 9 m, 장식 높이 최대 0.9 m × 1.4배)이고 충돌체가 없어, 바닥 아이템이 땅(0 m)에 놓여 장식 속에 묻혔다.
// 타일 메시에서 바닥보다 DecorHeight 넘게 솟은 삼각형만 뽑은 메시를 프리팹 Model 아래 COL_Decor(MeshCollider)로 붙인다 —
// 아이템은 그 위에 놓이고(EscapeManager.SnapToGround가 맨 윗면을 고른다) 수풀·버섯은 플레이어·술래·AI 모두에게 단단한 장애물이다(카메라만 무시).
// 건물 밑 바닥 메움(FloorPatch)의 이끼 사본은 평소 꺼져 있으므로 충돌체를 뺀다(숨은 혹이 생기지 않게).
public static class CandyMossDecorCollider
{
    public const float DecorHeight = 0.12f;
    public const string ChildName = "COL_Decor";
    public const string MeshPath = CandyForestAssets.Root + "/Models/CF_Tile_Moss_DecorCol.asset";

    [MenuItem("Tools/TagOfChaos/Maps/Candy Forest/§104 Moss Decor Colliders")]
    public static void Menu() => Debug.Log(Apply());

    // ItemSurface 층 이름과 캐릭터 층과의 충돌 끄기(프로젝트 설정에 저장)
    public static void EnsureLayer()
    {
        var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty layers = tm.FindProperty("layers");
        SerializedProperty slot = layers.GetArrayElementAtIndex(GameLayers.ItemSurface);
        if (slot.stringValue != GameLayers.ItemSurfaceName) { slot.stringValue = GameLayers.ItemSurfaceName; tm.ApplyModifiedPropertiesWithoutUndo(); }
        for (int l = 0; l < 32; l++) Physics.IgnoreLayerCollision(GameLayers.ItemSurface, l, false);   // §104 일반 충돌체처럼 모든 층과 부딪힌다(플레이어 포함)
        AssetDatabase.SaveAssets();
    }

    public static string Apply()
    {
        EnsureLayer();
        string path = CandyForestAssets.PrefabPath("CF_Tile_Moss");
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        int tris;
        try
        {
            MeshFilter mf = root.GetComponentsInChildren<MeshFilter>(true).First(m => m.name == "Model");
            Mesh decor = Extract(mf, root.transform, DecorHeight, out tris);
            AssetDatabase.DeleteAsset(MeshPath);
            AssetDatabase.CreateAsset(decor, MeshPath);
            Transform old = mf.transform.Find(ChildName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var col = new GameObject(ChildName);
            col.transform.SetParent(mf.transform, false);
            col.AddComponent<MeshCollider>().sharedMesh = decor;
            col.layer = GameLayers.ItemSurface;   // 일반 충돌체(모든 층과 충돌), 카메라만 무시
            GameObjectUtility.SetStaticEditorFlags(col, StaticEditorFlags.BatchingStatic);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }

        // 맵: 바닥 메움(FloorPatch) 사본의 충돌체는 뺀다
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Maps/CandyForest.unity", OpenSceneMode.Single);
        int stripped = 0, live = 0;
        foreach (Transform t in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).Where(t => t.name == ChildName).ToList())
        {
            bool inPatch = t.GetComponentsInParent<Transform>(true).Any(p => p.name == BrokenGroundFill.ObjectName);
            if (inPatch) { Object.DestroyImmediate(t.GetComponent<Collider>()); stripped++; }
            else live++;
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        return $"[CandyMossDecorCollider] {tris} decor triangles, {live} tiles with colliders, {stripped} floor-patch copies without";
    }

    // 타일 뿌리 기준 높이(y)가 minHeight 넘는 꼭짓점이 하나라도 있는 삼각형(순수 계산 — 시험). 결과 메시는 mf 로컬 좌표.
    public static Mesh Extract(MeshFilter mf, Transform root, float minHeight, out int tris)
    {
        Mesh src = mf.sharedMesh;
        Matrix4x4 toRoot = root.worldToLocalMatrix * mf.transform.localToWorldMatrix;
        Vector3[] v = src.vertices;
        int[] t = src.triangles;
        var keep = new List<int>();
        for (int i = 0; i < t.Length; i += 3)
            if (toRoot.MultiplyPoint3x4(v[t[i]]).y > minHeight || toRoot.MultiplyPoint3x4(v[t[i + 1]]).y > minHeight || toRoot.MultiplyPoint3x4(v[t[i + 2]]).y > minHeight)
            { keep.Add(t[i]); keep.Add(t[i + 1]); keep.Add(t[i + 2]); }
        tris = keep.Count / 3;
        var m = new Mesh { name = "CF_Tile_Moss_DecorCol" };
        m.SetVertices(v);
        m.SetTriangles(keep, 0);
        m.RecalculateBounds();
        return m;
    }
}
