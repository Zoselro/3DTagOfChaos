using UnityEngine;

// Request1127 10부: 역할 카드 그림·시간·반짝임 색(Resources/Escape/RoleCardStyle). 코드 수정 없이 조정한다.
// 그림마다 여백이 달라서 카드 몸통 사각형(픽셀, 텍스처 왼쪽 아래 기준)을 따로 저장한다 — Tools/TagOfChaos/UI/Measure Role Card Art가 잰다.
[CreateAssetMenu(menuName = "TagOfChaos/Role Card Style")]
public class RoleCardStyleSO : ScriptableObject
{
    public const string ResourcePath = "Escape/RoleCardStyle";

    public Sprite back;
    public Sprite spy;
    public Sprite runner;
    public RectInt backBody;
    public RectInt spyBody;
    public RectInt runnerBody;

    public Color spySparkle = new Color(0.75f, 0.4f, 1f);
    public Color runnerSparkle = new Color(0.35f, 0.7f, 1f);

    [Tooltip("Card height at the 1920x1080 reference resolution.")]
    public float height = 600f;
    public float enter = 0.35f, hold = 2f, flip = 0.5f, reveal = 2.5f, exit = 0.45f;

    [System.NonSerialized] private Sprite backCut, spyCut, runnerCut;

    public RoleCardTimeline Timeline => new RoleCardTimeline(enter, hold, flip, reveal, exit);
    public bool Complete => back != null && spy != null && runner != null;

    // 몸통만 잘라 쓴 스프라이트(처음 한 번 만들고 다시 쓴다 — 텍스처는 그대로 공유)
    public Sprite BackSprite => RoleCardArt.Cached(ref backCut, back, backBody);
    public Sprite SpySprite => RoleCardArt.Cached(ref spyCut, spy, spyBody);
    public Sprite RunnerSprite => RoleCardArt.Cached(ref runnerCut, runner, runnerBody);

    private void OnValidate() { backCut = spyCut = runnerCut = null; }

    private static RoleCardStyleSO current;

    public static RoleCardStyleSO Current => current != null ? current : current = Resources.Load<RoleCardStyleSO>(ResourcePath);
}

public static class RoleCardArt
{
    // 몸통 사각형이 비었거나 텍스처를 벗어나면 그림 전체를 쓴다.
    public static Sprite Crop(Sprite source, RectInt body)
    {
        if (source == null) return null;
        Rect r = source.rect;
        if (body.width > 0 && body.height > 0 && body.xMin >= 0 && body.yMin >= 0
            && body.xMax <= source.texture.width && body.yMax <= source.texture.height)
            r = new Rect(body.x, body.y, body.width, body.height);
        Sprite cut = Sprite.Create(source.texture, r, new Vector2(0.5f, 0.5f), source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
        cut.name = source.name + "_Body";
        cut.hideFlags = HideFlags.DontSave;
        return cut;
    }

    public static Sprite Cached(ref Sprite cache, Sprite source, RectInt body)
    {
        if (cache == null) cache = Crop(source, body);
        return cache;
    }

    public static float Aspect(Sprite sprite) => sprite != null && sprite.rect.height > 0f ? sprite.rect.width / sprite.rect.height : 2f / 3f;
}
