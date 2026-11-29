// using Photon.Pun; // §115 S7
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TagOfChaos.Networking;
using System.Collections.Generic;

// 대기실(GameLobbyScene)의 목소리 녹음(§25.3.1 R2, §26 H11). 판이 시작되기 전까지 몇 번이든 다시 녹음할 수 있고 마지막 녹음을 쓴다.
// §109 R4: "목소리 녹음(5초)" 버튼은 없앴다 — 손에 든 접착 녹음기로 왼쪽 클릭을 누르고 있는 동안 녹음한다(LobbyToolHolder, R8).
// 이 패널은 "들어보기" 버튼 + 녹음 상태 문구(녹음 중… n초 / 녹음 취소 / 완료) + 녹음이 없을 때 방법 안내 한 줄을 그린다.
// 녹음 순서 자체는 VoiceRecordingSession(마이크·음성 채팅 양보·저장). 대기실에 들어올 때마다 내 녹음을 비운다(§109 R9).
// 방장이 판을 시작하면 숨긴다(§26 H3). 씬을 고치지 않도록 대기실에 들어올 때 코드로 만든다. 문구는 EscapeTextsSO.
public class VoiceRecorderPanel : MonoBehaviour
{
    // private Text listenLabel, statusLabel, hintLabel;
    private TMP_Text listenLabel, statusLabel, hintLabel; // Request1127 12부 L6: 게임 글꼴(TMP)로
    private Button listenButton;
    private Canvas canvas;
    private AudioSource preview;
    private string flash; private float flashUntil;

    private static VoiceRecorderPanel instance;
    public static bool IsRecording => VoiceRecordingSession.IsRecording; // VoiceChat이 본다(녹음 중에는 마이크를 놓음)

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != SceneNames.GameLobby || FindFirstObjectByType<VoiceRecorderPanel>() != null) return;
        LobbyVoiceReset.OnEnterLobby(); // §109 R9
        var go = new GameObject(nameof(VoiceRecorderPanel));
        go.AddComponent<VoiceRecorderPanel>();
        go.AddComponent<LobbyRecorderBootstrap>(); // §109 R2·R7 손 녹음기 + N1 안내
    }

    private void Awake()
    {
        instance = this;
        canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        gameObject.AddComponent<GraphicRaycaster>();

        listenButton = NewButton("ListenVoice", new Vector2(24f, 24f), new Vector2(170f, 56f), Listen);
        // listenLabel = listenButton.GetComponentInChildren<Text>();
        // hintLabel = NewText("RecordHint", new Vector2(0f, 0f), new Vector2(24f, 88f), new Vector2(560f, 36f), 22, TextAnchor.MiddleLeft);
        // statusLabel = NewText("RecordStatus", new Vector2(0.5f, 0f), new Vector2(-300f, 150f), new Vector2(600f, 56f), 34, TextAnchor.MiddleCenter);
        listenLabel = listenButton.GetComponentInChildren<TMP_Text>();
        // Request1127 12부 O2: 녹음 안내는 "들어보기" 버튼 오른쪽 — 위쪽 채팅 칸(화면 y 90부터)과 겹치지 않게
        hintLabel = NewText("RecordHint", new Vector2(0f, 0f), new Vector2(210f, 34f), new Vector2(560f, 36f), 22, TextAlignmentOptions.MidlineLeft);
        statusLabel = NewText("RecordStatus", new Vector2(0.5f, 0f), new Vector2(-300f, 150f), new Vector2(600f, 56f), 34, TextAlignmentOptions.Center);
        preview = gameObject.AddComponent<AudioSource>();
        preview.playOnAwake = false;
        preview.spatialBlend = 0f;
        VoiceRecordingSession.Current.Finished += OnFinished;
        VoiceRecordingSession.Current.Cancelled += OnCancelled;
        ShowIdle();
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
        VoiceRecordingSession.Current.Finished -= OnFinished;
        VoiceRecordingSession.Current.Cancelled -= OnCancelled;
        if (VoiceRecordingSession.IsRecording) VoiceRecordingSession.Current.Cancel();
    }

    private void OnFinished() { Flash(EscapeTextsSO.Current.lobbyRecordDone); ShowIdle(); }
    private void OnCancelled() { Flash(EscapeTextsSO.Current.lobbyRecordCancelled); ShowIdle(); }
    private void Flash(string text) { flash = text; flashUntil = Time.unscaledTime + 1.2f; }

    private TMP_Text NewText(string name, Vector2 anchor, Vector2 pos, Vector2 size, float fontSize, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        var rt = (RectTransform)go.transform;
        rt.SetParent(transform, false);
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = Vector2.zero;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var t = go.GetComponent<TextMeshProUGUI>();
        Styled(t, fontSize, align);
        return t;
    }

    // 다른 화면과 같은 게임 글꼴 + 검은 외곽선(예전 Outline과 같은 느낌)
    private static void Styled(TextMeshProUGUI t, float fontSize, TextAlignmentOptions align)
    {
        if (TMP_Settings.defaultFontAsset != null) t.font = TMP_Settings.defaultFontAsset;
        t.fontSize = fontSize;
        t.alignment = align;
        t.color = Color.white;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.outlineWidth = 0.2f;
        t.outlineColor = new Color32(0, 0, 0, 204);
        t.text = string.Empty; // 예전 Text처럼 빈 글자로 시작(null 아님)
    }

    // private Text NewText(string name, Vector2 anchor, Vector2 pos, Vector2 size, int fontSize, TextAnchor align)
    // {
    //     var go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Outline));
    //     var rt = (RectTransform)go.transform;
    //     rt.SetParent(transform, false);
    //     rt.anchorMin = rt.anchorMax = anchor;
    //     rt.pivot = Vector2.zero;
    //     rt.anchoredPosition = pos;
    //     rt.sizeDelta = size;
    //     var t = go.GetComponent<Text>();
    //     t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    //     t.fontSize = fontSize;
    //     t.alignment = align;
    //     t.color = Color.white;
    //     t.raycastTarget = false;
    //     go.GetComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.8f);
    //     return t;
    // }

    private Button NewButton(string name, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction onClick)
    {
        var buttonGo = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        var rt = (RectTransform)buttonGo.transform;
        rt.SetParent(transform, false);
        rt.anchorMin = rt.anchorMax = Vector2.zero;
        rt.pivot = Vector2.zero;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        // buttonGo.GetComponent<Image>().color = new Color(0.15f, 0.1f, 0.2f, 0.85f);
        Image bg = buttonGo.GetComponent<Image>();
        WoodSkinSO skin = WoodSkinSO.Current; // Request1127 13부: 대기실 나무 버튼(없으면 예전 보라 상자)
        if (skin != null && skin.button != null) { bg.sprite = skin.button; bg.type = Image.Type.Sliced; bg.pixelsPerUnitMultiplier = skin.smallButtonPpu; bg.color = Color.white; }
        else bg.color = new Color(0.15f, 0.1f, 0.2f, 0.85f);
        var button = buttonGo.GetComponent<Button>();
        button.onClick.AddListener(onClick);

        // var textGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
        // ... label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); label.fontSize = 24; (Request1127 12부 L6 전)
        var textGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        var trt = (RectTransform)textGo.transform;
        trt.SetParent(rt, false);
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
        Styled(textGo.GetComponent<TextMeshProUGUI>(), 24f, TextAlignmentOptions.Center);
        return button;
    }

    private void ShowIdle()
    {
        EscapeTextsSO t = EscapeTextsSO.Current;
        listenLabel.text = t.listenVoice;
        listenButton.interactable = VoiceStore.HasLocal && !VoiceRecordingSession.IsRecording;
        hintLabel.text = t.lobbyRecordHold;
        hintLabel.enabled = !VoiceStore.HasLocal; // 녹음이 없을 때만 방법 안내
    }

    // 마이크 주파수로 녹음한 것을 VoiceStore 주파수(8 kHz)로 줄인다 — 구간 평균(소리가 거칠어지지 않게).
    public static float[] Downsample(float[] source, int sourceRate, int targetRate)
    {
        if (source == null || sourceRate <= targetRate) return source;
        int length = (int)((long)source.Length * targetRate / sourceRate);
        var result = new float[length];
        double step = (double)sourceRate / targetRate;
        for (int i = 0; i < length; i++)
        {
            int from = (int)(i * step), to = Mathf.Min(source.Length, (int)((i + 1) * step));
            float sum = 0f;
            for (int k = from; k < to; k++) sum += source[k];
            result[i] = to > from ? sum / (to - from) : 0f;
        }
        return result;
    }

    private void Listen()
    {
        if (VoiceRecordingSession.IsRecording || !VoiceStore.HasLocal || NetPlayer.Local == null) return;
        AudioClip clip = VoiceStore.ClipFor(Net.Session.LocalSlot());
        if (clip == null) return;
        preview.clip = clip;
        preview.Play();
    }

    private void Update()
    {
        // 방장이 판을 시작하면(준비 끝 시각이 기록되면) 숨긴다 — 대기실에서만 녹음한다(§26 H3).
        bool started = RoomState.TryGetDouble(NetKeys.PrepareEndTime, out _);
        if (canvas.enabled == started) canvas.enabled = !started;
        VoiceRecordingSession session = VoiceRecordingSession.Current;
        session.Tick();
        if (VoiceRecordingSession.IsRecording)
        {
            if (preview.isPlaying) preview.Stop();
            listenButton.interactable = false;
            statusLabel.text = string.Format(EscapeTextsSO.Current.lobbyRecordingLeft, Mathf.CeilToInt(session.SecondsLeft));
            statusLabel.color = new Color(1f, 0.35f, 0.35f);
        }
        else if (Time.unscaledTime < flashUntil) { statusLabel.text = flash; statusLabel.color = Color.white; }
        // else if (statusLabel.text.Length > 0) { statusLabel.text = ""; ShowIdle(); }
        else if (!string.IsNullOrEmpty(statusLabel.text)) { statusLabel.text = string.Empty; ShowIdle(); } // TMP 글자는 처음에 null일 수 있다
    }

    // 작게 녹음된 목소리를 키운다: 가장 큰 소리가 TargetPeak가 되도록(최대 MaxGain배). 거의 무음이면 그대로(잡음만 커지지 않게).
    private const float TargetPeak = 0.85f;
    private const float MaxGain = 12f;
    private const float SilencePeak = 0.004f;

    public static float[] Normalize(float[] samples)
    {
        if (samples == null) return null;
        float peak = InputDevicePage.Peak(samples);
        if (peak < SilencePeak) return samples;
        float gain = Mathf.Min(MaxGain, TargetPeak / peak);
        for (int i = 0; i < samples.Length; i++) samples[i] = Mathf.Clamp(samples[i] * gain, -1f, 1f);
        return samples;
    }

    public static float[] Mono(float[] interleaved, int channels)
    {
        var mono = new float[interleaved.Length / channels];
        for (int i = 0; i < mono.Length; i++) mono[i] = interleaved[i * channels];
        return mono;
    }

    // 자동 검증용: 녹음 없이 이미 녹음한 것처럼(짧은 소리).
    public static void EditorFakeRecording()
    {
        var samples = new float[VoiceStore.SampleRate];
        for (int i = 0; i < samples.Length; i++) samples[i] = 0.2f * Mathf.Sin(i * 0.15f);
        VoiceStore.SetLocal(samples);
        if (NetPlayer.Local != null)
            Net.State.SetPlayer(Net.Session.Local, new NetProps { { NetKeys.HasVoice, true } });
        if (instance != null) instance.ShowIdle();
    }
}
