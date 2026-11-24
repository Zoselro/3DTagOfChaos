using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// 쿠키 Animator(PlayerAnimator)에 감전 쓰러짐 레이어를 만든다(Request1009Plan.md §99.8 — 다시 실행해도 같은 결과).
// 덮어쓰기(Override) 레이어 "Shock": Empty(기본) · ShockFall(Blender로 만든 Cookie_ShockFall) · ShockGetUp. 전이는 없고 ShockFx가 Play로 고른다.
// 기본 레이어(상태 트리거)와 따로라서 기절 중 Idle 트리거·동기화가 쓰러진 자세를 덮어쓰지 않는다.
public static class ShockLayerSetup
{
    public const string ControllerPath = "Assets/Animation/PlayerAnimator.controller";
    public const string FallPath = "Assets/Animation/Cookie/Actions/Cookie_ShockFall.fbx";
    public const string GetUpPath = "Assets/Animation/Cookie/Actions/Cookie_ShockGetUp.fbx";

    [MenuItem("Tools/TagOfChaos/Animation/Add Shock Layer")]
    public static void Run()
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        AnimationClip fall = Clip(FallPath), getUp = Clip(GetUpPath);
        if (controller == null || fall == null || getUp == null) { Debug.LogError("[ShockLayer] Missing controller or clips."); return; }
        var layers = controller.layers.ToList();
        layers.RemoveAll(l => l.name == ShockFx.LayerName);
        var sm = new AnimatorStateMachine { name = ShockFx.LayerName, hideFlags = HideFlags.HideInHierarchy };
        AssetDatabase.AddObjectToAsset(sm, controller);
        AnimatorState empty = sm.AddState(ShockFx.EmptyState);
        AnimatorState fallState = sm.AddState(ShockFx.FallState); fallState.motion = fall;
        AnimatorState upState = sm.AddState(ShockFx.GetUpState); upState.motion = getUp;
        sm.defaultState = empty;
        layers.Add(new AnimatorControllerLayer { name = ShockFx.LayerName, stateMachine = sm, defaultWeight = 0f, blendingMode = AnimatorLayerBlendingMode.Override });
        controller.layers = layers.ToArray();
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        Debug.Log($"[ShockLayer] Added layer '{ShockFx.LayerName}' to {controller.name} ({fall.length:F2}s fall, {getUp.length:F2}s get up).");
    }

    private static AnimationClip Clip(string path) =>
        AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));
}
