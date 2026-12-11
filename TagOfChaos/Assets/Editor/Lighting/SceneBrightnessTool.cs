using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Request1127 16부 B(사용자 결정 Q1 ①): 대기실(GameLobbyScene)을 지금보다 약 30% 밝게 — 환경광·실시간 조명·안개 색·카메라 바탕을 1.3배.
// 하늘(TagOfChaos/Sky)의 _Brightness도 같은 배율로 쓴다(Request1202Plan.md 11장 Q12).
// 원래 값은 장면의 SceneBrightness에 기억하므로 다시 실행해도 1.3배가 겹치지 않는다.
public static class SceneBrightnessTool
{
    public const string LobbyScene = "Assets/Scenes/GameLobbyScene.unity";
    public const float LobbyFactor = 1.3f;

    [MenuItem("Tools/TagOfChaos/Lighting/Brighten Waiting Room (x1.3)")]
    public static void BrightenLobby() => Debug.Log(Apply(LobbyScene, LobbyFactor));

    public static string Apply(string scenePath, float factor)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "[Brightness] Not while playing.";
        string active = EditorSceneManager.GetActiveScene().path;
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        SceneBrightness marker = Object.FindFirstObjectByType<SceneBrightness>();
        if (marker == null) marker = new GameObject("SceneBrightness").AddComponent<SceneBrightness>();
        Camera camera = Camera.main;
        marker.EditorCapture(camera, Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID));
        int lights = marker.EditorApply(factor, camera);
        bool sky = RenderSettings.skybox != null && RenderSettings.skybox.HasProperty(SceneBrightness.SkyBrightnessProperty);
        EditorUtility.SetDirty(marker);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        if (sky) AssetDatabase.SaveAssets();   // 하늘 머티리얼의 _Brightness
        if (!string.IsNullOrEmpty(active) && active != scenePath) EditorSceneManager.OpenScene(active);
        return $"[Brightness] {scenePath}: x{factor} ({lights} lights, ambient, fog, camera{(sky ? ", sky" : "")}).";
    }
}
