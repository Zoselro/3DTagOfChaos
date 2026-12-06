using UnityEditor;
using UnityEngine;

// 계단 쪽 문짝은 바깥으로만 열기(Request1202Plan.md §5.5). 버터 공장(B5) 양문은 InteractableDoor 하나 + 공용 MapDoor 컨트롤러가
// 두 문짝을 함께 돌리므로, 문 상태(Closed·OpenInward·OpenOutward — 네트워크 형식)는 그대로 두고 화면 규칙만 바꾼다:
// 안쪽 열림(Open·Close 클립)에서 그 문짝의 곡선만 바깥 열림(OpenOut·CloseOut) 곡선으로 바꾼 클립을 AnimatorOverrideController로 끼운다.
//  - 밖에서 열면: 다른 문짝은 안으로, 계단 쪽 문짝은 밖으로. 안에서 열면: 둘 다 밖으로(원래대로). 계단 쪽 문짝은 안으로 돌지 않는다.
//  - 계단이 없는 B5(카니발·초콜릿)는 그대로 둔다(안쪽으로 열어도 막는 것이 없다).
//  - 클립·컨트롤러는 Assets/Maps/Common에 만들고, 이미 있으면 내용만 덮어써 GUID를 지킨다(다시 돌려도 같다).
public static class DoorLeafOutwardOnly
{
    public const string BaseController = "Assets/Maps/Common/Doors/MapDoor.controller";
    public const string ControllerFolder = "Assets/Maps/Common/Doors";
    public const string ClipFolder = "Assets/Maps/Common/Animations";
    public const string Tag = "_OutwardOnly";
    public const string OpenClip = ClipFolder + "/MapDoor_Open.anim", OpenOutClip = ClipFolder + "/MapDoor_OpenOut.anim";
    public const string CloseClip = ClipFolder + "/MapDoor_Close.anim", CloseOutClip = ClipFolder + "/MapDoor_CloseOut.anim";

    public static string ControllerPath(string leaf) => $"{ControllerFolder}/MapDoor_{leaf}{Tag}.overrideController";
    public static string ClipPath(string leaf, string kind) => $"{ClipFolder}/MapDoor_{leaf}{Tag}_{kind}.anim";

    // 한 건물: 계단 발치에 가까운 문짝을 바깥으로만. 결과 메모를 돌려준다.
    public static string Apply(Transform root)
    {
        InteractableDoor door = root.GetComponentInChildren<InteractableDoor>(true);
        if (door == null) return "door sides: no door";
        string leaf = StairsLeaf(root, door);
        if (leaf == null) return "door sides: both ways (no stairs)";
        var animator = door.GetComponent<Animator>();
        animator.runtimeAnimatorController = ControllerFor(leaf);
        EditorUtility.SetDirty(animator);
        return $"door sides: {leaf} outward only";
    }

    // 계단 발치(뿌리 로컬)에 경첩이 더 가까운 문짝 이름. 계단이 없으면 null.
    public static string StairsLeaf(Transform root, InteractableDoor door)
    {
        BoxCollider stairs = FifthBuildingReshape.StairBox(root, "_Stairs");
        if (stairs == null) return null;
        FifthBuildingReshape.StairLine(stairs, root, out _, out Vector3 foot);
        string best = null; float bestD = float.MaxValue;
        foreach (Transform leaf in door.transform)
        {
            if (!leaf.name.StartsWith("Leaf_")) continue;
            Vector3 h = root.InverseTransformPoint(leaf.position);
            float d = new Vector2(h.x - foot.x, h.z - foot.z).sqrMagnitude;
            if (d < bestD) { bestD = d; best = leaf.name; }
        }
        return best;
    }

    // 이 문에서 바깥으로만 여는 문짝 이름(아니면 null) — 컨트롤러 이름으로 안다.
    public static string OutwardOnlyLeaf(InteractableDoor door)
    {
        var animator = door != null ? door.GetComponent<Animator>() : null;
        RuntimeAnimatorController c = animator != null ? animator.runtimeAnimatorController : null;
        if (c == null || !c.name.StartsWith("MapDoor_") || !c.name.EndsWith(Tag)) return null;
        return c.name.Substring("MapDoor_".Length, c.name.Length - "MapDoor_".Length - Tag.Length);
    }

    // 바깥으로 0~90° 돌리는 동안 문짝 상자에 걸리는 충돌체 이름(문 자신·트리거 제외). 시험·확인용 — 비어 있어야 한다.
    // 바깥 방향 = 안쪽 열림 각도(inwardOpenAngle, Leaf_L 기준)의 반대. Leaf_R은 Leaf_L과 거울이라 부호를 뒤집는다.
    public static System.Collections.Generic.List<string> OutwardSwingBlockers(InteractableDoor door, string leafName)
    {
        var hits = new System.Collections.Generic.List<string>();
        Transform leaf = door.transform.Find(leafName);
        var box = leaf != null ? leaf.GetComponent<BoxCollider>() : null;
        if (box == null) return hits;
        float inward = new SerializedObject(door).FindProperty("inwardOpenAngle").floatValue;
        float outwardSign = -Mathf.Sign(leafName == "Leaf_L" ? inward : -inward);
        Physics.SyncTransforms();
        for (int a = 5; a <= 90; a += 5)
        {
            Quaternion lr = Quaternion.Euler(0f, outwardSign * a, 0f);
            Matrix4x4 m = door.transform.localToWorldMatrix * Matrix4x4.TRS(leaf.localPosition, lr, leaf.localScale);
            Vector3 half = Vector3.Scale(box.size, leaf.lossyScale) * 0.5f * 0.97f;
            half.z = Mathf.Min(half.z, 0.1f);
            foreach (Collider c in Physics.OverlapBox(m.MultiplyPoint3x4(box.center), half, door.transform.rotation * lr, ~0, QueryTriggerInteraction.Ignore))
                if (!c.transform.IsChildOf(door.transform) && !hits.Contains(c.name)) hits.Add(c.name);
        }
        return hits;
    }

    public static AnimatorOverrideController ControllerFor(string leaf)
    {
        var baseController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(BaseController);
        AnimationClip open = AssetDatabase.LoadAssetAtPath<AnimationClip>(OpenClip), openOut = AssetDatabase.LoadAssetAtPath<AnimationClip>(OpenOutClip);
        AnimationClip close = AssetDatabase.LoadAssetAtPath<AnimationClip>(CloseClip), closeOut = AssetDatabase.LoadAssetAtPath<AnimationClip>(CloseOutClip);
        AnimationClip mixedOpen = SaveClip(MixClip(open, openOut, leaf, $"MapDoor_{leaf}{Tag}_Open"), ClipPath(leaf, "Open"));
        AnimationClip mixedClose = SaveClip(MixClip(close, closeOut, leaf, $"MapDoor_{leaf}{Tag}_Close"), ClipPath(leaf, "Close"));

        string path = ControllerPath(leaf);
        var oc = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(path);
        if (oc == null) { oc = new AnimatorOverrideController(baseController); AssetDatabase.CreateAsset(oc, path); }
        oc.runtimeAnimatorController = baseController;
        oc[open] = mixedOpen;
        oc[close] = mixedClose;
        EditorUtility.SetDirty(oc);
        return oc;
    }

    // 순수 계산(시험): baseClip 사본에서 leaf 경로의 곡선만 outClip의 곡선으로 바꾼다.
    public static AnimationClip MixClip(AnimationClip baseClip, AnimationClip outClip, string leaf, string name)
    {
        AnimationClip mixed = Object.Instantiate(baseClip);
        mixed.name = name;
        foreach (EditorCurveBinding b in AnimationUtility.GetCurveBindings(mixed))
            if (b.path == leaf) AnimationUtility.SetEditorCurve(mixed, b, null);
        foreach (EditorCurveBinding b in AnimationUtility.GetCurveBindings(outClip))
            if (b.path == leaf) AnimationUtility.SetEditorCurve(mixed, b, AnimationUtility.GetEditorCurve(outClip, b));
        return mixed;
    }

    private static AnimationClip SaveClip(AnimationClip clip, string path)
    {
        var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (existing == null) { AssetDatabase.CreateAsset(clip, path); return clip; }
        EditorUtility.CopySerialized(clip, existing);
        existing.name = System.IO.Path.GetFileNameWithoutExtension(path);
        Object.DestroyImmediate(clip);
        EditorUtility.SetDirty(existing);
        return existing;
    }
}
