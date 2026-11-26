using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Request1009Plan.md §115 S4c: 프리팹·장면의 PhotonView를 NetEntity로 바꾼다(한 번 실행, 다시 실행해도 같은 결과).
// 1) PhotonView가 있던 오브젝트에 NetEntity를 붙이고(장면 개체는 sceneViewId를 sceneId로 옮김), 2) NetEntity 형 직렬화 칸이 비었으면
// 같은 오브젝트(또는 부모)의 NetEntity로 잇고, 3) PhotonView를 뗀다.
public static class NetEntityMigration
{
    public static readonly string[] Prefabs =
    {
        "Assets/04. Prefabs/Resources/HideOrSeekPlayer.prefab",
        "Assets/04. Prefabs/Resources/MonsterPlayer.prefab",
        "Assets/04. Prefabs/Scene/GameSceneCore.prefab",
    };

    public static readonly string[] Scenes = { "Assets/Scenes/GameLobbyScene.unity" };

    // GameSceneCore는 맵마다 장면 인스턴스가 sceneViewId 1을 덮어쓰고 있었다 — 프리팹 자체에 1을 넣는다
    private const int GameSceneCoreSceneId = 1;

    [MenuItem("Tools/TagOfChaos/Network/Migrate PhotonView to NetEntity")]
    public static void RunFromMenu() => Debug.Log(Run());

    public static string Run()
    {
        if (EditorApplication.isPlaying) return "[NetEntityMigration] Stop Play Mode first.";
        var log = new StringBuilder();
        foreach (string path in Prefabs)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                int fixedId = path.EndsWith("GameSceneCore.prefab") ? GameSceneCoreSceneId : 0;
                log.AppendLine(path + ": " + Migrate(root, fixedId));
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        Scene active = SceneManager.GetActiveScene();
        string returnTo = active.path;
        if (active.isDirty) return log.Append("[NetEntityMigration] Active scene has unsaved changes — scenes skipped.").ToString();
        foreach (string path in Scenes)
        {
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var parts = new List<string>();
            foreach (GameObject root in scene.GetRootGameObjects()) parts.Add(Migrate(root, 0));
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            log.AppendLine(path + ": " + string.Join(" ", parts));
        }
        if (!string.IsNullOrEmpty(returnTo)) EditorSceneManager.OpenScene(returnTo, OpenSceneMode.Single);
        return log.ToString();
    }

    private static string Migrate(GameObject root, int fixedSceneId)
    {
        int added = 0, wired = 0, removed = 0;
        foreach (var view in root.GetComponentsInChildren<Photon.Pun.PhotonView>(true))
        {
            GameObject go = view.gameObject;
            NetEntity entity = go.GetComponent<NetEntity>();
            if (entity == null) { entity = go.AddComponent<NetEntity>(); added++; }
            int sceneId = fixedSceneId > 0 ? fixedSceneId : view.sceneViewId;
            if (sceneId > 0)
            {
                var so = new SerializedObject(entity);
                so.FindProperty("sceneId").intValue = sceneId;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            Object.DestroyImmediate(view, true);
            removed++;
        }

        foreach (MonoBehaviour mb in root.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (mb == null) continue;
            var so = new SerializedObject(mb);
            bool changed = false;
            for (System.Type t = mb.GetType(); t != null && t != typeof(MonoBehaviour); t = t.BaseType)
                foreach (FieldInfo f in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    if (f.FieldType != typeof(NetEntity) || (!f.IsPublic && f.GetCustomAttribute<SerializeField>() == null)) continue;
                    SerializedProperty p = so.FindProperty(f.Name);
                    if (p == null || p.objectReferenceValue is NetEntity) continue;
                    NetEntity target = mb.GetComponentInParent<NetEntity>(true);
                    if (target == null) continue;
                    p.objectReferenceValue = target;
                    changed = true;
                    wired++;
                }
            if (changed) so.ApplyModifiedPropertiesWithoutUndo();
        }
        return $"added {added}, wired {wired}, removed PhotonView {removed}";
    }
}
