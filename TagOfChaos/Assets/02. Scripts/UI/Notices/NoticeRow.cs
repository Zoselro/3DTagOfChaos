using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 알림판 글 줄 하나(Request1009Plan.md §101.3) — 배경 판 + 글(TMP) + 경고 점. 알림마다 새로 만들지 않고 줄(NoticeLane)이 돌려 쓴다.
// 캡슐화: 보이는 시간·나타나기·사라지기·미끄러짐·같은 글 합치기("×2") 상태를 이 클래스가 숨긴다.
// Request1202 #28·#29 A안 "나무 알림판": 판은 재료 목록과 같은 나무 틀(HudWood.Frame, Frame_List 9-slice), 글은 크림 + NotoSansKR(HudWood.Text),
// 외곽선 없음(어두운 판이 대비를 맡는다). 모두가 주목할 알림(alert)은 판에 연한 붉은 빛 + 글 앞 작은 빨간 마름모 점.
// 스킨이 없으면 반투명 검은 판(대비책). 판·글·점은 줄을 만들 때 한 번 만들고, 매 프레임 할당하지 않는다.
public sealed class NoticeRow
{
    public const float FadeSeconds = 1.5f;     // 예전 EscapeHud 알림과 같다
    public const float SlideSeconds = 0.15f;
    public const float AppearSeconds = 0.15f, AppearScale = 0.92f;   // 나타날 때 알파 0→1 + 크기 0.92→1
    public const float BackPadding = 28f, MinBackWidth = 200f;
    public const float MaxPanelWidth = 860f;   // 9-slice 나무 무늬가 너무 늘어지지 않게(줄 폭 1100보다 좁게)
    public const float MinFontSize = 20f;      // 아주 긴 글은 판 최대 폭 안에서 이 크기까지 줄인다
    public const float BadgeSize = 12f, BadgeX = 30f, BadgeSpace = 22f;
    private const float FitSlack = 2f;         // 글 자리가 선호 폭과 딱 같으면 자동 크기가 반올림 오차로 글을 줄이는 것을 막는다
    public static readonly Color FallbackBack = new Color(0f, 0f, 0f, 0.6f);
    public static readonly Color AlertTint = new Color(1f, 0.7f, 0.65f);       // 나무 판에 곱하는 연한 붉은 빛
    public static readonly Color WarmText = new Color(1f, 0.8f, 0.55f);        // 경고 줄·alert 글(연한 주황)
    public static readonly Color BadgeColor = new Color(0.92f, 0.3f, 0.24f);

    private readonly RectTransform rect;
    private readonly CanvasGroup group;
    private readonly TMP_Text label;
    private readonly Image back;
    private readonly Image badge;
    private readonly float maxBackWidth;
    private readonly Color normalBack, alertBack, normalText;
    private string message;
    private int repeat;
    private float age, hold, targetY, fromY, slideAge = SlideSeconds, appearAge = AppearSeconds;
    private bool shown, alertShown;

    public string Message => message;
    public float Age => age;
    public bool Visible => shown;
    public RectTransform Rect => rect;
    public string Shown => label.text;
    public bool HasBackground => back != null;
    public float BackWidth => back != null ? back.rectTransform.sizeDelta.x : 0f;
    public Sprite BackSprite => back != null ? back.sprite : null;
    public Color BackColor => back != null ? back.color : Color.clear;
    public bool UsesHudFont => WoodSkinSO.Current == null || WoodSkinSO.Current.font == null || label.font == WoodSkinSO.Current.font; // tests read this (test assembly has no TMP reference)
    public Color TextColor => label.color;
    public bool HasOutline => label.fontSharedMaterial != null && label.fontSharedMaterial.IsKeywordEnabled(ShaderUtilities.Keyword_Outline);
    public bool BadgeShown => badge != null && badge.gameObject.activeSelf;
    public float Scale => back != null ? back.rectTransform.localScale.x : 1f;
    public bool SingleLine => label.textWrappingMode == TextWrappingModes.NoWrap && label.overflowMode == TextOverflowModes.Ellipsis; // tests read this (test assembly has no TMP reference)

    private NoticeRow(RectTransform rect, CanvasGroup group, TMP_Text label, Image back, Image badge, float maxBackWidth, bool wood)
    {
        this.rect = rect; this.group = group; this.label = label; this.back = back; this.badge = badge; this.maxBackWidth = maxBackWidth;
        normalBack = back != null ? back.color : Color.clear;
        alertBack = wood ? new Color(AlertTint.r, AlertTint.g, AlertTint.b, normalBack.a) : normalBack;
        normalText = label.color;
        group.alpha = 0f;
    }

    // withBackground = false: 판 없는 글(마녀 타이머) — 글꼴·색·크기는 부르는 쪽 값 그대로, 나타나기 효과 없음.
    public static NoticeRow Create(Transform parent, string name, float width, float height, float fontSize, Color textColor, bool withBackground = true)
    {
        RectTransform rt = EscapeHud.NewRect(name, parent, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(width, height));
        rt.pivot = new Vector2(0.5f, 1f);
        var group = rt.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false; group.interactable = false;
        float maxBack = Mathf.Min(width, MaxPanelWidth);
        bool wood = false;
        Image bg = null, badge = null;
        if (withBackground)
        {
            bg = EscapeHud.NewImage("Back", rt, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(maxBack, height));
            bg.color = FallbackBack;
            wood = HudWood.Frame(bg);
            badge = NewBadge(bg.rectTransform);
        }
        TMP_Text text = EscapeHud.NewText("Text", bg != null ? bg.rectTransform : rt, fontSize, TextAlignmentOptions.Center);
        text.rectTransform.anchorMin = Vector2.zero; text.rectTransform.anchorMax = Vector2.one;
        if (withBackground)
        {
            HudWood.Text(text);
            text.enableAutoSizing = true;
            text.fontSizeMax = fontSize; text.fontSizeMin = Mathf.Min(MinFontSize, fontSize);
            // 긴 글도 한 줄: 줄바꿈 없이 자동 크기로 줄이고, 최소 크기에서도 넘치면 말줄임(줄 높이에서 잘리지 않게).
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
        }
        text.color = textColor;
        var row = new NoticeRow(rt, group, text, bg, badge, maxBack, wood);
        row.PlaceText(false);
        return row;
    }

    // 글 앞 작은 빨간 마름모(45도 돌린 사각형). 판의 왼쪽에 붙어 판 크기를 따라간다. 처음에는 꺼 둔다.
    private static Image NewBadge(RectTransform back)
    {
        Image image = EscapeHud.NewImage("Badge", back, new Vector2(0f, 0.5f), new Vector2(BadgeX, 0f), new Vector2(BadgeSize, BadgeSize));
        image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        image.color = BadgeColor;
        image.gameObject.SetActive(false);
        return image;
    }

    // 판 안 글 자리: 양옆 여백, alert면 왼쪽에 점 자리를 더 둔다. 판이 없으면 줄 전체.
    private void PlaceText(bool withBadge)
    {
        RectTransform t = label.rectTransform;
        float left = back != null ? BackPadding + (withBadge ? BadgeSpace : 0f) : 0f;
        float right = back != null ? BackPadding : 0f;
        t.offsetMin = new Vector2(left, 0f); t.offsetMax = new Vector2(-right, 0f);
    }

    // 배경 폭 = 글 폭 + 양옆 여백(최소·최대 사이). 글이 바뀔 때만 부른다(매 프레임 아님).
    public static float BackWidthFor(float textWidth, float maxWidth) => Mathf.Clamp(textWidth + BackPadding * 2f, Mathf.Min(MinBackWidth, maxWidth), maxWidth);

    private void FitBack()
    {
        if (back == null) return;
        float extra = alertShown ? BadgeSpace : 0f;
        float w = BackWidthFor(label.GetPreferredValues(label.text).x + extra + FitSlack, maxBackWidth);
        RectTransform b = back.rectTransform;
        if (!Mathf.Approximately(b.sizeDelta.x, w)) b.sizeDelta = new Vector2(w, b.sizeDelta.y);
    }

    private void ApplyLook(bool alert)
    {
        alertShown = alert && back != null;
        if (back != null) back.color = alertShown ? alertBack : normalBack;
        if (badge != null && badge.gameObject.activeSelf != alertShown) badge.gameObject.SetActive(alertShown);
        label.color = alertShown ? WarmText : normalText;
        PlaceText(alertShown);
    }

    // 새 알림으로 다시 쓴다(hold < 0 = 끌 때까지 계속).
    public void Set(string text, bool alert, float holdSeconds)
    {
        message = text; repeat = 1; age = 0f; hold = holdSeconds; shown = true;
        label.text = text;
        ApplyLook(alert);
        FitBack();
        if (back != null) { appearAge = 0f; ApplyAppear(0f); group.alpha = 0f; }
        else group.alpha = 1f;
    }

    // 같은 글이 또 왔다: "글 ×2", 처음부터 다시 센다.
    public void Bump()
    {
        repeat++; age = 0f;
        label.text = message + "  ×" + repeat;
        FitBack();
        if (appearAge >= AppearSeconds) group.alpha = 1f;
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

    // 나타나기(0.15초, 끝에서 느려짐): 판 크기 0.92→1. 돌려주는 값 0→1을 알파에 곱한다. 끝난 뒤에는 아무것도 바꾸지 않는다.
    public float TickAppear(float dt)
    {
        if (appearAge >= AppearSeconds) return 1f;
        appearAge = Mathf.Min(appearAge + dt, AppearSeconds);
        float e = EaseOut(appearAge / AppearSeconds);
        ApplyAppear(e);
        return e;
    }

    private void ApplyAppear(float e)
    {
        if (back == null) return;
        float s = Mathf.LerpUnclamped(AppearScale, 1f, e);
        back.rectTransform.localScale = new Vector3(s, s, 1f);
    }

    private static float EaseOut(float t) { t = 1f - Mathf.Clamp01(t); return 1f - t * t * t; }

    // dt만큼 흐른다. 다 사라지면 false.
    public bool Tick(float dt)
    {
        if (slideAge < SlideSeconds)
        {
            slideAge += dt;
            rect.anchoredPosition = new Vector2(0f, Mathf.Lerp(fromY, targetY, Mathf.SmoothStep(0f, 1f, slideAge / SlideSeconds)));
        }
        if (!shown) return false;
        float appear = TickAppear(dt);
        if (hold < 0f) { group.alpha = appear; return true; }
        age += dt;
        float fade = age < hold ? 1f : 1f - Mathf.Clamp01((age - hold) / FadeSeconds);
        group.alpha = appear * fade;
        if (age >= hold + FadeSeconds) { Hide(); return false; }
        return true;
    }

    public float Alpha => group.alpha;
    public void SetAlpha(float a) => group.alpha = a;
}
