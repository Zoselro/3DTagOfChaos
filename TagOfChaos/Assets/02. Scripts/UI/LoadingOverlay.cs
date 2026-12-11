// using Photon.Pun; // §115 S7
// using Photon.Realtime; // §115 S7
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TagOfChaos.Networking;

// 판 시작 로딩 화면(Request1009Plan.md §73 L5). 방이 맵으로 옮겨 가는 동안 화면 전체를 가리고 진행도를 보여 준다 — 예전에는 멈춘
// 대기실 화면이 그대로 남아 "씬 이동이 느림"으로 보였다. 맵에 들어온 뒤 준비 단계에서 아직 안 온 사람이 있으면 위쪽에
// "다른 참가자를 기다리는 중 (3/4)"을 띄운다(방장이 모두 오면 준비 시간을 시작한다, RoomLifecycleWatcher).
// Request1211(Request1202Plan.md 11장): 갈 곳의 그림을 화면 가득(비율이 다르면 확대해서 자름), 가운데 아래에
// "Loading....(n %)"와 둥근 진행 바. 그림 고르기는 LoadingArt, 문구 형식은 LoadingCaption.
public class LoadingOverlay : MonoBehaviour
{
    private const float RefreshSeconds = 0.25f;
    private const string RoundSpritePath = "UI/Button/Grey_Circle"; // 둥근 그림(테두리를 반지름으로 잘라 둥근 바로 쓴다)
    private const float BarWidthRatio = 0.4f;
    private const float BarHeight = 16f;
    private const float BarBottom = 72f;
    private const float CaptionHeight = 56f;
    private const float PlatePadX = 28f;     // 받침이 바 양옆으로 나오는 폭
    private const float PlatePadBottom = 14f;
    private const float PlatePadTop = 2f;
    private const float PlateRadius = 22f;
    private static readonly Color PlateColor = new Color(0f, 0f, 0f, 0.4f);      // 문구·바 뒤 반투명 받침(밝은 그림에서도 읽히게)
    private static readonly Color TrackColor = new Color(1f, 1f, 1f, 0.3f);      // 받침 위에서 구분되는 밝은 바 바탕
    private const float CaptionOutline = 0.2f;                                   // VoiceRecorderPanel과 같은 검은 외곽선
    private static readonly Color32 CaptionOutlineColor = new Color32(0, 0, 0, 204);
    private const float FollowRate = 8f;     // 진행 바가 실제 값을 따라가는 빠르기(초당 남은 거리 비율)
    private const float FollowMinSpeed = 0.5f; // 남은 거리가 작아도 최소 이만큼(초당)은 움직인다

    private static LoadingOverlay instance;
    private GameObject fullScreen;
    private TextMeshProUGUI fullText;
    private GameObject banner;
    private TextMeshProUGUI bannerText;
    private Image art;
    private AspectRatioFitter artFitter;
    private GameObject progressGroup;
    private TextMeshProUGUI caption;
    private Material captionMaterial;
    private Sprite roundSprite; // Sprite.Create로 만든 것 — OnDestroy에서 해제
    private Slider bar;
    private float nextRefresh;
    private bool fontApplied;
    private bool artChosen;
    private bool artFromLoad; // 씬 불러오기로 고른 그림(꺼질 때까지 유지). 방장 기다림으로 고른 그림은 불러오기가 시작되면 다시 고른다.
    private bool showingProgress;
    private float shownProgress;
    private int shownPercent = -1;
    private int shownDots = -1;

    public static bool WaitingHost => instance != null && instance.fullScreen != null && instance.fullScreen.activeSelf && RoundStartGate.Waiting(); // §108 시험
    public static bool Showing => instance != null && instance.fullScreen != null && instance.fullScreen.activeSelf; // 시험·로그용
    public static bool Waiting => instance != null && instance.banner != null && instance.banner.activeSelf;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject(nameof(LoadingOverlay), typeof(Canvas), typeof(CanvasScaler));
        DontDestroyOnLoad(go);
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 580; // 알림(ScreenToast 600) 아래
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        instance = go.AddComponent<LoadingOverlay>();
        instance.Build();
    }

    private void Build()
    {
        fullScreen = Panel("Loading", transform, Vector2.zero, Vector2.one, Vector2.zero, new Color(0.04f, 0.03f, 0.06f, 1f));
        BuildArt(fullScreen.transform);
        fullText = Label(fullScreen.transform, 40f);
        BuildProgress(fullScreen.transform);
        banner = Panel("Waiting", transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(760f, 56f), new Color(0f, 0f, 0f, 0.6f));
        ((RectTransform)banner.transform).anchoredPosition = new Vector2(0f, -160f);
        bannerText = Label(banner.transform, 26f);
        fullScreen.SetActive(false);
        banner.SetActive(false);
    }

    // 화면 가득 그림. 비율이 다르면 부모를 덮도록 확대하고 넘치는 가장자리는 화면 밖으로 잘린다.
    private void BuildArt(Transform parent)
    {
        var go = new GameObject("Art", typeof(RectTransform), typeof(Image), typeof(AspectRatioFitter));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        art = go.GetComponent<Image>();
        art.raycastTarget = false;
        art.enabled = false;
        artFitter = go.GetComponent<AspectRatioFitter>();
        artFitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        artFitter.aspectRatio = 16f / 9f;
    }

    // 가운데 아래: 문구 + 그 바로 아래 둥근 진행 바(손잡이 없음, 클릭 불가).
    private void BuildProgress(Transform parent)
    {
        progressGroup = new GameObject("Progress", typeof(RectTransform));
        progressGroup.transform.SetParent(parent, false);
        var groupRt = (RectTransform)progressGroup.transform;
        groupRt.anchorMin = Vector2.zero;
        groupRt.anchorMax = Vector2.one;
        groupRt.offsetMin = groupRt.offsetMax = Vector2.zero;

        WoodSkinSO skin = WoodSkinSO.Current;
        Color fillColor = skin != null ? skin.purple : new Color(0.72f, 0.32f, 1f, 0.9f);
        Sprite round = roundSprite = RoundSprite();

        // 문구와 바를 함께 덮는 둥근 받침(맨 뒤에 그려지도록 먼저 만든다)
        Image plate = Stretched("Plate", progressGroup.transform, round, PlateColor, PlateRadius);
        var plateRt = (RectTransform)plate.transform;
        plateRt.anchorMin = new Vector2(0.5f - BarWidthRatio * 0.5f, 0f);
        plateRt.anchorMax = new Vector2(0.5f + BarWidthRatio * 0.5f, 0f);
        plateRt.offsetMin = new Vector2(-PlatePadX, BarBottom - PlatePadBottom);
        plateRt.offsetMax = new Vector2(PlatePadX, BarBottom + BarHeight + 4f + CaptionHeight + PlatePadTop);

        var barGo = new GameObject("Bar", typeof(RectTransform), typeof(Slider));
        barGo.transform.SetParent(progressGroup.transform, false);
        var barRt = (RectTransform)barGo.transform;
        barRt.anchorMin = new Vector2(0.5f - BarWidthRatio * 0.5f, 0f);
        barRt.anchorMax = new Vector2(0.5f + BarWidthRatio * 0.5f, 0f);
        barRt.pivot = new Vector2(0.5f, 0f);
        barRt.sizeDelta = new Vector2(0f, BarHeight);
        barRt.anchoredPosition = new Vector2(0f, BarBottom);

        Image track = Stretched("Background", barRt, round, TrackColor, BarHeight * 0.5f);
        var fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(barRt, false);
        var areaRt = (RectTransform)fillArea.transform;
        areaRt.anchorMin = Vector2.zero;
        areaRt.anchorMax = Vector2.one;
        areaRt.offsetMin = areaRt.offsetMax = Vector2.zero;
        Image fill = Stretched("Fill", areaRt, round, fillColor, BarHeight * 0.5f);

        bar = barGo.GetComponent<Slider>();
        bar.fillRect = (RectTransform)fill.transform;
        bar.handleRect = null;
        bar.targetGraphic = track;
        bar.direction = Slider.Direction.LeftToRight;
        bar.minValue = 0f;
        bar.maxValue = 1f;
        bar.wholeNumbers = false;
        bar.interactable = false;
        bar.transition = Selectable.Transition.None;
        bar.navigation = new Navigation { mode = Navigation.Mode.None };
        bar.SetValueWithoutNotify(0f);

        caption = Label(progressGroup.transform, 36f);
        var capRt = (RectTransform)caption.transform;
        capRt.anchorMin = capRt.anchorMax = new Vector2(0.5f, 0f);
        capRt.pivot = new Vector2(0.5f, 0f);
        capRt.sizeDelta = new Vector2(900f, CaptionHeight);
        capRt.anchoredPosition = new Vector2(0f, BarBottom + BarHeight + 4f);
        caption.richText = true;
        caption.textWrappingMode = TextWrappingModes.NoWrap;
        OutlineCaption();

        progressGroup.SetActive(false);
    }

    // 외곽선은 지금 글꼴 머티리얼을 복사한 이 문구 전용 머티리얼에만 쓴다(공유 폰트 머티리얼은 그대로).
    // 글꼴이 바뀌면(ApplyFont) 새 글꼴 아틀라스로 다시 복사하고, 예전 복사본은 지운다.
    private void OutlineCaption()
    {
        Material source = caption.font != null ? caption.font.material : null;
        if (source == null) return;
        var outlined = new Material(source) { name = source.name + " (LoadingCaption)" };
        outlined.EnableKeyword(ShaderUtilities.Keyword_Outline);
        outlined.SetFloat(ShaderUtilities.ID_OutlineWidth, CaptionOutline);
        outlined.SetColor(ShaderUtilities.ID_OutlineColor, CaptionOutlineColor);
        caption.fontSharedMaterial = outlined;
        if (captionMaterial != null) Destroy(captionMaterial);
        captionMaterial = outlined;
    }

    private static Image Stretched(string name, Transform parent, Sprite sprite, Color color, float radius)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var img = go.GetComponent<Image>();
        img.raycastTarget = false;
        img.color = color;
        if (sprite != null)
        {
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = sprite.border.x / radius; // 모서리가 radius 픽셀인 둥근 모양
        }
        return img;
    }

    // UI 스킨의 둥근 그림을 반지름만큼 9칸으로 잘라 늘려도 끝이 둥근 바로 쓴다(원본 에셋 설정은 그대로).
    private static Sprite RoundSprite()
    {
        Sprite circle = Resources.Load<Sprite>(RoundSpritePath);
        if (circle == null) return null;
        Rect r = circle.rect;
        float radius = Mathf.Floor(Mathf.Min(r.width, r.height) * 0.5f);
        return Sprite.Create(circle.texture, r, new Vector2(0.5f, 0.5f), circle.pixelsPerUnit, 0, SpriteMeshType.FullRect,
            new Vector4(radius, radius, radius, radius));
    }

    private static GameObject Panel(string name, Transform parent, Vector2 min, Vector2 max, Vector2 size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.pivot = new Vector2(0.5f, min == max ? 1f : 0.5f);
        rt.sizeDelta = size;
        var img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = min != max; // 전체 화면일 때만 클릭을 막는다
        return go;
    }

    private static TextMeshProUGUI Label(Transform parent, float size)
    {
        var go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var t = go.GetComponent<TextMeshProUGUI>();
        t.fontSize = size;
        t.alignment = TextAlignmentOptions.Center;
        t.color = Color.white;
        t.raycastTarget = false;
        return t;
    }

    private void OnDestroy()
    {
        if (roundSprite != null) Destroy(roundSprite);
        if (captionMaterial != null) Destroy(captionMaterial);
        roundSprite = null;
        captionMaterial = null;
    }

    private void Update()
    {
        if (Time.unscaledTime >= nextRefresh)
        {
            nextRefresh = Time.unscaledTime + RefreshSeconds;
            Refresh();
        }
        if (showingProgress) AnimateProgress();
    }

    private void Refresh()
    {
        EscapeTextsSO texts = EscapeTextsSO.Current;

        bool sceneLoading = Net.Session.InRoom && PunSceneLoad.IsBusy;
        bool waitingHost = !sceneLoading && RoundStartGate.Waiting();   // §108 L2 판 시작 값이 올 때까지 로딩 화면을 그대로
        bool loading = sceneLoading || waitingHost;
        if (loading && (!artChosen || (sceneLoading && !artFromLoad))) ChooseArt(sceneLoading);
        else if (!loading && artChosen) ClearArt();
        if (sceneLoading)
        {
            ApplyFont();
            // AsyncOperation op = PunSceneLoad.Current;
            // int percent = op != null ? Mathf.RoundToInt(Mathf.Clamp01(op.progress / 0.9f) * 100f) : 0;
            // int percent = Mathf.RoundToInt(PunSceneLoad.Progress * 100f); // §115 S5
            // fullText.text = string.Format(texts.loadingMap, percent);
            if (!showingProgress) StartProgress();
        }
        else if (waitingHost)
        {
            ApplyFont();
            fullText.text = texts.waitingHostInfo;
        }
        if (!sceneLoading && showingProgress) StopProgress();
        if (fullText.gameObject.activeSelf != waitingHost) fullText.gameObject.SetActive(waitingHost);
        if (fullScreen.activeSelf != loading) fullScreen.SetActive(loading);

        int arrived = 0, total = 0;
        bool waiting = !loading && TryCountArrivals(out arrived, out total) && arrived < total;
        if (waiting)
        {
            ApplyFont();
            bannerText.text = string.Format(texts.waitingPlayers, arrived, total);
        }
        if (banner.activeSelf != waiting) banner.SetActive(waiting);
    }

    // 로딩 화면이 처음 뜰 때 한 번 고르고, 꺼질 때까지 유지한다(불러오기가 끝나 활성 씬이 바뀌어도, 방장 정보를 기다려도 같은 그림).
    // 씬을 불러오는 중이 아니라 처음부터 방장 정보만 기다리면 지금 씬(이미 들어온 맵)의 그림이다.
    private void ChooseArt(bool sceneLoading)
    {
        artChosen = true;
        artFromLoad = sceneLoading;
        string active = SceneManager.GetActiveScene().name;
        string path = sceneLoading ? LoadingArt.ForLoad(active, RoomSceneFollower.RoomScene()) : LoadingArt.ResourcePath(active);
        Sprite sprite = path != null ? Resources.Load<Sprite>(path) : null;
        art.sprite = sprite;
        art.enabled = sprite != null;
        if (sprite != null) artFitter.aspectRatio = sprite.rect.width / sprite.rect.height;
    }

    private void ClearArt()
    {
        artChosen = false;
        artFromLoad = false;
        art.sprite = null; // 그림 참조를 놓아 다음 씬 전환 때 내려갈 수 있게
        art.enabled = false;
    }

    private void StartProgress()
    {
        showingProgress = true;
        shownProgress = 0f;
        shownPercent = shownDots = -1;
        bar.SetValueWithoutNotify(0f);
        progressGroup.SetActive(true);
        AnimateProgress();
    }

    private void StopProgress()
    {
        showingProgress = false;
        progressGroup.SetActive(false);
    }

    // 바는 실제 진행률을 부드럽게 따라가고, 숫자는 바와 같은 값을 쓴다. 글자는 숫자·점이 바뀔 때만 다시 만든다.
    private void AnimateProgress()
    {
        float target = Mathf.Clamp01(PunSceneLoad.Progress);
        float dt = Time.unscaledDeltaTime;
        float step = Mathf.Max(FollowMinSpeed * dt, Mathf.Abs(target - shownProgress) * FollowRate * dt);
        shownProgress = Mathf.MoveTowards(shownProgress, target, step);
        bar.SetValueWithoutNotify(shownProgress);

        int percent = LoadingCaption.Percent(shownProgress);
        int dots = LoadingCaption.DotsAt(Time.unscaledTime);
        if (percent == shownPercent && dots == shownDots) return;
        shownPercent = percent;
        shownDots = dots;
        caption.text = LoadingCaption.Format(dots, percent);
    }

    // 맵(대기실·로비가 아닌 방 씬)의 준비 단계에서 몇 명이 들어왔는지. 기다림이 끝났으면(MaxArrivalWait) false.
    private static bool TryCountArrivals(out int arrived, out int total)
    {
        arrived = total = 0;
        if (!Net.Session.InRoom || GamePhaseState.Current != GamePhase.Prepare) return false;
        string map = SceneManager.GetActiveScene().name;
        if (map == SceneNames.GameLobby || map == SceneNames.Lobby || map != RoomSceneFollower.RoomScene()) return false;
        if (Time.timeSinceLevelLoad >= RoomLifecycleWatcher.MaxArrivalWait) return false;
        // foreach (NetPlayer p in NetPlayer.All)
        // {
        //     total++;
        //     if (RoomState.LoadedScene(p) == map) arrived++;
        // }
        ArrivalCount count = ArrivalCensus.Count(NetArrivalView.Instance, map); // Request1127 5부: 나 = 내 화면의 사실, 남 = 직접 알림 → 공유 상태
        arrived = count.Arrived;
        total = count.Total;
        return true;
    }

    // 씬에서 쓰는 글꼴(한글 포함)을 따른다(ScreenToast와 같은 방식).
    private void ApplyFont()
    {
        if (fontApplied) return;
        TMP_Text sample = FindFirstObjectByType<TMP_Text>();
        if (sample == null || sample == fullText || sample == bannerText || sample == caption || sample.font == null) return;
        fullText.font = bannerText.font = caption.font = sample.font;
        OutlineCaption();
        fontApplied = true;
    }
}
