using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// SkyProfiles.asset의 하늘 값을 씬에 적용한다(Request1202Plan.md 11장 "하늘"). 바꾸는 것은 세 가지뿐이다:
// RenderSettings.skybox(Sky_<Scene>.mat), 메인 카메라 clearFlags = Skybox, 안개색 = 프로필 지평선 색.
// 해 조명 세기·주변광 값과 모드·안개 밀도는 그대로 둔다. 맵 빌더(Carnival·ChocolateFactory·HeavenOfBakery)와 대기실 분위기
// (TwistedAtmosphere)도 ApplyToScene을 불러, 빌더를 다시 돌려도 하늘이 예전 단색·절차 하늘로 돌아가지 않는다.
public static class SkyProfileApplier
{
    private const string MenuRoot = "Tools/TagOfChaos/Maps/";
    private const string Tag = "[SkyProfiles]";

    [MenuItem(MenuRoot + "Apply Sky Profiles")]
    public static void ApplyMenu() => Debug.Log(ApplyAll());

    public static SkyProfile Load() => AssetDatabase.LoadAssetAtPath<SkyProfile>(SkyProfile.AssetPath);

    // 표의 씬을 차례로 열어 적용하고 저장한다. 열려 있던 씬은 끝나고 다시 연다. 저장 안 한 씬이 있으면 아무것도 하지 않는다.
    public static string ApplyAll()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return $"{Tag} stop Play Mode first";
        SkyProfile profile = Load();
        if (profile == null) return $"{Tag} {SkyProfile.AssetPath} missing";
        var dirty = new List<string>();
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene open = SceneManager.GetSceneAt(i);
            if (open.isDirty) dirty.Add(string.IsNullOrEmpty(open.path) ? "(untitled)" : open.path);
        }
        if (dirty.Count > 0) return $"{Tag} save or discard the open scenes first: {string.Join(", ", dirty)}";

        SceneSetup[] setup = EditorSceneManager.GetSceneManagerSetup();
        var lines = new List<string>();
        try
        {
            foreach (SkyProfile.Entry entry in profile.entries)
            {
                if (entry == null) continue;
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(entry.scenePath) == null) { lines.Add($"{entry.SceneName}: scene missing ({entry.scenePath})"); continue; }
                Scene scene = EditorSceneManager.OpenScene(entry.scenePath, OpenSceneMode.Single);
                string result = Apply(scene, entry);
                EditorSceneManager.MarkSceneDirty(scene);
                bool saved = EditorSceneManager.SaveScene(scene);
                lines.Add($"{entry.SceneName}: {result}{(saved ? ", saved" : ", SAVE FAILED")}");
            }
            AssetDatabase.SaveAssets();
        }
        finally
        {
            if (setup.Length > 0 && setup.All(s => !string.IsNullOrEmpty(s.path))) EditorSceneManager.RestoreSceneManagerSetup(setup);
        }
        return $"{Tag} {lines.Count} scenes\n" + string.Join("\n", lines);
    }

    // 빌더용: 열린 씬에 그 씬 이름의 프로필을 적용한다(저장은 빌더가). 표에 없으면 null.
    public static string ApplyToScene(Scene scene)
    {
        SkyProfile profile = Load();
        SkyProfile.Entry entry = profile != null ? profile.Find(scene.name) : null;
        return entry == null ? null : Apply(scene, entry);
    }

    private static string Apply(Scene scene, SkyProfile.Entry entry)
    {
        Material sky = WriteMaterial(entry);
        if (sky == null) return "material missing";
        if (SceneManager.GetActiveScene() != scene) SceneManager.SetActiveScene(scene);
        RenderSettings.skybox = sky;
        RenderSettings.fogColor = entry.horizon;
        // 밝기 도구(SceneBrightness)가 있는 씬(대기실 1.3배): 안개 기준색을 지평선으로 갈아 끼우고 배율을 곱하며, 하늘 _Brightness도 같은 배율로.
        // 어느 도구를 먼저 돌려도 결과가 같다.
        SceneBrightness brightness = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<SceneBrightness>(true)).FirstOrDefault();
        string scaled = "";
        if (brightness != null && brightness.Captured)
        {
            brightness.EditorRebaseFog(entry.horizon);
            SceneBrightness.ApplySky(brightness.Factor);
            EditorUtility.SetDirty(brightness);
            scaled = $", brightness x{brightness.Factor}";
        }
        int cameras = 0;
        foreach (Camera c in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Camera>(true)).Where(c => c.CompareTag("MainCamera")))
        {
            c.clearFlags = CameraClearFlags.Skybox;
            EditorUtility.SetDirty(c);
            cameras++;
        }
        return $"skybox {sky.name}, fog #{ColorUtility.ToHtmlStringRGB(entry.horizon)}{scaled}, main cameras {cameras}";
    }

    // 표의 값을 머티리얼에 쓴다(머티리얼은 표의 사본 — 손으로 고친 값은 덮인다).
    public static Material WriteMaterial(SkyProfile.Entry entry)
    {
        Material m = entry.material;
        if (m == null) return null;
        Shader shader = Shader.Find(SkyProfile.ShaderName);
        if (shader != null && m.shader != shader) m.shader = shader;
        entry.WriteTo(m);
        EditorUtility.SetDirty(m);
        return m;
    }
}
