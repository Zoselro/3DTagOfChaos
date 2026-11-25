using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// §109 Blender로 만든 동작 4개를 쿠키 Animator(PlayerAnimator)에 넣는다(다시 실행해도 같은 결과).
// - 가져오기 설정: 감전 동작(Cookie_ShockFall)과 같은 Humanoid + 같은 아바타. 녹음기 2개는 반복, 버둥 2개는 한 번.
// - 레이어 "Struggle"(덮어쓰기, 전신): Empty · StruggleL · StruggleR — StruggleFx가 Play로 고르고 무게를 올렸다 내린다.
// - 레이어 "Recorder"(덮어쓰기, 위 몸 마스크 CarryUpperBody): Empty · Hold · ToMouth — 대기실 녹음기(LobbyToolPresenter)가 고른다.
public static class Request109AnimSetup
{
    public const string ControllerPath = ShockLayerSetup.ControllerPath;
    private const string Folder = "Assets/Animation/Cookie/Actions/";

    [MenuItem("Tools/TagOfChaos/Animation/Add §109 Struggle + Recorder Layers")]
    public static void Run()
    {
        var reference = AssetImporter.GetAtPath(ShockLayerSetup.FallPath) as ModelImporter;
        if (reference == null) { Debug.LogError("[Anim109] Missing reference importer."); return; }
        Import("Recorder_Hold", true, reference);
        Import("Recorder_ToMouth", true, reference);
        Import("Carried_StruggleL", false, reference);
        Import("Carried_StruggleR", false, reference);

        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        AvatarMask upper = controller.layers.Select(l => l.avatarMask).FirstOrDefault(m => m != null && m.name == "CarryUpperBody");
        var layers = controller.layers.ToList();
        layers.RemoveAll(l => l.name == StruggleFx.LayerName || l.name == LobbyToolPresenter.LayerName);
        layers.Add(Layer(controller, StruggleFx.LayerName, null,
            (StruggleFx.LeftState, Clip("Carried_StruggleL")), (StruggleFx.RightState, Clip("Carried_StruggleR"))));
        layers.Add(Layer(controller, LobbyToolPresenter.LayerName, upper,
            (LobbyToolPresenter.HoldState, Clip("Recorder_Hold")), (LobbyToolPresenter.MouthState, Clip("Recorder_ToMouth"))));
        controller.layers = layers.ToArray();
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        Debug.Log($"[Anim109] Layers ready: {string.Join(", ", controller.layers.Select(l => l.name))}.");
    }

    private static void Import(string name, bool loop, ModelImporter reference)
    {
        string path = Folder + name + ".fbx";
        var mi = AssetImporter.GetAtPath(path) as ModelImporter;
        if (mi == null) { Debug.LogError("[Anim109] Missing " + path); return; }
        mi.animationType = ModelImporterAnimationType.Human;
        mi.preserveHierarchy = reference.preserveHierarchy; // Armature 노드를 남긴다(없으면 아바타 복사가 계층 불일치로 실패 — 동작이 안 들어옴)
        mi.globalScale = reference.globalScale;
        mi.useFileScale = reference.useFileScale;
        mi.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
        mi.sourceAvatar = reference.sourceAvatar;
        mi.importAnimation = true;
        mi.clipAnimations = new ModelImporterClipAnimation[0];
        mi.SaveAndReimport();
        ModelImporterClipAnimation[] defaults = mi.defaultClipAnimations;
        if (defaults.Length == 0) { Debug.LogError("[Anim109] No take in " + path); return; }
        ModelImporterClipAnimation clip = defaults[0];
        clip.name = name;
        clip.loopTime = loop;
        clip.lockRootRotation = true; clip.lockRootHeightY = true; clip.lockRootPositionXZ = true;
        clip.keepOriginalOrientation = true; clip.keepOriginalPositionY = true; clip.keepOriginalPositionXZ = true;
        mi.clipAnimations = new[] { clip };
        mi.SaveAndReimport();
    }

    private static AnimatorControllerLayer Layer(AnimatorController controller, string name, AvatarMask mask, params (string State, AnimationClip Clip)[] states)
    {
        var sm = new AnimatorStateMachine { name = name, hideFlags = HideFlags.HideInHierarchy };
        AssetDatabase.AddObjectToAsset(sm, controller);
        AnimatorState empty = sm.AddState("Empty");
        empty.writeDefaultValues = false;
        sm.defaultState = empty;
        foreach (var (state, clip) in states)
        {
            AnimatorState s = sm.AddState(state);
            s.motion = clip;
            if (clip == null) Debug.LogError($"[Anim109] Missing clip for {name}/{state}");
        }
        return new AnimatorControllerLayer { name = name, stateMachine = sm, defaultWeight = 0f, blendingMode = AnimatorLayerBlendingMode.Override, avatarMask = mask };
    }

    private static AnimationClip Clip(string name) =>
        AssetDatabase.LoadAllAssetsAtPath(Folder + name + ".fbx").OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));
}
