using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 사탕숲 술래방 문짝 무늬(M_GIN_glow_crack)가 문짝 면(M_GIN_chocolate)과 같은 평면이라 z-fighting(Request1202Plan.md §5.4 Q9).
// 무늬 부분 메시의 꼭짓점을 자기 법선 방향으로 Lift m 띄운 사본을 문 프리팹과 씬의 문(MonsterDoor_i)에 쓴다. 늘 FBX 원본에서 만들어 다시 돌려도 같다.
public static class MonsterDoorDecalLift
{
    public const float Lift = 0.001f;
    public const string DecalMaterial = "M_GIN_glow_crack";
    public const string Suffix = "_DecalLift";
    public const string SourceFbx = "Assets/09. Environment/CandyForest/Models/CF_MonsterRoomDoor.fbx";
    public const string MeshPath = "Assets/09. Environment/CandyForest/Generated/CF_MonsterRoomDoor" + Suffix + ".asset";
    public static string DoorPrefab => CandyForestAssets.PrefabDir + "/CF_MonsterRoomDoor.prefab";

    [MenuItem("Tools/TagOfChaos/Maps/Candy Forest Lift Monster Door Crack Decal (Request1206)")]
    public static void Menu() => Debug.Log(Apply());

    public static string Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "[MonsterDoorDecalLift] stop Play Mode first";
        GameObject root = PrefabUtility.LoadPrefabContents(DoorPrefab);
        Mesh lifted;
        try
        {
            MeshFilter f = root.GetComponentInChildren<MeshFilter>(true);
            MeshRenderer r = f != null ? f.GetComponent<MeshRenderer>() : null;
            if (f == null || r == null) return "[MonsterDoorDecalLift] door prefab has no mesh";
            Mesh src = MeshEditKit.SubMeshAsset(SourceFbx, "CF_MonsterRoomDoor") ?? f.sharedMesh;
            int sub = System.Array.FindIndex(r.sharedMaterials, m => m != null && m.name == DecalMaterial);
            if (sub < 0) return "[MonsterDoorDecalLift] no decal sub-mesh";
            lifted = MeshEditKit.Save(LiftSubMesh(src, sub, Lift, src.name + Suffix), MeshPath);
            f.sharedMesh = lifted;
            PrefabUtility.SaveAsPrefabAsset(root, DoorPrefab);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }

        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Maps/CandyForest.unity", OpenSceneMode.Single);
        int doors = 0;
        foreach (MonsterRoomDoor d in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MonsterRoomDoor>(true)))
        {
            MeshFilter f = d.GetComponent<MeshFilter>();
            if (f == null || f.sharedMesh == null || !f.sharedMesh.name.StartsWith("CF_MonsterRoomDoor")) continue;
            f.sharedMesh = lifted;
            EditorUtility.SetDirty(f);
            doors++;
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        return $"[MonsterDoorDecalLift] lifted {Lift * 1000f:F0} mm, scene doors {doors}";
    }

    // 순수 계산(시험): sub 부분 메시가 쓰는 꼭짓점을 법선 방향으로 d만큼(다른 부분 메시와 같이 쓰는 꼭짓점은 떼어 내서)
    public static Mesh LiftSubMesh(Mesh src, int sub, float d, string name)
    {
        var edit = new MeshEdit(src);
        var others = new HashSet<int>();
        for (int s = 0; s < edit.SubMeshCount; s++) if (s != sub) others.UnionWith(edit.Triangles(s));
        List<int> tris = edit.Triangles(sub);
        var faceNormal = new Dictionary<int, Vector3>();
        for (int i = 0; i < tris.Count; i += 3)
        {
            Vector3 n = MeshEditKit.Normal(edit.Position(tris[i]), edit.Position(tris[i + 1]), edit.Position(tris[i + 2]));
            for (int k = 0; k < 3; k++) faceNormal[tris[i + k]] = faceNormal.TryGetValue(tris[i + k], out Vector3 o) ? o + n : n;
        }
        var moved = new Dictionary<int, int>();
        for (int i = 0; i < tris.Count; i++)
        {
            int v = tris[i];
            if (!moved.TryGetValue(v, out int nv))
            {
                nv = others.Contains(v) ? edit.Duplicate(v) : v;
                Vector3 n = edit.HasNormals && edit.Normal(v).sqrMagnitude > 1e-8f ? edit.Normal(v).normalized : faceNormal[v].normalized;
                edit.SetPosition(nv, edit.Position(v) + n * d);
                moved[v] = nv;
            }
            tris[i] = nv;
        }
        return edit.ToMesh(name);
    }
}
