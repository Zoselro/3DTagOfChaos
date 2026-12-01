using System.Collections.Generic;
using Photon.Voice.PUN;
using Photon.Voice.Unity;
using TagOfChaos.Networking;
using UnityEngine;

// 개발 빌드 음성(§115 S6, 결정 2): Photon Voice. 예전 VoiceChat이 직접 하던 Photon 부분(녹음기·음성 클라이언트·말하는 사람 연결)을 옮겼다.
// 음성 방의 번호는 PUN 번호와 달라서, 음성 방 닉네임에 게임 번호를 넣어 짝을 찾는다(§26 H11).
public sealed class PhotonVoiceService : IVoiceService
{
    private readonly PunVoiceClient client;
    private readonly Recorder recorder;
    private readonly List<VoiceSpeaker> speakers = new List<VoiceSpeaker>();

    public PhotonVoiceService(VoiceSetup setup)
    {
        GameObject root = setup.Root;
        if (setup.SpeakerTemplate != null && setup.SpeakerTemplate.GetComponent<Speaker>() == null) setup.SpeakerTemplate.AddComponent<Speaker>();

        recorder = root.AddComponent<Recorder>();
        recorder.MicrophoneType = Recorder.MicType.Unity;
        recorder.SamplingRate = POpusCodec.Enums.SamplingRate.Sampling48000; // 대부분의 마이크가 48 kHz — 다시 맞추기(resample) 경고를 피한다
        recorder.TransmitEnabled = false;
        recorder.RecordWhenJoined = true;

        client = root.AddComponent<PunVoiceClient>();
        typeof(VoiceConnection).GetField("usePrimaryRecorder", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
            ?.SetValue(client, true); // 캐릭터마다 PhotonVoiceView를 두지 않고 하나의 녹음기를 쓴다
        client.PrimaryRecorder = recorder;
        client.SpeakerPrefab = setup.SpeakerTemplate;
        client.SpeakerLinked += OnSpeakerLinked;
        if (Net.Session.LocalSlot() > 0) client.Client.LocalPlayer.NickName = Net.Session.LocalSlot().ToString();
    }

    public bool IsCapturing => recorder != null && recorder.RecordingEnabled;
    public float InputLevel => IsCapturing && recorder.LevelMeter != null ? recorder.LevelMeter.CurrentPeakAmp : 0f;
    public IReadOnlyList<VoiceSpeaker> Speakers => speakers;

    public bool MicrophoneOn
    {
        get => recorder != null && recorder.RecordingEnabled;
        set { if (recorder != null && recorder.RecordingEnabled != value) recorder.RecordingEnabled = value; }
    }

    public bool Transmit
    {
        get => recorder != null && recorder.TransmitEnabled;
        set { if (recorder != null && recorder.TransmitEnabled != value) recorder.TransmitEnabled = value; }
    }

    public void SetDevice(string device)
    {
        if (recorder != null && device != null) recorder.MicrophoneDevice = new Photon.Voice.DeviceInfo(device, null);
    }

    private void OnSpeakerLinked(Speaker speaker)
    {
        speaker.gameObject.SetActive(true);
        speakers.Add(new VoiceSpeaker(speaker.GetComponent<AudioSource>()));
    }

    // 음성 방 번호 → 게임 번호 짝 맞추기(말하는 사람이 들어온 직후에는 닉네임이 아직 없을 수 있어 매번 확인)
    public void Tick()
    {
        var room = client != null ? client.Client.CurrentRoom : null;
        for (int i = speakers.Count - 1; i >= 0; i--)
        {
            VoiceSpeaker s = speakers[i];
            if (s.Source == null) { speakers.RemoveAt(i); continue; }
            if (s.Slot > 0 || room == null || !s.Source.TryGetComponent(out Speaker speaker) || speaker.RemoteVoice == null) continue;
            var p = room.GetPlayer(speaker.RemoteVoice.PlayerId);
            if (p != null && int.TryParse(p.NickName, out int slot)) s.SetSlot(slot);
        }
    }

    public void Dispose()
    {
        if (client != null) client.SpeakerLinked -= OnSpeakerLinked;
        speakers.Clear();
    }

#if UNITY_EDITOR
    [UnityEditor.InitializeOnLoadMethod] // 에디터 시험에서도 등록돼 있게(NetBackendRegistry와 같은 방식)
#endif
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Register() => NetVoiceRegistry.Register(NetModes.Photon, setup => new PhotonVoiceService(setup));
}
