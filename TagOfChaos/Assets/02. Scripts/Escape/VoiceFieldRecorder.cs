using UnityEngine;

// Request1202 P2 #23 판에서 녹음: 대기실에서 녹음하지 못한 사람(내 녹음 없음)만, 판에서 녹음기를 들고 좌클릭을 누르고 있으면 5초 녹음.
// 녹음 순서는 대기실과 같은 VoiceRecordingSession(마이크 고르기 → 음성 채팅이 마이크를 놓음 → 5초 → VoiceStore.SetLocal + HasVoice).
// 도중에 떼거나 녹음기를 내려놓으면 취소(녹음한 것 버림). 녹음이 생기면 그 판 끝까지 좌클릭 = 내 AI에 붙이기(다시 녹음하지 않는다).
// 대기실에 들어가면 LobbyVoiceReset이 지금처럼 비운다. 녹음 중 표시는 알림판 경고 줄(대기실 문구 lobbyRecordingLeft 그대로), 이동은 막지 않는다.
// ToolUser(본인 화면)가 가지고 매 프레임 Update를 부른다 — 할당은 남은 초가 바뀔 때 문구 한 번뿐.
public sealed class VoiceFieldRecorder
{
    public enum RecorderClick { None, Record, Attach }

    // 녹음기 좌클릭이 할 일(순수 함수, 시험용): 녹음기를 안 들었으면 없음, 내 녹음이 없으면 녹음, 있으면 내 AI에 붙이기.
    public static RecorderClick Decide(bool hasVoice, bool holdingRecorder)
    {
        if (!holdingRecorder) return RecorderClick.None;
        return hasVoice ? RecorderClick.Attach : RecorderClick.Record;
    }

    private bool active;
    private int shownSeconds = -1;
    private string text;

    public bool Active => active;

    // 녹음 시작(누른 순간). 마이크가 없으면 안내하고 false.
    public bool TryBegin(MonoBehaviour host)
    {
        if (active) return true;
        if (!VoiceRecordingSession.Current.TryStart(host, out string error))
        {
            if (error != null) EscapeHud.Toast(error);
            UiSoundCues.Error();
            return false;
        }
        active = true;
        shownSeconds = -1;
        return true;
    }

    // 매 프레임(본인 화면): stillHeld = 좌클릭을 누르고 있고 녹음기를 들고 있음. 떼면 취소, 5초를 채우면 저장.
    public void Update(bool stillHeld)
    {
        if (!active) return;
        VoiceRecordingSession session = VoiceRecordingSession.Current;
        if (!stillHeld) session.Cancel();
        else session.Tick();
        if (!VoiceRecordingSession.IsRecording) { Finish(); return; }
        int seconds = Mathf.CeilToInt(session.SecondsLeft);
        if (seconds != shownSeconds)
        {
            shownSeconds = seconds;
            text = string.Format(EscapeTextsSO.Current.lobbyRecordingLeft, seconds);
        }
        if (HudNoticeBoard.Current != null) HudNoticeBoard.Current.Post(NoticeLaneKind.Warning, new HudNotice(text, alert: true));
    }

    // 도구 쓰는 사람이 사라질 때(씬 전환 등): 녹음 중이면 취소.
    public void Stop()
    {
        if (!active) return;
        if (VoiceRecordingSession.IsRecording) VoiceRecordingSession.Current.Cancel();
        Finish();
    }

    private void Finish()
    {
        active = false;
        shownSeconds = -1;
        if (HudNoticeBoard.Current != null) HudNoticeBoard.Current.Clear(NoticeLaneKind.Warning, instant: true);
        EscapeHud.Toast(VoiceStore.HasLocal ? EscapeTextsSO.Current.lobbyRecordDone : EscapeTextsSO.Current.lobbyRecordCancelled);
    }
}
