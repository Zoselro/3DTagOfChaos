using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 빌드에 들어가는 씬에 개발용 도구가 섞이지 않게 막는다(research.md R4.4-9 — 검증 도구가 맵 씬 5개에
// `__OfflineBoot`(OfflineModeBootstrap)를 저장해 둔 적이 있다). 씬 파일을 열지 않고 의존성만 보므로 빠르고,
// 꺼진 오브젝트나 프리팹 안에 숨은 컴포넌트도 잡는다.
public class BuildSceneTests
{
    private const string DevScriptFolder = "Assets/02. Scripts/Dev/";
    private const string DevOnlyScene = "Assets/Scenes/PlayerTestScene.unity"; // 개발용 시험 씬은 허용

    private static IEnumerable<string> ReleaseScenes() =>
        EditorBuildSettings.scenes.Where(s => s.enabled && s.path != DevOnlyScene).Select(s => s.path);

    [Test]
    public void ReleaseScenes_Exist()
    {
        Assert.IsNotEmpty(ReleaseScenes().ToList(), "No release scenes in the build settings.");
    }

    [TestCaseSource(nameof(ReleaseScenes))]
    public void ReleaseScene_HasNoDevScripts(string scenePath)
    {
        string[] dev = AssetDatabase.GetDependencies(scenePath, true)
                                    .Where(p => p.StartsWith(DevScriptFolder))
                                    .ToArray();
        Assert.IsEmpty(dev, $"{scenePath} uses dev-only scripts: {string.Join(", ", dev)}");
    }

    // 코드가 Shader.Find로만 찾는 셰이더는 "항상 포함" 목록에 있어야 빌드에 들어간다(research.md N-01 — 물풍선 물방울, §47 CL3).
    [Test]
    public void RuntimeFoundShaders_AreAlwaysIncluded()
    {
        var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);
        SerializedProperty list = settings.FindProperty("m_AlwaysIncludedShaders");
        var names = new List<string>();
        for (int i = 0; i < list.arraySize; i++)
        {
            var shader = list.GetArrayElementAtIndex(i).objectReferenceValue as UnityEngine.Shader;
            if (shader != null) names.Add(shader.name);
        }
        CollectionAssert.Contains(names, WaterBubbleView.ShaderName);
    }

    // Request1202Plan.md 11장 "정리": 빌드 목록이 지운 씬(Test_HeavenOfBakery 등)을 가리키지 않는다.
    [Test]
    public void BuildList_HasNoMissingScenes()
    {
        string[] missing = EditorBuildSettings.scenes.Where(s => AssetDatabase.LoadAssetAtPath<SceneAsset>(s.path) == null).Select(s => s.path).ToArray();
        Assert.IsEmpty(missing, "build list points at deleted scenes: " + string.Join(", ", missing));
    }

    // Request1202Plan.md 11장 "하늘": 맵 5개와 대기실 6곳의 하늘 값 표와 머티리얼.
    private static readonly string[] SkyScenes =
        { "CandyForest", "ChocolateFactory", "CursedCandyCarnival", "GingerbreadVillage", SceneNames.GameLobby, "HeavenOfBakery" };

    private static SkyProfile LoadSky()
    {
        var profile = AssetDatabase.LoadAssetAtPath<SkyProfile>(SkyProfile.AssetPath);
        Assert.NotNull(profile, SkyProfile.AssetPath);
        return profile;
    }

    [Test]
    public void SkyProfiles_CoverAllSixScenes()
    {
        SkyProfile profile = LoadSky();
        foreach (string scene in SkyScenes)
        {
            SkyProfile.Entry entry = profile.Find(scene);
            Assert.NotNull(entry, scene + " sky profile");
            Assert.NotNull(AssetDatabase.LoadAssetAtPath<SceneAsset>(entry.scenePath), scene + " scene path " + entry.scenePath);
            Assert.NotNull(entry.material, scene + " sky material");
            Assert.AreEqual("Sky_" + scene, entry.material.name, scene + " material name");
        }
    }

    [TestCaseSource(nameof(SkyScenes))]
    public void SkyMaterial_UsesTocSkyWithSharedProperties(string scene)
    {
        Material m = AssetDatabase.LoadAssetAtPath<Material>($"Assets/09. Environment/Sky/Sky_{scene}.mat");
        Assert.NotNull(m, scene + " sky material");
        Assert.AreEqual(SkyProfile.ShaderName, m.shader.name);
        foreach (string property in new[] { SkyProfile.HellProperty, SkyProfile.BrightnessProperty, SkyProfile.ExposureProperty })
            Assert.IsTrue(m.HasProperty(property), $"{scene} sky has {property}");
        Assert.AreEqual(0f, m.GetFloat(SkyProfile.HellProperty), scene + " starts without hell");
    }

    // 하늘 적용 메뉴(Tools/TagOfChaos/Maps/Apply Sky Profiles)를 돌려 씬을 저장한 뒤에야 통과한다.
    [TestCaseSource(nameof(SkyScenes))]
    public void SkyScene_UsesItsProfile(string sceneName)
    {
        SkyProfile.Entry entry = LoadSky().Find(sceneName);
        Assert.NotNull(entry, sceneName + " sky profile");
        var scene = EditorSceneManager.OpenScene(entry.scenePath, OpenSceneMode.Single);
        Assert.AreEqual(entry.material, RenderSettings.skybox, sceneName + " skybox");
        Camera[] mains = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Camera>(true)).Where(c => c.CompareTag("MainCamera")).ToArray();
        Assert.IsNotEmpty(mains, sceneName + " main camera");
        foreach (Camera c in mains) Assert.AreEqual(CameraClearFlags.Skybox, c.clearFlags, sceneName + " camera clear flags");
        SceneBrightness brightness = Object.FindFirstObjectByType<SceneBrightness>(FindObjectsInactive.Include);
        float factor = brightness != null && brightness.Captured ? brightness.Factor : 1f;   // 대기실은 밝기 도구 1.3배
        Assert.Less(Vector4.Distance(SceneBrightness.Scale(entry.horizon, factor), RenderSettings.fogColor), 0.01f, sceneName + " fog = horizon x brightness");
        Assert.AreEqual(factor, entry.material.GetFloat(SkyProfile.BrightnessProperty), 1e-4f, sceneName + " sky brightness = scene brightness");
    }

    // Request1202Plan.md 11.6: 실제 모델 맵 빌더 4개의 원본 틀이 있다(없으면 빌더가 오류를 돌려준다).
    private static readonly string[] BuilderSources =
    {
        CandyForestMapBuilder.SourceScene, CarnivalMapBuilder.SourceScene,
        ChocolateFactoryMapBuilder.SourceScene, GingerbreadVillageMapBuilder.SourceScene,
    };

    [TestCaseSource(nameof(BuilderSources))]
    public void MapBuilderSource_Exists(string source)
    {
        Assert.NotNull(AssetDatabase.LoadAssetAtPath<SceneAsset>(source), source);
    }

    // 원본이 없으면 대상 씬을 지우지 않는다(임시 폴더의 빈 씬으로 확인하고 지운다).
    [Test]
    public void ReplaceSceneFromSource_KeepsTargetWhenSourceMissing()
    {
        const string folder = "Assets/__ReplaceSceneTest";
        string target = folder + "/Target.unity";
        try
        {
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets", "__ReplaceSceneTest");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            Assert.IsTrue(EditorSceneManager.SaveScene(scene, target));
            EditorSceneManager.CloseScene(scene, true);

            bool ok = MapScenes.ReplaceSceneFromSource(folder + "/Missing.unity", target, out string error);
            Assert.IsFalse(ok);
            StringAssert.StartsWith("source scene missing: ", error);
            Assert.NotNull(AssetDatabase.LoadAssetAtPath<SceneAsset>(target), "target scene must survive");
        }
        finally
        {
            AssetDatabase.DeleteAsset(folder);
        }
    }
}
