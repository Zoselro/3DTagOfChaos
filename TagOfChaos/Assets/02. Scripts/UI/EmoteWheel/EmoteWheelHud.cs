using TMPro;
using UnityEngine;
using UnityEngine.UI;

// C 표정 바퀴 화면(Request1202Plan.md 8.1 E3·E12·E13·E15, 8.2 "바퀴 화면").
// - 화면 가운데에 3칸(위 웃음 · 왼쪽 아래 화남 · 오른쪽 아래 슬픔, 각 120도)과 가운데 원(기본)을 그린다.
// - 칸마다 내 캐릭터의 눈 그림(EmoteWheelInput.CurrentSet 아틀라스 칸)과 이름(EmoteWheelTextsSO)을 보여 준다. 눈이 없는 캐릭터면 이름만.
// - 마우스가 가리키는 칸을 강조하고, IEmoteWheelPicker로 그 칸 번호만 알려 준다. 열기·닫기·커서·시점·동기화·표정 상태는 EmoteWheelInput(player) 몫이라 여기서 쓰지 않는다.
// - 소리 없음(E15).
// 실행 중에 한 번 만들어 씬을 넘어 남는다(LoadingOverlay와 같은 방식) — 대기실과 맵 5곳 모두에 씬 파일을 고치지 않고 나타난다.
// 첫 화면(LobbyScene)에서는 EmoteWheelInput이 열지 않으므로 숨은 채로 있다.
public class EmoteWheelHud : MonoBehaviour, IEmoteWheelPicker
{
    private const int SortingOrder = 560;             // 알림(ScreenToast 600)·로딩(580) 아래, 게임 HUD 위
    private const float OuterRadius = 230f;           // 캔버스 단위(기준 1920x1080)
    private const float CentreRadius = 82f;
    private const float RimWidth = 4f;
    private const float IconHeight = 92f;
    private const float CentreIconHeight = 62f;
    private const float NameSize = 30f;
    private const float CentreNameSize = 26f;

    private static readonly Color SectorColor = new Color(0.10f, 0.07f, 0.05f, 0.72f);
    private static readonly Color CentreColor = new Color(0.16f, 0.11f, 0.07f, 0.85f);
    private static readonly Color HighlightColor = new Color(0.62f, 0.36f, 0.86f, 0.9f);
    private static readonly Color RimColor = new Color(1f, 0.92f, 0.76f, 0.55f);

    private struct Cell
    {
        public int Expression;
        public Image Back;
        public RawImage Icon;
        public RectTransform IconRect;
        public RectTransform NameRect;
        public TMP_Text Name;
        public Color Normal;
        public float IconHeight;
        public float NameYWithIcon;
    }

    private static EmoteWheelHud instance;

    private Canvas canvas;
    private RectTransform wheel;
    private Cell[] cells;
    private bool visible;
    private int highlighted = -1;

    public bool Visible => visible;
    public int CellCount => cells != null ? cells.Length : 0;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null) return;
        instance = Create();
        DontDestroyOnLoad(instance.gameObject);
    }

    // 시험에서도 만든다(EditMode에서는 OnEnable이 불리지 않아 등록되지 않는다).
    public static EmoteWheelHud Create()
    {
        var go = new GameObject(nameof(EmoteWheelHud), typeof(Canvas), typeof(CanvasScaler));
        var c = go.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = SortingOrder;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        var hud = go.AddComponent<EmoteWheelHud>();
        hud.canvas = c;
        hud.Build();
        hud.SetVisible(false);
        return hud;
    }

    private void OnEnable()
    {
        EmoteWheelInput.RegisterPicker(this);
        EmoteWheelInput.Opened += OnOpened;
        EmoteWheelInput.Closed += OnClosed;
        if (EmoteWheelInput.IsOpen) OnOpened();
    }

    private void OnDisable()
    {
        EmoteWheelInput.UnregisterPicker(this);
        EmoteWheelInput.Opened -= OnOpened;
        EmoteWheelInput.Closed -= OnClosed;
        SetVisible(false);
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private void OnOpened()
    {
        Refresh(EmoteWheelInput.CurrentSet);
        SetVisible(true);
        Highlight(CurrentPick());
    }

    private void OnClosed(bool cancelled) => SetVisible(false);

    private void Update()
    {
        if (visible) Highlight(CurrentPick());
    }

    // 떼는 순간 EmoteWheelInput이 부른다 — 갱신 순서와 상관없게 지금 마우스 자리로 바로 계산한다.
    public int CurrentPick()
    {
        if (!visible || wheel == null) return (int)EyeExpression.Default;
        float scale = canvas != null ? canvas.scaleFactor : 1f;
        return EmoteWheelLayout.PickOnScreen(Input.mousePosition, wheel.position, CentreRadius, scale);
    }

    private void SetVisible(bool on)
    {
        visible = on;
        if (canvas != null) canvas.enabled = on;
        if (!on) highlighted = -1;
    }

    private void Highlight(int expression)
    {
        if (expression == highlighted || cells == null) return;
        highlighted = expression;
        for (int i = 0; i < cells.Length; i++)
            cells[i].Back.color = cells[i].Expression == expression ? HighlightColor : cells[i].Normal;
    }

    // 열 때마다 내 캐릭터의 눈 그림으로 바꾼다(캐릭터를 바꿨을 수 있다). 눈이 없으면 그림을 숨기고 이름을 칸 가운데로.
    public void Refresh(EyeExpressionSetSO set)
    {
        if (cells == null) return;
        Texture2D atlas = set != null ? set.Atlas : null;
        float aspect = atlas != null && atlas.height > 0 ? atlas.width / (float)set.CellCount / atlas.height : 1f;
        for (int i = 0; i < cells.Length; i++)
        {
            Cell cell = cells[i];
            bool hasIcon = atlas != null;
            cell.Icon.gameObject.SetActive(hasIcon);
            if (hasIcon)
            {
                cell.Icon.texture = atlas;
                cell.Icon.uvRect = set.CellUv(cell.Expression);
                cell.IconRect.sizeDelta = new Vector2(cell.IconHeight * aspect, cell.IconHeight);
            }
            cell.NameRect.anchoredPosition = hasIcon ? new Vector2(0f, cell.NameYWithIcon) : Vector2.zero;
            cell.Name.text = WordKeep.Apply(EmoteWheelTextsSO.Name(cell.Expression));
        }
    }

    private void Build()
    {
        wheel = NewRect("Wheel", transform);
        wheel.anchorMin = wheel.anchorMax = wheel.pivot = new Vector2(0.5f, 0.5f);
        wheel.anchoredPosition = Vector2.zero;
        wheel.sizeDelta = Vector2.one * (OuterRadius * 2f);

        Sprite disc = UiSoftSprites.Disc;
        Disc("Rim", wheel, OuterRadius + RimWidth, RimColor, disc);

        cells = new Cell[EmoteWheelLayout.Sectors.Length + 1];
        for (int i = 0; i < EmoteWheelLayout.Sectors.Length; i++)
        {
            int e = EmoteWheelLayout.Sectors[i];
            Image back = Disc("Sector_" + (EyeExpression)e, wheel, OuterRadius, SectorColor, disc);
            back.type = Image.Type.Filled;
            back.fillMethod = Image.FillMethod.Radial360;
            back.fillOrigin = (int)Image.Origin360.Right;
            back.fillClockwise = false;
            back.fillAmount = EmoteWheelLayout.SectorDegrees / 360f;
            back.rectTransform.localEulerAngles = new Vector3(0f, 0f, EmoteWheelLayout.StartAngle(e));
            cells[i] = Content(e, back, SectorColor, IconHeight, NameSize,
                EmoteWheelLayout.CentreOffset(e, (OuterRadius + CentreRadius) * 0.5f));
        }

        // 칸 사이 선(가운데 원이 안쪽을 덮는다)
        foreach (float angle in new[] { EmoteWheelLayout.HappyStart, EmoteWheelLayout.AngryStart, EmoteWheelLayout.SadStart })
        {
            RectTransform line = NewRect("Divider", wheel);
            line.pivot = new Vector2(0f, 0.5f);
            line.anchorMin = line.anchorMax = new Vector2(0.5f, 0.5f);
            line.anchoredPosition = Vector2.zero;
            line.sizeDelta = new Vector2(OuterRadius, RimWidth);
            line.localEulerAngles = new Vector3(0f, 0f, angle);
            var img = line.gameObject.AddComponent<Image>();
            img.color = RimColor;
            img.raycastTarget = false;
        }

        Disc("CentreRim", wheel, CentreRadius + RimWidth, RimColor, disc);
        Image centre = Disc("Centre", wheel, CentreRadius, CentreColor, disc);
        cells[cells.Length - 1] = Content((int)EyeExpression.Default, centre, CentreColor, CentreIconHeight, CentreNameSize, Vector2.zero);

        // 이름·그림은 칸 바탕보다 위에
        for (int i = 0; i < cells.Length; i++) cells[i].IconRect.parent.SetAsLastSibling();
        Refresh(null);
    }

    private Cell Content(int expression, Image back, Color normal, float iconHeight, float nameSize, Vector2 centre)
    {
        RectTransform holder = NewRect("Cell_" + (EyeExpression)expression, wheel);
        holder.anchorMin = holder.anchorMax = new Vector2(0.5f, 0.5f);
        holder.anchoredPosition = centre;
        holder.sizeDelta = new Vector2(iconHeight * 2f, iconHeight + nameSize * 1.4f);

        RectTransform iconRect = NewRect("Eyes", holder);
        iconRect.anchorMin = iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.anchoredPosition = new Vector2(0f, nameSize * 0.6f);
        iconRect.sizeDelta = new Vector2(iconHeight, iconHeight);
        var icon = iconRect.gameObject.AddComponent<RawImage>();
        icon.raycastTarget = false;

        RectTransform nameRect = NewRect("Name", holder);
        nameRect.anchorMin = nameRect.anchorMax = new Vector2(0.5f, 0.5f);
        nameRect.pivot = new Vector2(0.5f, 0.5f);
        nameRect.sizeDelta = new Vector2(iconHeight * 2f, nameSize * 1.4f);
        var label = nameRect.gameObject.AddComponent<TextMeshProUGUI>();
        ApplyFont(label);
        label.fontSize = nameSize;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.raycastTarget = false;

        return new Cell
        {
            Expression = expression, Back = back, Icon = icon, IconRect = iconRect, NameRect = nameRect, Name = label,
            Normal = normal, IconHeight = iconHeight, NameYWithIcon = iconRect.anchoredPosition.y - iconHeight * 0.5f - nameSize * 0.55f,
        };
    }

    // 나무 스킨 글꼴·크림 글자. 스킨이 없으면 씬에서 쓰는 글꼴(한글 포함)을 따른다.
    private static void ApplyFont(TMP_Text text)
    {
        if (HudWood.Available)
        {
            HudWood.Text(text);
            return;
        }
        TMP_Text sample = FindFirstObjectByType<TMP_Text>();
        if (sample != null && sample != text && sample.font != null) text.font = sample.font;
        text.color = HudWood.TextColor;
    }

    private static Image Disc(string name, RectTransform parent, float radius, Color color, Sprite sprite)
    {
        RectTransform rt = NewRect(name, parent);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = Vector2.one * (radius * 2f);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    private static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }
}
