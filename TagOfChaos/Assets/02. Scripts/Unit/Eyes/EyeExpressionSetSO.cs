using UnityEngine;

// 눈 표정 번호(Request1202Plan.md 8.2). 값은 NetEyeExpression이 동기화하는 번호와 같고, 아틀라스 칸 순서와도 같다.
public enum EyeExpression
{
    Default = 0,
    Angry = 1,
    Sad = 2,
    Happy = 3,
}

// 캐릭터 하나의 눈 표정 세트(Request1202Plan.md 8.2 "표정 데이터"). 새 캐릭터는 이 에셋을 하나 더 만들고 SkinCatalogSO 칸에 걸면 된다.
// - 아틀라스: 가로로 칸을 늘어놓은 그림(칸 0 기본 · 1 화남 · 2 슬픔 · 3 웃음). 눈 가운데가 칸 가운데에 온다.
// - 머티리얼: 이 아틀라스를 _MainTex로 쓰고 칸 0만 보이게 타일(1/칸 수, 1)을 맞춘 컷아웃 머티리얼. 속성 블록이 없어도(복제 등) 기본 눈이 보인다.
// - 자리: 머리 뼈 원점에서 캐릭터 축(x 오른쪽 · y 위 · z 앞, 단위 m)으로 얼마나 떨어졌는지. 뼈 자체의 축과 무관하게 맞출 수 있다.
//   자리는 눈 가운데(휜 면의 가장 앞)이고, 좌우는 curveRadius로 머리 둘레를 따라 뒤로 휜다.
[CreateAssetMenu(menuName = "TagOfChaos/EyeExpressionSet", fileName = "EyeExpressionSet")]
public class EyeExpressionSetSO : ScriptableObject
{
    [SerializeField] private Texture2D atlas;
    [SerializeField] private Material material;
    [SerializeField, Min(1)] private int cellCount = NetEyeExpression.Count;

    [Tooltip("Eye centre offset from the head bone origin, in character axes (x right, y up, z forward), metres.")]
    [SerializeField] private Vector3 headOffset = new Vector3(0f, 0.25f, 0.3f);
    [Tooltip("Extra rotation in character axes (0 = facing the character's forward).")]
    [SerializeField] private Vector3 headEuler = Vector3.zero;
    [Tooltip("Quad width and height in metres (one atlas cell).")]
    [SerializeField] private Vector2 size = new Vector2(0.8f, 0.8f);
    [Tooltip("Bend radius around the vertical axis in metres so the eyes follow the round head (0 = flat).")]
    [SerializeField, Min(0f)] private float curveRadius = 0f;

    public Texture2D Atlas => atlas;
    public Material Material => material;
    public int CellCount => Mathf.Max(1, cellCount);
    public Vector3 HeadOffset => headOffset;
    public Vector3 HeadEuler => headEuler;
    public Vector2 Size => size;
    public float CurveRadius => curveRadius;
    // 휜 메시 모양(EyeCurveMesh) — 반지름 ÷ 가로 크기. 0이면 평평.
    public float CurveRatio => curveRadius > 0f && size.x > 0f ? curveRadius / size.x : 0f;

    public int ClampCell(int expression) => Mathf.Clamp(expression, 0, CellCount - 1);

    // _MainTex_ST(x·y = 타일, z·w = 위치) — 한 칸만 보인다.
    public Vector4 CellScaleOffset(int expression)
    {
        float w = 1f / CellCount;
        return new Vector4(w, 1f, ClampCell(expression) * w, 0f);
    }

    // UI(RawImage.uvRect 등)에서 칸 하나를 그릴 때.
    public Rect CellUv(int expression)
    {
        float w = 1f / CellCount;
        return new Rect(ClampCell(expression) * w, 0f, w, 1f);
    }

#if UNITY_EDITOR
    // Play Mode에서 자리를 맞추는 동안 붙어 있는 눈이 바로 따라오게 한다.
    public static event System.Action<EyeExpressionSetSO> EditorChanged;
    private void OnValidate() => EditorChanged?.Invoke(this);

    public void EditorSetup(Texture2D atlasTexture, Material eyeMaterial, int cells, Vector3 offset, Vector3 euler, Vector2 quadSize, float bendRadius = 0f)
    {
        curveRadius = Mathf.Max(0f, bendRadius);
        atlas = atlasTexture;
        material = eyeMaterial;
        cellCount = Mathf.Max(1, cells);
        headOffset = offset;
        headEuler = euler;
        size = quadSize;
    }
#endif
}
