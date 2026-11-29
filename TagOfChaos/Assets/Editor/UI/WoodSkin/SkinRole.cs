using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 나무 스킨 역할(Request1127 13부, 편집기). 상속: 공통 그리기 도우미는 이 추상 클래스에, 역할마다 Paint만 다르다(다형성).
public abstract class SkinRole
{
    public abstract void Paint(Transform target, WoodSkinSO skin);

    protected static Image SetSprite(Transform t, Sprite s, float ppu)
    {
        Image img = t != null ? t.GetComponent<Image>() : null;
        if (img == null || s == null) return img;
        img.sprite = s;
        img.color = Color.white;
        img.fillCenter = true;
        img.type = s.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        img.pixelsPerUnitMultiplier = ppu;
        return img;
    }

    protected static void SetText(TMP_Text t, WoodSkinSO skin, Color color, bool bold, float outline)
    {
        if (t == null) return;
        if (skin.font != null) t.font = skin.font;
        t.color = color;
        t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        // 외곽선(outlineWidth)은 쓰지 않는다 — 편집기에서 바꾸면 글자마다 재질 사본이 생기고 프리팹 안에서는 오류가 난다.
        // 크림 글자는 나무 바탕 위에서 충분히 읽힌다(첫 로비와 같다).
    }

    // 버튼 글자: 칸을 넘지 않게 자동 크기(14 ~ 원래 크기)
    protected static void Fit(TMP_Text t)
    {
        if (t == null) return;
        float max = t.enableAutoSizing ? t.fontSizeMax : t.fontSize;
        t.enableAutoSizing = true;
        t.fontSizeMin = Mathf.Min(14f, max);
        t.fontSizeMax = max;
        t.textWrappingMode = TextWrappingModes.NoWrap;
    }

    // 두 줄까지 허용하는 버튼 글자(띄어쓰기에서만 끊기게 WordKeep과 함께 쓴다)
    protected static void FitWrapped(TMP_Text t)
    {
        if (t == null) return;
        float max = t.enableAutoSizing ? t.fontSizeMax : t.fontSize;
        t.enableAutoSizing = true;
        t.fontSizeMin = Mathf.Min(14f, max);
        t.fontSizeMax = max;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.richText = true;
        t.lineSpacing = -12f;
    }

    // 눌림·비활성 색(밝아짐은 빛 효과가 맡는다) — LobbySkinInstaller.Tint와 같은 값
    protected static void Tint(Selectable b)
    {
        if (b == null) return;
        b.transition = Selectable.Transition.ColorTint;
        ColorBlock c = b.colors;
        c.normalColor = Color.white; c.highlightedColor = new Color(1.06f, 1.02f, 1.08f); c.pressedColor = new Color(0.82f, 0.78f, 0.86f);
        c.selectedColor = Color.white; c.disabledColor = new Color(0.45f, 0.45f, 0.48f, 0.85f); c.fadeDuration = 0.1f;
        b.colors = c;
    }

    protected static T Ensure<T>(GameObject go) where T : Component
    {
        T c = go.GetComponent<T>();
        return c != null ? c : go.AddComponent<T>();
    }
}

// 창 뒤 어둡게(모든 창 같은 세기)
public sealed class BackdropRole : SkinRole
{
    public override void Paint(Transform t, WoodSkinSO s)
    {
        Image img = t.GetComponent<Image>();
        if (img == null) return;
        img.sprite = null;
        img.type = Image.Type.Simple;
        img.color = s.backdrop;
    }
}

// 나무 틀(큰 창 = Frame_Main, 안쪽 칸 = Frame_List). small이면 테두리를 얇게(작은 창).
public sealed class PanelRole : SkinRole
{
    private readonly bool sub, small;
    public PanelRole(bool sub = false, bool small = false) { this.sub = sub; this.small = small; }
    public override void Paint(Transform t, WoodSkinSO s) => SetSprite(t, sub ? s.subPanel : s.panel, small ? s.smallPanelPpu : s.panelPpu);
}

// 나무 버튼 / 보라 버튼 + 크림 굵은 글자 + 눌림 색 + 마우스를 올리면 보라 빛
public sealed class ButtonRole : SkinRole
{
    // 버튼 양 끝 장식(보석·말린 나무) 중 글자가 들어가면 안 되는 몫
    public const float CapShare = 0.6f;

    private readonly bool primary, small, wrap;
    // public ButtonRole(bool primary = false, bool small = false) { this.primary = primary; this.small = small; }
    public ButtonRole(bool primary = false, bool small = false, bool wrap = false) { this.primary = primary; this.small = small; this.wrap = wrap; }
    public override void Paint(Transform t, WoodSkinSO s)
    {
        Sprite sprite = primary ? s.primaryButton : s.button;
        float ppu = small ? s.smallButtonPpu : s.buttonPpu;
        SetSprite(t, sprite, ppu);
        Tint(t.GetComponent<Selectable>());
        // foreach (TMP_Text x in t.GetComponentsInChildren<TMP_Text>(true)) { SetText(x, s, s.cream, true, 0.18f); Fit(x); }
        foreach (TMP_Text x in t.GetComponentsInChildren<TMP_Text>(true))
        {
            SetText(x, s, s.cream, true, 0.18f);
            if (wrap) FitWrapped(x); else Fit(x);
            KeepOffCaps(x, t, sprite, ppu);
        }
        if (t.GetComponent<Button>() != null) Ensure<UiHoverGlow>(t.gameObject).Configure(s.purple, primary ? 22f : 16f, false, 0f);
    }

    // 버튼을 꽉 채운 글자칸만 양 끝 장식만큼 안쪽 여백을 준다(따로 자리를 잡은 글자는 그대로)
    private static void KeepOffCaps(TMP_Text x, Transform button, Sprite sprite, float ppu)
    {
        var rt = (RectTransform)x.transform;
        if (rt.parent != button || sprite == null || ppu <= 0f) return;
        if (rt.anchorMin != Vector2.zero || rt.anchorMax != Vector2.one || rt.offsetMin != Vector2.zero || rt.offsetMax != Vector2.zero) return;
        float scale = 100f / (sprite.pixelsPerUnit * ppu);
        x.margin = new Vector4(Mathf.Round(sprite.border.x * scale * CapShare), 0f, Mathf.Round(sprite.border.z * scale * CapShare), 0f);
    }
}

// 값 칸(키 칸·드롭다운·고르기 버튼): 양피지 칸 + 진한 갈색 글자
public sealed class FieldRole : SkinRole
{
    public override void Paint(Transform t, WoodSkinSO s)
    {
        SetSprite(t, s.field, s.fieldPpu);
        Tint(t.GetComponent<Selectable>());
        foreach (TMP_Text x in t.GetComponentsInChildren<TMP_Text>(true))
        {
            if (x.transform.parent != null && x.transform.parent.name == "Item") continue; // 드롭다운 목록 줄은 그대로
            SetText(x, s, s.ink, false, 0f);
            Fit(x);
            KeepOffLeftCap(x, t, s);
        }
    }

    // 왼쪽 정렬 글자(드롭다운 글자)가 양피지 왼쪽 끝 장식 위로 올라가 첫 글자가 묻히지 않게
    private static void KeepOffLeftCap(TMP_Text x, Transform field, WoodSkinSO s)
    {
        var rt = (RectTransform)x.transform;
        if (rt.parent != field || s.field == null || rt.anchorMin.x != 0f || rt.anchorMax.x != 1f) return;
        if (x.horizontalAlignment != HorizontalAlignmentOptions.Left) return;
        float cap = s.field.border.x * 100f / (s.field.pixelsPerUnit * s.fieldPpu);
        x.margin = new Vector4(Mathf.Max(0f, Mathf.Round(cap - rt.offsetMin.x)), x.margin.y, x.margin.z, x.margin.w);
    }
}

// 제목: 크림 굵게 + 외곽선
public sealed class TitleRole : SkinRole
{
    // 나무 틀 위쪽 장식(약 30px)에 글자가 닿지 않게 위에서 30 이상 띄우고, 칸 높이(56)를 넘지 않게 36 이하로 줄인다
    // public const float TopGap = -30f, MaxSize = 36f;
    public const float TopGap = -30f, MaxSize = 34f, BorderShare = 0.55f;

    // public override void Paint(Transform t, WoodSkinSO s) => SetText(t.GetComponent<TMP_Text>(), s, s.cream, true, 0.2f);
    public override void Paint(Transform t, WoodSkinSO s)
    {
        TMP_Text text = t.GetComponent<TMP_Text>();
        SetText(text, s, s.cream, true, 0.2f);
        if (text == null) return;
        text.enableAutoSizing = true;
        text.fontSizeMax = Mathf.Min(MaxSize, text.enableAutoSizing && text.fontSizeMax > 0f ? Mathf.Max(text.fontSizeMax, text.fontSize) : text.fontSize);
        text.fontSizeMin = Mathf.Min(20f, text.fontSizeMax);
        var rt = (RectTransform)t;
        bool topAnchored = Mathf.Approximately(rt.anchorMin.y, 1f) && Mathf.Approximately(rt.anchorMax.y, 1f);
        // if (topAnchored && t.parent != null && t.parent.GetComponent<Image>() != null && rt.anchoredPosition.y > TopGap)
        //     rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, TopGap);
        Image frame = t.parent != null ? t.parent.GetComponent<Image>() : null;
        if (!topAnchored || frame == null) return;
        // 틀이 두꺼울수록(큰 창) 더 내린다: 위 테두리 화면 두께의 55%, 최소 30
        float gap = TopGap;
        if (frame.sprite != null && frame.type == Image.Type.Sliced)
            gap = Mathf.Min(TopGap, -Mathf.Round(frame.sprite.border.w * 100f / (frame.sprite.pixelsPerUnit * frame.pixelsPerUnitMultiplier) * BorderShare));
        if (rt.anchoredPosition.y > gap) rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, gap);
    }
}

// 보통 글자: 크림
public sealed class LabelRole : SkinRole
{
    public override void Paint(Transform t, WoodSkinSO s) => SetText(t.GetComponent<TMP_Text>(), s, s.cream, false, 0.12f);
}

// 스크롤 막대: 보라 홈 + 보석 손잡이
public sealed class ScrollbarRole : SkinRole
{
    public override void Paint(Transform t, WoodSkinSO s)
    {
        Scrollbar bar = t.GetComponent<Scrollbar>();
        if (bar == null) return;
        SetSprite(t, s.scrollTrack, s.panelPpu * 2f);
        if (bar.handleRect != null) SetSprite(bar.handleRect, s.scrollHandle, s.panelPpu * 2f);
        Tint(bar);
    }
}

// 밀대: 크림 홈 + 보라 채움 + 크림 손잡이
public sealed class SliderRole : SkinRole
{
    public override void Paint(Transform t, WoodSkinSO s)
    {
        Slider sl = t.GetComponent<Slider>();
        if (sl == null) return;
        foreach (Image img in t.GetComponentsInChildren<Image>(true))
        {
            if (img.name == "Background") img.color = new Color(s.cream.r, s.cream.g, s.cream.b, 0.3f);
            else if (img.name == "Fill") img.color = s.purple;
            else if (img.name == "Handle") img.color = s.cream;
        }
        Tint(sl);
    }
}

// Request1127 14부 D1: 드롭다운을 펼친 목록 — 안쪽 나무 칸 바탕 + 크림 글자 + 마우스를 올리면·고르면 보라 줄
public sealed class DropdownListRole : SkinRole
{
    public static readonly Color Hover = new Color(0.72f, 0.32f, 1f, 0.55f);
    public static readonly Color Chosen = new Color(0.72f, 0.32f, 1f, 0.32f);

    public override void Paint(Transform template, WoodSkinSO s)
    {
        SetSprite(template, s.subPanel, s.smallPanelPpu);
        Transform viewport = template.Find("Viewport");
        if (viewport != null)
        {
            var v = (RectTransform)viewport;
            v.offsetMin = new Vector2(12f, 12f);   // 안쪽 칸 테두리(약 25px) 안쪽
            v.offsetMax = new Vector2(-30f, -12f);
        }
        foreach (Toggle item in template.GetComponentsInChildren<Toggle>(true))
        {
            if (item.targetGraphic is Image back) { back.sprite = null; back.color = Color.white; }
            ColorBlock c = item.colors;
            c.normalColor = new Color(1f, 1f, 1f, 0f); // 평소에는 바탕 없음(나무 칸이 보임)
            c.highlightedColor = Hover;
            c.pressedColor = Hover;
            c.selectedColor = Chosen;
            c.disabledColor = new Color(1f, 1f, 1f, 0f);
            c.fadeDuration = 0.08f;
            item.colors = c;
            item.transition = Selectable.Transition.ColorTint;
            if (item.graphic != null) item.graphic.color = s.cream;
            foreach (TMP_Text x in item.GetComponentsInChildren<TMP_Text>(true)) SetText(x, s, s.cream, false, 0f);
        }
        Scrollbar bar = template.GetComponentInChildren<Scrollbar>(true);
        if (bar != null) new ScrollbarRole().Paint(bar.transform, s);
    }
}

// 음량 막대(채움 비율만 코드가 바꾼다): 슬라이더와 같은 크림 바탕 + 보라 채움
public sealed class MeterRole : SkinRole
{
    public override void Paint(Transform t, WoodSkinSO s)
    {
        Image back = t.GetComponent<Image>();
        if (back != null) back.color = new Color(s.cream.r, s.cream.g, s.cream.b, 0.3f);
        Transform fill = t.Find("Fill");
        Image f = fill != null ? fill.GetComponent<Image>() : null;
        if (f != null) f.color = s.purple;
    }
}

// 참가자 한 줄: 방 목록 줄과 같은 그림
public sealed class RowRole : SkinRole
{
    // 줄 왼쪽 장식(보석)은 버튼보다 길어 거의 전부 비운다
    public const float RowCapShare = 0.9f;

    public override void Paint(Transform t, WoodSkinSO s)
    {
        SetSprite(t, s.row, s.fieldPpu);
        // foreach (TMP_Text x in t.GetComponentsInChildren<TMP_Text>(true))
        //     if (x.GetComponentInParent<Button>(true) == null) SetText(x, s, s.cream, false, 0.12f);
        // float cap = s.row != null ? s.row.border.x * 100f / (s.row.pixelsPerUnit * s.fieldPpu) * ButtonRole.CapShare : 0f;
        float cap = s.row != null ? s.row.border.x * 100f / (s.row.pixelsPerUnit * s.fieldPpu) * RowCapShare : 0f;
        foreach (TMP_Text x in t.GetComponentsInChildren<TMP_Text>(true))
        {
            if (x.GetComponentInParent<Button>(true) != null) continue;
            SetText(x, s, s.cream, false, 0.12f);
            // 줄 왼쪽 장식에 이름이 겹치지 않게(줄 왼쪽 끝에 붙은 글자칸만)
            var rt = (RectTransform)x.transform;
            if (rt.parent == t && rt.anchorMin.x == 0f) x.margin = new Vector4(Mathf.Max(0f, Mathf.Round(cap - rt.offsetMin.x)), x.margin.y, x.margin.z, x.margin.w);
            if (rt.parent == t && rt.anchorMin.x == 0f)
            {
                // 이름은 왼쪽 정렬(첫 로비 방 목록과 같다) — 오른쪽 정렬이면 오른쪽 장식에 겹친다. 길면 말줄임.
                x.alignment = TextAlignmentOptions.MidlineLeft;
                x.textWrappingMode = TextWrappingModes.NoWrap;
                x.overflowMode = TextOverflowModes.Ellipsis;
            }
        }
    }
}

// 띠(캐릭터 버튼 묶음 바탕)
public sealed class BarRole : SkinRole
{
    public override void Paint(Transform t, WoodSkinSO s) => SetSprite(t, s.bar, s.panelPpu);
}

// 화살표(값 줄이기·늘리기): 그림에 화살표가 있어 글자는 숨긴다
public sealed class ArrowRole : SkinRole
{
    private readonly bool right;
    public ArrowRole(bool right) { this.right = right; }
    public override void Paint(Transform t, WoodSkinSO s)
    {
        Image img = SetSprite(t, right ? s.arrowRight : s.arrowLeft, 1f);
        if (img != null) img.preserveAspect = true;
        foreach (TMP_Text x in t.GetComponentsInChildren<TMP_Text>(true)) x.gameObject.SetActive(false);
        Tint(t.GetComponent<Selectable>());
        if (t.GetComponent<Button>() != null) Ensure<UiHoverGlow>(t.gameObject).Configure(s.purple, 12f, false, 0f);
    }
}

// Request1127 14부 D2: 반투명 나무 칸(게임 화면을 가리지 않게) — HudWood와 같은 그림·배율
public sealed class TranslucentPanelRole : SkinRole
{
    private readonly float alpha;
    public TranslucentPanelRole(float alpha) { this.alpha = alpha; }
    public override void Paint(Transform t, WoodSkinSO s)
    {
        Image img = SetSprite(t, s.subPanel, HudWood.FramePpu);
        if (img != null) img.color = new Color(1f, 1f, 1f, alpha);
    }
}

// Request1127 14부 D2: 채팅 입력칸 — 양피지 + 진한 갈색 글자, 영어 안내 글자는 한국어로
public sealed class ChatFieldRole : SkinRole
{
    public const float Ppu = 4f; // 높이 30px 칸에 맞는 테두리
    private readonly string placeholder;
    public ChatFieldRole(string placeholder) { this.placeholder = placeholder; }
    public override void Paint(Transform t, WoodSkinSO s)
    {
        TMP_InputField input = t.GetComponent<TMP_InputField>();
        if (input == null) return;
        Image img = SetSprite(t, s.field, Ppu);
        if (img != null) img.color = new Color(1f, 1f, 1f, 0.92f);
        if (input.textComponent != null) { SetText(input.textComponent, s, s.ink, false, 0f); }
        if (input.placeholder is TMP_Text ph) { SetText(ph, s, s.inkFaint, false, 0f); ph.text = placeholder; ph.fontStyle = FontStyles.Italic; }
        input.caretColor = s.ink;
        input.customCaretColor = true;
        if (input.textViewport != null)
        {
            var area = input.textViewport;
            float cap = s.field.border.x * 100f / (s.field.pixelsPerUnit * Ppu);
            // area.offsetMin = new Vector2(Mathf.Max(area.offsetMin.x, cap * 0.8f), area.offsetMin.y);
            // area.offsetMax = new Vector2(Mathf.Min(area.offsetMax.x, -cap * 0.8f), area.offsetMax.y);
            area.offsetMin = new Vector2(Mathf.Round(cap * 1.5f), 4f);   // 왼쪽 보석 장식 뒤에서 시작, 위아래는 글자 한 줄(21px)이 들어가게
            area.offsetMax = new Vector2(-Mathf.Round(cap * 0.8f), -4f);
        }
    }
}
