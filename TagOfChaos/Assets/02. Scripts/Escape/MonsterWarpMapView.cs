using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Request1009Plan.md §106 W3 — 술래 T 순간이동 지도. 구워 둔 맵 그림(MinimapCatalogSO) 위에 재료 건물마다 재료 그림·이름·고를 번호, 재료를 넣었으면 ✓,
// 내 위치는 빨간 화살표(북 = 위 고정, 화살표가 바라보는 방향으로 돈다). 지하가 있는 맵(진저브레드)은 지상·지하 두 판을 나란히.
// 고르기·순간이동은 MonsterWarpPresenter가 한다(이 뷰는 그리기와 클릭한 건물 찾기만 — 캡슐화).
// 구운 지도가 없으면 예전처럼 건물 + 나를 담는 사각형에 맞춘다(FitBoundsProjection — 다형성).
public sealed class MonsterWarpMapView
{
    public const float PanelSize = 640f;
    private const float TitleHeight = 56f, Gap = 16f;

    private readonly RectTransform root;
    private readonly List<RectTransform> panels = new List<RectTransform>();
    private readonly WarpBuildingMarker[] markers;
    private readonly Image me;
    private readonly MinimapCatalogSO.Entry entry;
    private readonly IMapProjection baked;

    public MonsterWarpMapView(Transform parent, string mapName, int buildingCount)
    {
        entry = MinimapCatalogSO.Current != null ? MinimapCatalogSO.Current.For(mapName) : null;
        if (entry != null) baked = new BakedMinimapProjection(entry.WorldMin, entry.WorldSize);
        int layerCount = entry != null ? entry.Layers.Count : 1;
        float width = layerCount * PanelSize + (layerCount - 1) * Gap + 24f;

        var canvasGo = new GameObject("WarpMapCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasGo.transform.SetParent(parent, false);
        var canvas = canvasGo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 60;
        var scaler = canvasGo.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920f, 1080f); scaler.matchWidthOrHeight = 0.5f;
        root = EscapeHud.NewRect("WarpMap", canvasGo.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, PanelSize + TitleHeight + 24f));
        Image bg = root.gameObject.AddComponent<Image>(); bg.sprite = EscapeHud.WhiteSprite(); bg.color = new Color(0.12f, 0.08f, 0.16f, 0.92f); bg.raycastTarget = false;
        TMP_Text title = EscapeHud.NewText("Title", root, 22f, TextAlignmentOptions.Center);
        title.rectTransform.anchorMin = new Vector2(0f, 1f); title.rectTransform.anchorMax = new Vector2(1f, 1f);
        title.rectTransform.offsetMin = new Vector2(8f, -TitleHeight); title.rectTransform.offsetMax = new Vector2(-8f, -8f);
        title.text = EscapeTextsSO.Current.warpTitle;

        for (int l = 0; l < layerCount; l++)
        {
            float x = -width * 0.5f + 12f + PanelSize * 0.5f + l * (PanelSize + Gap);
            RectTransform panel = EscapeHud.NewRect("Layer" + l, root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, -TitleHeight * 0.5f + 6f), new Vector2(PanelSize, PanelSize));
            if (entry != null)
            {
                RawImage img = panel.gameObject.AddComponent<RawImage>(); img.texture = entry.Layers[l].Image; img.raycastTarget = false; img.color = new Color(0.88f, 0.88f, 0.9f, 1f);   // 조금 눌러 표시가 돋보이게
                string label = LayerLabel(entry.Layers[l].Label);
                if (label.Length > 0)
                {
                    TMP_Text tag = EscapeHud.NewText("Tag", panel, 20f, TextAlignmentOptions.TopLeft);
                    tag.rectTransform.anchorMin = Vector2.zero; tag.rectTransform.anchorMax = Vector2.one;
                    tag.rectTransform.offsetMin = new Vector2(10f, 0f); tag.rectTransform.offsetMax = new Vector2(0f, -6f);
                    tag.text = label;
                }
            }
            else
            {
                Image fill = panel.gameObject.AddComponent<Image>(); fill.sprite = EscapeHud.WhiteSprite(); fill.color = new Color(0.18f, 0.13f, 0.24f, 1f); fill.raycastTarget = false;
            }
            panels.Add(panel);
        }

        markers = new WarpBuildingMarker[buildingCount];
        for (int i = 0; i < buildingCount; i++) markers[i] = new WarpBuildingMarker(panels[0], i);
        me = EscapeHud.NewImage("Me", panels[0], new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30f, 30f));
        me.sprite = ArrowSprite(); me.color = new Color(1f, 0.25f, 0.25f, 1f);
    }

    public bool HasBakedMap => entry != null;
    public int LayerCount => panels.Count;

    public void SetVisible(bool on) => root.gameObject.SetActive(on);

    public void Destroy()
    {
        if (root != null) Object.Destroy(root.parent.gameObject);
    }

    // buildings[i] = (수리 자리, 활성, 재료, 넣었는가). meWorld/meYaw = 내 위치·바라보는 방향(도).
    public void Refresh(IReadOnlyList<WarpBuildingInfo> buildings, Vector3? meWorld, float meYaw)
    {
        var fitPoints = new List<Vector3>();
        if (baked == null) { foreach (WarpBuildingInfo b in buildings) fitPoints.Add(b.Position); if (meWorld.HasValue) fitPoints.Add(meWorld.Value); }
        IMapProjection projection = baked ?? new FitBoundsProjection(fitPoints);

        for (int i = 0; i < markers.Length; i++)
        {
            bool show = i < buildings.Count && buildings[i].Active;
            if (!show) { markers[i].Hide(); continue; }
            WarpBuildingInfo b = buildings[i];
            RectTransform panel = PanelFor(b.Position.y);
            markers[i].Show(panel, ToPanel(projection, b.Position), b.Material, i + 1, b.Repaired);
        }
        if (meWorld.HasValue)
        {
            me.gameObject.SetActive(true);
            RectTransform panel = PanelFor(meWorld.Value.y);
            if (me.rectTransform.parent != panel) me.rectTransform.SetParent(panel, false);
            me.rectTransform.anchoredPosition = ToPanel(projection, meWorld.Value);
            me.rectTransform.localEulerAngles = new Vector3(0f, 0f, -meYaw);   // 북 = 위, 시계 방향 = 동
            me.rectTransform.SetAsLastSibling();
        }
        else me.gameObject.SetActive(false);
    }

    // 마우스 아래 건물 번호(0부터), 없으면 -1.
    public int MarkerUnderMouse(Vector2 screen)
    {
        for (int i = 0; i < markers.Length; i++) if (markers[i].Contains(screen)) return i;
        return -1;
    }

    private RectTransform PanelFor(float y) => entry != null ? panels[Mathf.Clamp(entry.LayerOf(y), 0, panels.Count - 1)] : panels[0];

    // 0~1 → 판 가운데 기준 픽셀(판 밖이면 가장자리 안쪽으로 붙인다).
    public static Vector2 ToPanel(IMapProjection projection, Vector3 world)
    {
        Vector2 uv = projection.ToMap01(world);
        uv.x = Mathf.Clamp(uv.x, 0.03f, 0.97f); uv.y = Mathf.Clamp(uv.y, 0.03f, 0.97f);
        return (uv - new Vector2(0.5f, 0.5f)) * PanelSize;
    }

    private static string LayerLabel(string key) =>
        key == "surface" ? EscapeTextsSO.Current.minimapSurface : key == "underground" ? EscapeTextsSO.Current.minimapUnderground : string.Empty;

    private static Sprite arrow;
    private static Sprite ArrowSprite()
    {
        if (arrow != null) return arrow;
        const int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                // 위를 가리키는 화살표: 꼭짓점 (32, 60), 밑변 y = 6, 가운데가 파인 모양
                float half = (60f - y) / 54f * 28f;
                bool inTri = y >= 6 && y <= 60 && Mathf.Abs(x - 31.5f) <= half;
                bool notch = y < 24 && Mathf.Abs(x - 31.5f) < (24 - y) * 0.9f;
                px[y * n + x] = inTri && !notch ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
            }
        tex.SetPixels32(px); tex.Apply();
        arrow = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        return arrow;
    }
}

// 지도에 그릴 건물 하나(뷰가 받는 값 — EscapeState를 모르게).
public readonly struct WarpBuildingInfo
{
    public readonly Vector3 Position;
    public readonly bool Active;
    public readonly ItemSO Material;
    public readonly bool Repaired;
    public WarpBuildingInfo(Vector3 position, bool active, ItemSO material, bool repaired) { Position = position; Active = active; Material = material; Repaired = repaired; }
}

// 재료 건물 표시 하나: 테두리(넣었으면 초록) + 재료 그림 + 번호 + 이름(넣었으면 ✓). 스스로 갱신한다.
public sealed class WarpBuildingMarker
{
    public const float Size = 76f;
    private static readonly Color Waiting = new Color(0.95f, 0.7f, 0.25f, 0.95f), Done = new Color(0.35f, 0.8f, 0.45f, 0.95f);
    private readonly RectTransform rect;
    private readonly Image ring, icon, plate;
    private readonly TMP_Text number, label;

    public WarpBuildingMarker(RectTransform parent, int index)
    {
        rect = EscapeHud.NewRect("B" + (index + 1), parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Size, Size));
        ring = rect.gameObject.AddComponent<Image>(); ring.sprite = EscapeHud.WhiteSprite(); ring.raycastTarget = false;
        Image inner = EscapeHud.NewImage("Inner", rect, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Size - 8f, Size - 8f));
        inner.color = new Color(0.1f, 0.07f, 0.13f, 0.9f);
        icon = EscapeHud.NewImage("Icon", rect, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(Size - 16f, Size - 16f));
        icon.preserveAspect = true;
        Image badge = EscapeHud.NewImage("Badge", rect, new Vector2(0f, 1f), new Vector2(9f, -9f), new Vector2(26f, 26f));
        badge.color = new Color(0.1f, 0.07f, 0.13f, 0.95f);
        number = EscapeHud.NewText("Num", badge.rectTransform, 19f, TextAlignmentOptions.Center);
        number.rectTransform.anchorMin = Vector2.zero; number.rectTransform.anchorMax = Vector2.one;
        number.rectTransform.offsetMin = Vector2.zero; number.rectTransform.offsetMax = Vector2.zero;
        // 이름 밑판(밝은 지도 — 하늘 빵집의 흰 구름 — 위에서도 글자가 보이게)
        plate = EscapeHud.NewImage("NamePlate", rect, new Vector2(0.5f, 0f), new Vector2(0f, -16f), new Vector2(120f, 24f));
        plate.color = new Color(0.08f, 0.05f, 0.11f, 0.82f);
        label = EscapeHud.NewText("Name", rect, 17f, TextAlignmentOptions.Center);
        label.rectTransform.anchorMin = new Vector2(0.5f, 0f); label.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        label.rectTransform.sizeDelta = new Vector2(220f, 24f); label.rectTransform.anchoredPosition = new Vector2(0f, -16f);
        Hide();
    }

    public int Number { get; private set; }
    public bool Visible => rect.gameObject.activeSelf;

    public void Show(RectTransform panel, Vector2 at, ItemSO material, int buildingNumber, bool repaired)
    {
        if (rect.parent != panel) rect.SetParent(panel, false);
        rect.gameObject.SetActive(true);
        rect.anchoredPosition = at;
        Number = buildingNumber;
        ring.color = repaired ? Done : Waiting;
        Sprite s = material != null ? material.Icon : null;
        icon.sprite = s != null ? s : EscapeHud.WhiteSprite();
        icon.color = s != null ? Color.white : material != null ? material.Tint : new Color(0.5f, 0.5f, 0.55f);
        number.text = buildingNumber.ToString();
        string name = material != null ? material.DisplayName : EscapeTextsSO.Current.unknownMaterial;
        label.text = MonsterRequirementView.Label(name, repaired);   // §103.1과 같은 표기(넣었으면 ✓)
        plate.rectTransform.sizeDelta = new Vector2(label.GetPreferredValues(label.text).x + 14f, 24f);
    }

    public void Hide() => rect.gameObject.SetActive(false);

    public bool Contains(Vector2 screen) => Visible && RectTransformUtility.RectangleContainsScreenPoint(rect, screen, null);
}
