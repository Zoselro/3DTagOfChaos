using UnityEngine;
using UnityEngine.Rendering;

// 머리 앞면의 눈 그림 하나(Request1202Plan.md 8.1 E2·E14·E17, 8.2 "눈 그리기").
// - 캐릭터 모델의 머리 뼈(HumanBodyBones.Head) 자식 면(EyeCurveMesh — 머리 둘레를 따라 옆으로 휨). 머리와 함께 돈다(카메라를 보지 않는다).
// - 표정은 MaterialPropertyBlock의 _MainTex_ST로 칸만 바꾼다(머티리얼 사본 없음). 기본 표정은 속성 블록을 비워 머티리얼 그대로 —
//   그래서 속성 블록이 따라오지 않는 복제(Instantiate)에도 기본 눈이 보인다.
// - 모델(CharacterModel) 아래에 있으므로 CharacterModelSwap.BodyRenderers에 들어가 1인칭에서 몸과 함께 숨고,
//   몸 렌더러를 모두 끄는 곳(부서짐·탈출·탈것)과 모델을 복제하는 연출(마녀 대역)에 그대로 따라간다.
[DisallowMultipleComponent]
public class EyeExpressionView : MonoBehaviour
{
    public const string ObjectName = "Eyes";
    private const string HeadHumanName = "Head";
    private const float SurfaceGap = 0.006f; // 얼굴 면보다 이만큼 앞(m) — z-fighting 방지
    private static readonly Quaternion FaceForward = Quaternion.Euler(0f, 180f, 0f); // 눈 면(EyeCurveMesh)은 기본 Quad처럼 -z를 본다
    private static readonly int MainTexSt = Shader.PropertyToID("_MainTex_ST");

    private EyeExpressionSetSO set;
    private MeshRenderer view;
    private MeshFilter filter;
    private MaterialPropertyBlock block;
    private Quaternion headInCharacter = Quaternion.identity; // 붙일 때(바인드 자세) 캐릭터 축 기준 머리 뼈 회전
    private float headScale = 1f;                             // 캐릭터 축 기준 머리 뼈 크기
    private int shown;

    public EyeExpressionSetSO Set => set;
    public Renderer Renderer => view;
    public int Shown => shown;

    // 모델을 막 만든 직후(애니메이터가 돌기 전, 바인드 자세)에 부른다. 세트가 없거나 머리 뼈를 못 찾으면 null(눈 없음).
    public static EyeExpressionView Attach(Transform characterRoot, Transform modelRoot, Avatar avatar, EyeExpressionSetSO set)
    {
        if (characterRoot == null || modelRoot == null || set == null || set.Material == null) return null;
        Transform head = FindHead(modelRoot, avatar);
        if (head == null)
        {
            Debug.LogWarning($"[EyeExpressionView] No head bone under {modelRoot.name} - eyes skipped.");
            return null;
        }
        var go = new GameObject(ObjectName);
        go.layer = characterRoot.gameObject.layer;
        go.transform.SetParent(head, false);
        var f = go.AddComponent<MeshFilter>();
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = set.Material;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.lightProbeUsage = LightProbeUsage.BlendProbes;
        r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        var eyes = go.AddComponent<EyeExpressionView>();
        eyes.Init(set, f, r, characterRoot, head);
        return eyes;
    }

    // 아바타의 사람 뼈 표에서 머리 뼈 이름을 찾아 모델 안에서 찾는다(Rebind 전에도 된다).
    public static Transform FindHead(Transform modelRoot, Avatar avatar)
    {
        if (modelRoot == null || avatar == null || !avatar.isHuman) return null;
        HumanBone[] bones = avatar.humanDescription.human;
        for (int i = 0; i < bones.Length; i++)
            if (bones[i].humanName == HeadHumanName) return FindDeep(modelRoot, bones[i].boneName);
        return null;
    }

    private static Transform FindDeep(Transform parent, string name)
    {
        if (parent.name == name) return parent;
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform found = FindDeep(parent.GetChild(i), name);
            if (found != null) return found;
        }
        return null;
    }

    private void Init(EyeExpressionSetSO eyeSet, MeshFilter f, MeshRenderer r, Transform characterRoot, Transform head)
    {
        set = eyeSet;
        filter = f;
        view = r;
        block = new MaterialPropertyBlock();
        headInCharacter = Quaternion.Inverse(characterRoot.rotation) * head.rotation;
        float rootScale = Mathf.Abs(characterRoot.lossyScale.x);
        float boneScale = Mathf.Abs(head.lossyScale.x);
        headScale = rootScale > 0f && boneScale > 0f ? boneScale / rootScale : 1f;
        Place();
        shown = NetEyeExpression.Default;
    }

    // 세트의 자리(캐릭터 축)를 머리 뼈 로컬 값으로 바꿔 놓는다. 휜 면의 깊이(z)도 가로 너비 단위라 z 크기 = 가로 크기.
    // 띄우기(SurfaceGap)는 면 전체를 앞으로 미므로 휜 가장자리도 같은 만큼 얼굴에서 떠 있다.
    public void Place()
    {
        if (set == null) return;
        Quaternion toBone = Quaternion.Inverse(headInCharacter);
        Quaternion facing = Quaternion.Euler(set.HeadEuler);
        Vector3 offset = set.HeadOffset + facing * Vector3.forward * SurfaceGap;
        transform.localPosition = toBone * offset / headScale;
        transform.localRotation = toBone * facing * FaceForward;
        Vector2 size = set.Size;
        transform.localScale = new Vector3(size.x, size.y, size.x) / headScale;
        if (filter != null) filter.sharedMesh = EyeCurveMesh.Get(set.CurveRatio);
    }

    // 표정 칸을 바꾼다(같으면 아무것도 안 한다).
    public void Show(int expression)
    {
        if (set == null || view == null) return;
        expression = set.ClampCell(expression);
        if (expression == shown) return;
        shown = expression;
        if (expression == NetEyeExpression.Default)
        {
            view.SetPropertyBlock(null);
            return;
        }
        view.GetPropertyBlock(block);
        block.SetVector(MainTexSt, set.CellScaleOffset(expression));
        view.SetPropertyBlock(block);
    }

#if UNITY_EDITOR
    private void OnEnable() => EyeExpressionSetSO.EditorChanged += OnSetEdited;
    private void OnDisable() => EyeExpressionSetSO.EditorChanged -= OnSetEdited;

    private void OnSetEdited(EyeExpressionSetSO edited)
    {
        if (edited != set || this == null) return;
        Place();
        if (view != null) view.sharedMaterial = set.Material;
    }
#endif
}
