using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// §109 D 진단용 시험 빌드: 빈 씬 + FractureSelfTest 하나만 넣어 _CleanupBackup/FractureBuildTest에 빌드한다(게임 빌드 설정은 건드리지 않음).
public static class FractureBuildCheck
{
    public const string ScenePath = "Assets/_FractureBuildTest.unity";

    public static string Build()
    {
        string root = Directory.GetParent(Application.dataPath).FullName;
        string outDir = Path.Combine(root, "_CleanupBackup", "FractureBuildTest");
        Scene prev = EditorSceneManager.GetActiveScene();
        string prevPath = prev.path;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        new GameObject("FractureSelfTest").AddComponent<FractureSelfTest>();
        EditorSceneManager.SaveScene(scene, ScenePath);
        var opts = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = Path.Combine(outDir, "FractureTest.exe"),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
        };
        var report = BuildPipeline.BuildPlayer(opts);
        AssetDatabase.DeleteAsset(ScenePath);
        if (!string.IsNullOrEmpty(prevPath)) EditorSceneManager.OpenScene(prevPath);
        return report.summary.result + " " + report.summary.totalSize + " B " + opts.locationPathName;
    }
}
