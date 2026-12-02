using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using TagOfChaos.Networking;

// 거리 음성 채팅(Request1009Plan.md §26 H11). VoiceChatSettingsSO가 켠 씬(지금은 GameLobbyScene)에 들어가면 음성 서비스를 만들고, 씬을 나가면 없앤다.
// §115 S6: 음성 자체는 감싸는 층 IVoiceService — Photon 방식이면 Photon Voice(PhotonVoiceService, 개발 빌드), Steam 방식이면 Steam 음성
// (SteamVoiceService, 출시 빌드). 이 클래스는 어느 쪽이든 같은 화면 쪽만 맡는다:
// 보내기: 누르면서 말하기(키 = KeyBindings.PushToTalk) / 항상 말하기(VoiceChatSettings). 녹음기(VoiceRecorderPanel)가 녹음하는 동안은
// 마이크를 놓고 보내지 않으며, 들어오는 음성도 끈다(같은 마이크를 두 곳에서 열 수 없고, 남의 목소리가 녹음에 섞이지 않게).
// 말하는 사람마다 소리(3D)가 생기고 매 프레임 그 사람 캐릭터 머리 위치로 옮긴다.
// Request1202 #6: 듣는 범위는 VoiceAudience(산 사람끼리 거리 음성, 사망·탈출자끼리 2D 전체 대화, 사망·탈출자의 말은 산 사람에게 안 들림).
public class VoiceChat : MonoBehaviour
{
    private static VoiceChat instance;
    private IVoiceService voice;
    private GameObject speakerTemplate;
    private bool pausedForRecording;

    public static bool IsActive => instance != null;
    // 이 클라이언트가 지금 마이크를 쓰고 있는지(설정 창 소리 막대가 이 값을 쓴다).
    public static bool IsCapturing => instance != null && instance.voice != null && instance.voice.IsCapturing;
    public static float InputLevel => IsCapturing ? instance.voice.InputLevel : 0f;
    public static string ServiceName => instance != null && instance.voice != null ? instance.voice.GetType().Name : null; // 시험·로그용

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    // 실행 옵션 -novoice: 음성 채팅을 켜지 않는다(§73.11 — 한 PC에 여러 창을 띄웠을 때 마이크를 놓는 동안 멈추는지 시험).
    private static readonly bool disabledByArgs = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-novoice") >= 0;

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return;
        StallWatch.Mark("VoiceChat scene loaded " + scene.name);
        bool wanted = !disabledByArgs && VoiceChatSettingsSO.Current.IsEnabledIn(scene.name);
        if (!wanted && instance != null) { Destroy(instance.gameObject); instance = null; }
        if (wanted && instance == null) new GameObject(nameof(VoiceChat)).AddComponent<VoiceChat>();
    }

    private void Awake()
    {
        instance = this;
        VoiceChatSettingsSO settings = VoiceChatSettingsSO.Current;

        speakerTemplate = new GameObject("SpeakerTemplate");
        speakerTemplate.transform.SetParent(transform, false);
        var source = speakerTemplate.AddComponent<AudioSource>();
        source.spatialBlend = 1f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = settings.FullVolumeDistance;
        source.maxDistance = settings.SilentDistance;
        source.dopplerLevel = 0f;
        source.playOnAwake = false;
        speakerTemplate.AddComponent<VoiceGain>(); // 3배·사람별 음량(§69 A2·A3)

        voice = NetVoiceRegistry.Create(Net.Mode, new VoiceSetup { Root = gameObject, SpeakerTemplate = speakerTemplate });
        if (voice == null) Debug.Log($"[VoiceChat] No voice service for network mode '{Net.Mode}' — voice chat is off.");
        ApplyDevice();
        InputDevices.Changed += ApplyDevice;
    }

    // §73.11: 맵으로 갈 때 녹음기가 마이크를 놓는다. 한 PC에 창이 여럿이면 여기서 오래 멈추는지 시간을 잰다.
    private void OnDisable()
    {
        if (voice == null || !voice.MicrophoneOn) return;
        StallWatch.Mark("VoiceChat releasing microphone");
        var sw = System.Diagnostics.Stopwatch.StartNew();
        voice.MicrophoneOn = false;
        StallWatch.Mark("VoiceChat microphone released");
        Debug.Log($"[VoiceChat] Microphone released in {sw.ElapsedMilliseconds} ms.");
    }

    private void OnDestroy()
    {
        InputDevices.Changed -= ApplyDevice;
        voice?.Dispose();
        voice = null;
        if (instance == this) instance = null;
    }

    private void ApplyDevice()
    {
        string device = InputDevices.Selected;
        if (voice != null && device != null) voice.SetDevice(device);
    }

    private void Update()
    {
        if (voice == null) return;
        voice.Tick();
        bool recording = VoiceRecorderPanel.IsRecording;
        if (recording != pausedForRecording)
        {
            pausedForRecording = recording;
            voice.MicrophoneOn = !recording; // 녹음하는 동안 마이크를 녹음기에 넘긴다
        }
        voice.Transmit = VoiceChatSettings.ShouldTransmit(VoiceChatSettings.Mode, PlayerInput.PushToTalkHeld, recording);
        FollowSpeakers(recording);
    }

    // 말하는 사람의 소리를 그 사람 캐릭터 머리에 둔다. 캐릭터가 없으면(들어오는 중) 그 자리에 둔다.
    // 녹음하는 동안은 들어오는 음성 채팅도 끈다 — 스피커로 나온 남의 목소리가 내 녹음에 섞이지 않게.
    private void FollowSpeakers(bool muted)
    {
        float mouth = VoiceChatSettingsSO.Current.MouthHeight;
        int me = Net.Session.LocalSlot();
        IReadOnlyList<VoiceSpeaker> speakers = voice.Speakers;
        for (int i = 0; i < speakers.Count; i++)
        {
            VoiceSpeaker s = speakers[i];
            if (s.Source == null) continue;
            // Request1202 #6: 들을 수 없는 사람(산 사람이 듣는 유령)의 목소리는 끈다 — Photon Voice는 받는 쪽에서만 거를 수 있다
            bool mute = muted || (s.Slot > 0 && !VoiceAudience.CanHear(s.Slot, me));
            if (s.Source.mute != mute) s.Source.mute = mute;
            if (s.Slot <= 0) continue;
            if (s.Source.TryGetComponent(out VoiceGain gain)) gain.Gain = VoiceChatSettingsSO.Current.RemoteGain * VoiceVolumes.Get(RoomState.PlayerOf(Net.Session.FromSlot(s.Slot)));
            // 유령(사망·탈출)이거나 몸이 없으면 거리 없이(2D) 듣는다 — 유령끼리 전체 대화
            Transform body = VoiceAudience.IsGhost(s.Slot) ? null : BodyOf(s.Slot);
            float blend = body != null ? 1f : 0f;
            if (s.Source.spatialBlend != blend) s.Source.spatialBlend = blend;
            if (body != null) s.Source.transform.position = body.position + Vector3.up * mouth;
        }
    }

    private static Transform BodyOf(int slot)
    {
        foreach (IGameCharacter c in CharacterRegistry.All)
            if (CharacterRegistry.IsAlive(c) && c.View != null && c.View.OwnerActorNr == slot) return c.gameObject.transform;
        return null;
    }
}

// ---- 예전 코드(§115 S6 이전) — Photon 부분은 PhotonVoiceService로 옮김 ----
// public class VoiceChat : MonoBehaviour
// {
//     private static VoiceChat instance;
//     private PunVoiceClient client;
//     private Recorder recorder;
//     private GameObject speakerTemplate;
//     private readonly List<Speaker> speakers = new List<Speaker>();
//     private bool pausedForRecording;
//
//     public static bool IsActive => instance != null;
//     // 이 클라이언트가 지금 마이크를 쓰고 있는지(설정 창 소리 막대가 이 값을 쓴다).
//     public static bool IsCapturing => instance != null && instance.recorder != null && instance.recorder.RecordingEnabled;
//     public static float InputLevel => IsCapturing && instance.recorder.LevelMeter != null ? instance.recorder.LevelMeter.CurrentPeakAmp : 0f;
//
//     [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
//     private static void Bootstrap()
//     {
//         SceneManager.sceneLoaded -= OnSceneLoaded;
//         SceneManager.sceneLoaded += OnSceneLoaded;
//         OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
//     }
//
//     // 실행 옵션 -novoice: 음성 채팅을 켜지 않는다(§73.11 — 한 PC에 여러 창을 띄웠을 때 마이크를 놓는 동안 멈추는지 시험).
//     private static readonly bool disabledByArgs = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-novoice") >= 0;
//
//     private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
//     {
//         if (mode != LoadSceneMode.Single) return;
//         StallWatch.Mark("VoiceChat scene loaded " + scene.name);
//         bool wanted = !disabledByArgs && VoiceChatSettingsSO.Current.IsEnabledIn(scene.name);
//         if (!wanted && instance != null) { Destroy(instance.gameObject); instance = null; }
//         if (wanted && instance == null) new GameObject(nameof(VoiceChat)).AddComponent<VoiceChat>();
//     }
//
//     private void Awake()
//     {
//         instance = this;
//         VoiceChatSettingsSO settings = VoiceChatSettingsSO.Current;
//
//         speakerTemplate = new GameObject("SpeakerTemplate");
//         speakerTemplate.transform.SetParent(transform, false);
//         var source = speakerTemplate.AddComponent<AudioSource>();
//         source.spatialBlend = 1f;
//         source.rolloffMode = AudioRolloffMode.Linear;
//         source.minDistance = settings.FullVolumeDistance;
//         source.maxDistance = settings.SilentDistance;
//         source.dopplerLevel = 0f;
//         source.playOnAwake = false;
//         speakerTemplate.AddComponent<VoiceGain>(); // 3배·사람별 음량(§69 A2·A3)
//         speakerTemplate.AddComponent<Speaker>();
//
//         recorder = gameObject.AddComponent<Recorder>();
//         recorder.MicrophoneType = Recorder.MicType.Unity;
//         recorder.SamplingRate = POpusCodec.Enums.SamplingRate.Sampling48000; // 대부분의 마이크가 48 kHz — 다시 맞추기(resample) 경고를 피한다
//         recorder.TransmitEnabled = false;
//         recorder.RecordWhenJoined = true;
//         ApplyDevice();
//
//         client = gameObject.AddComponent<PunVoiceClient>();
//         typeof(VoiceConnection).GetField("usePrimaryRecorder", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
//             ?.SetValue(client, true); // 캐릭터마다 PhotonVoiceView를 두지 않고 하나의 녹음기를 쓴다
//         client.PrimaryRecorder = recorder;
//         client.SpeakerPrefab = speakerTemplate;
//         client.SpeakerLinked += OnSpeakerLinked;
//         if (PhotonNetwork.LocalPlayer != null) client.Client.LocalPlayer.NickName = Net.Session.LocalSlot().ToString();
//         InputDevices.Changed += ApplyDevice;
//     }
//
//     // §73.11: 맵으로 갈 때 녹음기가 마이크를 놓는다(Microphone.End). 한 PC에 창이 여럿이면 여기서 오래 멈추는지 시간을 잰다.
//     private void OnDisable()
//     {
//         if (recorder == null || !recorder.RecordingEnabled) return;
//         StallWatch.Mark("VoiceChat releasing microphone");
//         var sw = System.Diagnostics.Stopwatch.StartNew();
//         recorder.RecordingEnabled = false;
//         StallWatch.Mark("VoiceChat microphone released");
//         Debug.Log($"[VoiceChat] Microphone released in {sw.ElapsedMilliseconds} ms.");
//     }
//
//     private void OnDestroy()
//     {
//         InputDevices.Changed -= ApplyDevice;
//         if (client != null) client.SpeakerLinked -= OnSpeakerLinked;
//         if (instance == this) instance = null;
//     }
//
//     private void ApplyDevice()
//     {
//         string device = InputDevices.Selected;
//         if (recorder == null || device == null) return;
//         recorder.MicrophoneDevice = new Photon.Voice.DeviceInfo(device, null);
//     }
//
//     private void OnSpeakerLinked(Speaker speaker)
//     {
//         speaker.gameObject.SetActive(true);
//         speakers.Add(speaker);
//     }
//
//     private void Update()
//     {
//         if (recorder == null) return;
//         bool recording = VoiceRecorderPanel.IsRecording;
//         if (recording != pausedForRecording)
//         {
//             pausedForRecording = recording;
//             recorder.RecordingEnabled = !recording; // 녹음하는 동안 마이크를 녹음기에 넘긴다
//         }
//         bool transmit = VoiceChatSettings.ShouldTransmit(VoiceChatSettings.Mode, PlayerInput.PushToTalkHeld, recording);
//         if (recorder.TransmitEnabled != transmit) recorder.TransmitEnabled = transmit;
//         FollowSpeakers(recording);
//     }
//
//     // 말하는 사람의 소리를 그 사람 캐릭터 머리에 둔다. 캐릭터가 없으면(들어오는 중) 그 자리에 둔다.
//     // 녹음하는 동안은 들어오는 음성 채팅도 끈다 — 스피커로 나온 남의 목소리가 내 녹음에 섞이지 않게.
//     private void FollowSpeakers(bool muted)
//     {
//         float mouth = VoiceChatSettingsSO.Current.MouthHeight;
//         for (int i = speakers.Count - 1; i >= 0; i--)
//         {
//             Speaker s = speakers[i];
//             if (s == null) { speakers.RemoveAt(i); continue; }
//             if (s.TryGetComponent(out AudioSource source) && source.mute != muted) source.mute = muted;
//             if (s.RemoteVoice == null) continue;
//             int actor = PunActorOf(s.RemoteVoice.PlayerId);
//             if (s.TryGetComponent(out VoiceGain gain)) gain.Gain = VoiceChatSettingsSO.Current.RemoteGain * VoiceVolumes.Get(PunPlayer(actor));
//             Transform body = BodyOf(actor);
//             if (body != null) s.transform.position = body.position + Vector3.up * mouth;
//         }
//     }
//
//     private int PunActorOf(int voicePlayerId)
//     {
//         var room = client != null ? client.Client.CurrentRoom : null;
//         var p = room != null ? room.GetPlayer(voicePlayerId) : null;
//         return p != null && int.TryParse(p.NickName, out int actor) ? actor : -1;
//     }
//
//     private static Photon.Realtime.Player PunPlayer(int actor) =>
//         actor >= 0 && RoomState.IsInRoom() ? PhotonNetwork.CurrentRoom.GetPlayer(actor) : null;
//
//     private static Transform BodyOf(int actor)
//     {
//         if (actor < 0) return null;
//         foreach (IGameCharacter c in CharacterRegistry.All)
//             if (CharacterRegistry.IsAlive(c) && c.View != null && c.View.Owner != null && c.View.Owner.ActorNumber == actor) return c.gameObject.transform;
//         return null;
//     }
// }
