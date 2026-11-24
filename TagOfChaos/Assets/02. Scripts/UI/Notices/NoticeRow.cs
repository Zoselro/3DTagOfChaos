using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 알림판 글 줄 하나(Request1009Plan.md §101.3) — 배경 + 글(TMP) + 경고 테두리. 알림마다 새로 만들지 않고 줄(NoticeLane)이 돌려 쓴다.
// 캡슐화: 보이는 시간·사라지기·미끄러짐·같은 글 합치기("×2") 상태를 이 클래스가 숨긴다.
public sealed class NoticeRow
{
    public const float FadeSeconds = 1.5f;     // 예전 EscapeHud 알림과 같다
    public const float SlideSeconds = 0.15f;

    private readonly RectTransform rect;
    private readonly CanvasGroup group;
    private readonly TMP_Text label;
    private readonly Image back;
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

    private NoticeRow(RectTransform rect, CanvasGroup group, TMP_Text label, Image back)
    {
        this.rect = rect; this.group = group; this.label = label; this.back = back;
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
        Image bg = null;
        if (withBackground)
        {
            bg = rt.gameObject.AddComponent<Image>();
            bg.sprite = EscapeHud.WhiteSprite(); bg.color = background; bg.raycastTarget = false;
        }
        TMP_Text text = EscapeHud.NewText("Text", rt, fontSize, TextAlignmentOptions.Center);
        text.rectTransform.anchorMin = Vector2.zero; text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.offsetMin = Vector2.zero; text.rectTransform.offsetMax = Vector2.zero;
        text.color = textColor;
        return new NoticeRow(rt, group, text, bg);
    }

    // 새 알림으로 다시 쓴다(hold < 0 = 끌 때까지 계속).
    public void Set(string text, bool alert, float holdSeconds)
    {
        message = text; repeat = 1; age = 0f; hold = holdSeconds; shown = true;
        label.text = text;
        if (back != null) back.color = alert ? AlertBack : normalBack;   // 모두가 주목할 알림(마녀·잡힘 등): 어두운 빨강 + 노란 글
        label.color = alert && back != null ? AlertText : normalText;
        group.alpha = 1f;
    }

    // 같은 글이 또 왔다: "글 ×2", 처음부터 다시 센다.
    public void Bump()
    {
        repeat++; age = 0f;
        label.text = message + "  ×" + repeat;
        group.alpha = 1f;
    }

    public void SetText(string text) { if (label.text != text) label.text = text; }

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
