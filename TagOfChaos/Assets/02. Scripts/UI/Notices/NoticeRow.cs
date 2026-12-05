using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 알림판 글 줄 하나(Request1009Plan.md §101.3) — 배경 + 글(TMP) + 경고 테두리. 알림마다 새로 만들지 않고 줄(NoticeLane)이 돌려 쓴다.
// 캡슐화: 보이는 시간·사라지기·미끄러짐·같은 글 합치기("×2") 상태를 이 클래스가 숨긴다.
// Request1202 #28·#29: 밝은 맵에서도 읽히게 배경은 글 폭에 맞춘 반투명 검은 판 + 얇은 검은 테두리, 글에는 검은 외곽선.
// 배경·테두리는 줄을 만들 때 한 번 만들고, 외곽선 머티리얼은 모든 줄이 하나를 같이 쓴다(글마다 머티리얼 인스턴스를 만들지 않음).
public sealed class NoticeRow
{
    public const float FadeSeconds = 1.5f;     // 예전 EscapeHud 알림과 같다
    public const float SlideSeconds = 0.15f;
    public const float BackPadding = 28f, MinBackWidth = 200f, BorderThickness = 2f;
    public const float OutlineWidth = 0.22f;
    public static readonly Color BorderColor = new Color(0f, 0f, 0f, 0.9f), OutlineColor = Color.black;

    private readonly RectTransform rect;
    private readonly CanvasGroup group;
    private readonly TMP_Text label;
    private readonly Image back;
    private readonly float maxBackWidth;
    private readonly Color normalBack, normalText;
    public static readonly Color AlertBack = new Color(0.32f, 0.05f, 0.04f, 0.78f), AlertText = new Color(1f, 0.86f, 0.3f);
    private string message;
    private int repeat;
    private float age, hold, targetY, fromY, slideAge = SlideSeconds;
    private bool shown;

    public string Message => message;
    public float Age => age;
    public bool Visible => shown;
    public RectTransform Rect => rect;
    public string Shown => label.text;
    public bool HasBackground => back != null;
    public float BackWidth => back != null ? back.rectTransform.sizeDelta.x : 0f;

    private NoticeRow(RectTransform rect, CanvasGroup group, TMP_Text label, Image back, float maxBackWidth)
    {
        this.rect = rect; this.group = group; this.label = label; this.back = back; this.maxBackWidth = maxBackWidth;
        normalBack = back != null ? back.color : Color.clear;
        normalText = label.color;
        group.alpha = 0f;
    }

    public static NoticeRow Create(Transform parent, string name, float width, float height, float fontSize, Color background, Color textColor, bool withBackground = true)
    {
        RectTransform rt = EscapeHud.NewRect(name, parent, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(width, height));
        rt.pivot = new Vector2(0.5f, 1f);
        var group = rt.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false; group.interactable = false;
        Image bg = withBackground ? NewBack(rt, width, height, background) : null;
        TMP_Text text = EscapeHud.NewText("Text", rt, fontSize, TextAlignmentOptions.Center);
        text.rectTransform.anchorMin = Vector2.zero; text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.offsetMin = Vector2.zero; text.rectTransform.offsetMax = Vector2.zero;
        text.color = textColor;
        Outlined.Apply(text);
        return new NoticeRow(rt, group, text, bg, width);
    }

    // 가운데 배경 판(글 폭에 맞춰 늘고 줄어든다) + 네 변 테두리. 테두리는 판의 자식이라 판 크기를 따라간다.
    private static Image NewBack(RectTransform row, float width, float height, Color color)
    {
        Image bg = EscapeHud.NewImage("Back", row, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, height));
        bg.color = color;
        Edge(bg.rectTransform, "Top", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, BorderThickness));
        Edge(bg.rectTransform, "Bottom", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, BorderThickness));
        Edge(bg.rectTransform, "Left", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(BorderThickness, 0f));
        Edge(bg.rectTransform, "Right", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(BorderThickness, 0f));
        return bg;
    }

    private static void Edge(RectTransform back, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 size)
    {
        RectTransform rt = EscapeHud.NewRect(name, back, anchorMin, anchorMax, Vector2.zero, size);
        rt.pivot = new Vector2(Mathf.Approximately(anchorMin.x, anchorMax.x) ? anchorMin.x : 0.5f, Mathf.Approximately(anchorMin.y, anchorMax.y) ? anchorMin.y : 0.5f);
        var image = rt.gameObject.AddComponent<Image>();
        image.sprite = EscapeHud.WhiteSprite(); image.color = BorderColor; image.raycastTarget = false;
    }

    // 배경 폭 = 글 폭 + 양옆 여백(최소·최대 사이). 글이 바뀔 때만 부른다(매 프레임 아님).
    public static float BackWidthFor(float textWidth, float maxWidth) => Mathf.Clamp(textWidth + BackPadding * 2f, Mathf.Min(MinBackWidth, maxWidth), maxWidth);

    private void FitBack()
    {
        if (back == null) return;
        float w = BackWidthFor(label.GetPreferredValues(label.text).x, maxBackWidth);
        RectTransform b = back.rectTransform;
        if (!Mathf.Approximately(b.sizeDelta.x, w)) b.sizeDelta = new Vector2(w, b.sizeDelta.y);
    }

    // TMP 글 외곽선(검정). fontMaterial(글마다 인스턴스)을 쓰지 않고, 기본 머티리얼을 복사한 외곽선 머티리얼 하나를 알림판 글이 같이 쓴다 —
    // 원본 공유 머티리얼은 바꾸지 않으므로 다른 글에 번지지 않는다.
    private static class Outlined
    {
        private static Material source, material;

        public static void Apply(TMP_Text text)
        {
            Material from = text.fontSharedMaterial;
            if (from == null || !from.HasProperty(ShaderUtilities.ID_OutlineWidth)) return;
            if (material == null || source != from)
            {
                source = from;
                material = new Material(from) { name = from.name + " (NoticeOutline)", hideFlags = HideFlags.DontSave };
                material.EnableKeyword(ShaderUtilities.Keyword_Outline);
                material.SetFloat(ShaderUtilities.ID_OutlineWidth, OutlineWidth);
                material.SetColor(ShaderUtilities.ID_OutlineColor, OutlineColor);
                ShaderUtilities.UpdateShaderRatios(material);
            }
            text.fontSharedMaterial = material;
        }

        public static bool Uses(TMP_Text text) => material != null && text.fontSharedMaterial == material;
    }

    public bool HasOutline => Outlined.Uses(label);
    public bool UsesFontOwnMaterial => label.font != null && label.fontSharedMaterial == label.font.material;

    // 새 알림으로 다시 쓴다(hold < 0 = 끌 때까지 계속).
    public void Set(string text, bool alert, float holdSeconds)
    {
        message = text; repeat = 1; age = 0f; hold = holdSeconds; shown = true;
        label.text = text;
        FitBack();
        if (back != null) back.color = alert ? AlertBack : normalBack;   // 모두가 주목할 알림(마녀·잡힘 등): 어두운 빨강 + 노란 글
        label.color = alert && back != null ? AlertText : normalText;
        group.alpha = 1f;
    }

    // 같은 글이 또 왔다: "글 ×2", 처음부터 다시 센다.
    public void Bump()
    {
        repeat++; age = 0f;
        label.text = message + "  ×" + repeat;
        FitBack();
        group.alpha = 1f;
    }

    public void SetText(string text)
    {
        if (label.text == text) return;
        label.text = text;
        FitBack();
    }

    public void SlideTo(float y, bool instant = false)
    {
        if (Mathf.Approximately(targetY, y) && slideAge >= SlideSeconds && !instant) return;
        fromY = instant ? y : rect.anchoredPosition.y;
        targetY = y;
        slideAge = instant ? SlideSeconds : 0f;
        if (instant) rect.anchoredPosition = new Vector2(0f, y);
    }

    public void Hide() { shown = false; group.alpha = 0f; message = null; }

    // dt만큼 흐른다. 다 사라지면 false.
    public bool Tick(float dt)
    {
        if (slideAge < SlideSeconds)
        {
            slideAge += dt;
            rect.anchoredPosition = new Vector2(0f, Mathf.Lerp(fromY, targetY, Mathf.SmoothStep(0f, 1f, slideAge / SlideSeconds)));
        }
        if (!shown) return false;
        if (hold < 0f) return true;
        age += dt;
        group.alpha = age < hold ? 1f : 1f - Mathf.Clamp01((age - hold) / FadeSeconds);
        if (age >= hold + FadeSeconds) { Hide(); return false; }
        return true;
    }

    public float Alpha => group.alpha;
    public void SetAlpha(float a) => group.alpha = a;
}
