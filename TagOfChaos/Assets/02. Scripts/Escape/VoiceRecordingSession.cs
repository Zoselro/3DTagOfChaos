using System.Collections;
using Photon.Pun;
using UnityEngine;

// §109 R1 대기실 목소리 녹음 한 번(예전 VoiceRecorderPanel 안에 있던 순서를 그대로 옮김): 마이크 고르기 → 음성 채팅이 마이크를 놓을 때까지 기다림
// → 5초 녹음 → 8 kHz로 줄이고 키움 → VoiceStore.SetLocal + HasVoice. 녹음 중에는 VoiceChat이 마이크를 놓는다(남에게 안 들림 — 기존 명세).
// §109 R8 왼쪽 클릭을 누르고 있는 동안 녹음, 떼면 Cancel(녹음한 것 버림 — 이전 녹음은 그대로).
public sealed class VoiceRecordingSession
{
    public const float ReleaseWaitSeconds = 0.6f;
    public static VoiceRecordingSession Current { get; } = new VoiceRecordingSession();
    public static bool IsRecording => Current.recordUntil > 0f || Current.preparing;

    public event System.Action Started, Finished, Cancelled;

    private string device;
    private AudioClip clip;
    private float recordUntil = -1f;
    private bool preparing;
    private MonoBehaviour host;
    private Coroutine running;

    public bool Preparing => preparing;
    public float SecondsLeft => recordUntil > 0f ? Mathf.Max(0f, recordUntil - Time.unscaledTime) : (preparing ? VoiceStore.Seconds : 0f);

    // 시작했으면 true. 마이크가 없으면 error에 문구.
    public bool TryStart(MonoBehaviour coroutineHost, out string error)
    {
        error = null;
        if (IsRecording || coroutineHost == null) return false;
        device = InputDevices.Selected;
        if (device == null) { error = EscapeTextsSO.Current.noMicrophone; return false; }
        host = coroutineHost;
        preparing = true; // 음성 채팅이 이 값을 보고 마이크를 놓는다
        running = host.StartCoroutine(RecordWhenMicFree());
        Started?.Invoke();
        return true;
    }

    private IEnumerator RecordWhenMicFree()
    {
        float until = Time.unscaledTime + ReleaseWaitSeconds;
        yield return null;
        while (VoiceChat.IsCapturing && Time.unscaledTime < until) yield return null;
        yield return new WaitForSecondsRealtime(0.15f); // Photon이 마이크를 닫는 처리가 끝난 뒤 연다
        int rate = RecordRate(device);
        clip = Microphone.Start(device, false, VoiceStore.Seconds, rate);
        recordUntil = Time.unscaledTime + VoiceStore.Seconds;
        preparing = false;
        running = null;
        Debug.Log($"[VoiceRecorder] Recording {VoiceStore.Seconds}s from '{device}' at {rate} Hz.");
    }

    private static int RecordRate(string device)
    {
        Microphone.GetDeviceCaps(device, out int min, out int max);
        if (min == 0 && max == 0) return 44100;
        return Mathf.Clamp(48000, min, max);
    }

    // 녹음 도중 취소: 마이크를 닫고 버린다(VoiceStore는 건드리지 않음 — 이전 녹음 유지).
    public void Cancel()
    {
        if (!IsRecording) return;
        if (running != null && host != null) host.StopCoroutine(running);
        running = null;
        if (recordUntil > 0f && device != null) Microphone.End(device);
        recordUntil = -1f;
        preparing = false;
        clip = null;
        Debug.Log("[VoiceRecorder] Recording cancelled.");
        Cancelled?.Invoke();
    }

    // 매 프레임: 5초를 다 채웠으면 저장.
    public void Tick()
    {
        if (recordUntil < 0f || Time.unscaledTime < recordUntil) return;
        recordUntil = -1f;
        Microphone.End(device);
        if (clip != null)
        {
            var raw = new float[clip.samples * clip.channels];
            clip.GetData(raw, 0);
            if (clip.channels > 1) raw = VoiceRecorderPanel.Mono(raw, clip.channels);
            float[] samples = VoiceRecorderPanel.Normalize(VoiceRecorderPanel.Downsample(raw, clip.frequency, VoiceStore.SampleRate));
            VoiceStore.SetLocal(samples);
            Debug.Log($"[VoiceRecorder] Recorded {samples.Length} samples, peak {InputDevicePage.Peak(samples):F3}.");
            // 녹음이 있는 사람만 녹음기를 쓸 수 있다 — 방장이 이 값을 본다(§26 H7).
            if (PhotonNetwork.LocalPlayer != null)
                PhotonNetwork.LocalPlayer.SetCustomProperties(new ExitGames.Client.Photon.Hashtable { { NetKeys.HasVoice, true } });
        }
        clip = null;
        Finished?.Invoke();
    }

    // 시험용: 녹음 시간이 다 된 것처럼(마이크 없이).
    public void EditorForceStateForTest(bool recording, float secondsLeft)
    {
        preparing = false;
        recordUntil = recording ? Time.unscaledTime + secondsLeft : -1f;
    }
}

// §109 R9 대기실에 들어올 때마다 내 녹음을 비운다(판이 끝나 돌아오면 다시 녹음해야 녹음기를 쓸 수 있다).
public static class LobbyVoiceReset
{
    public static void OnEnterLobby()
    {
        if (VoiceRecordingSession.IsRecording) VoiceRecordingSession.Current.Cancel();
        VoiceStore.ClearLocal();
        if (PhotonNetwork.LocalPlayer != null && PhotonNetwork.InRoom)
            PhotonNetwork.LocalPlayer.SetCustomProperties(new ExitGames.Client.Photon.Hashtable { { NetKeys.HasVoice, false } });
        Debug.Log("[VoiceRecorder] Lobby entered — local recording cleared.");
    }
}
