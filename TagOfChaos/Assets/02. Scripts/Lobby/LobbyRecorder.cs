using System.Collections;
using System.Collections.Generic;
// using Hashtable = ExitGames.Client.Photon.Hashtable; // §115 S7
// using Photon.Pun; // §115 S7
// using Photon.Realtime; // §115 S7
using UnityEngine;
using TagOfChaos.Networking;

// §109 R2·R7·R8 대기실(GameLobbyScene)에서 접착 녹음기를 손에 쥐어 준다.
// - 내 캐릭터: LobbyToolHolder — 왼쪽 클릭을 누르고 있는 동안 녹음(5초를 채우면 저장), 도중에 떼면 취소.
// - 모든 캐릭터: LobbyToolPresenter — 플레이어 속성(LTool·LRec)을 보고 손에 녹음기를 붙이고 Recorder 레이어(들기·입에 대기)를 고른다.
//   그래서 상대 화면에도 녹음기를 든 모습·입에 댄 모습이 보인다. 판이 시작되면(PrepareEndTime) 치운다.

// ---------------- 손 도구(추상화 → 공통 뼈대 → 녹음기) ----------------
public interface ILobbyTool
{
    byte Id { get; }          // 속성 값(LTool) — 1 = 녹음기
    void Press();
    void Release();
    void Tick();
    void Drop();
}

public abstract class LobbyToolBase : ILobbyTool
{
    public abstract byte Id { get; }
    public virtual void Press() { }
    public virtual void Release() { }
    public virtual void Tick() { }
    public virtual void Drop() { }
}

public sealed class LobbyRecorderTool : LobbyToolBase
{
    public const byte RecorderId = 1;
    private readonly MonoBehaviour host;
    private bool armed = true; // 한 번 떼야 다시 녹음(5초가 끝난 뒤 누른 채로 이어서 녹음되지 않게)

    public LobbyRecorderTool(MonoBehaviour coroutineHost) { host = coroutineHost; }
    public override byte Id => RecorderId;

    public override void Press()
    {
        if (!armed) return;
        armed = false;
        if (VoiceRecordingSession.Current.TryStart(host, out string error)) GameAudio.Play(SoundId.UiConfirm);
        else if (error != null) ScreenToast.Show(error, 2f);
    }

    public override void Release()
    {
        armed = true;
        if (VoiceRecordingSession.IsRecording) VoiceRecordingSession.Current.Cancel(); // 도중에 떼면 취소
    }

    public override void Drop() { if (VoiceRecordingSession.IsRecording) VoiceRecordingSession.Current.Cancel(); }
}

// ---------------- 내 캐릭터: 입력 → 도구 + 속성 ----------------
public class LobbyToolHolder : MonoBehaviour
{
    private ILobbyTool tool;
    private bool sentRec;

    public ILobbyTool Tool => tool;

    public void Give(ILobbyTool t)
    {
        tool?.Drop();
        tool = t;
        SetProps(t != null ? t.Id : (byte)0, false);
    }

    private void OnEnable()
    {
        VoiceRecordingSession.Current.Started += OnRecChanged;
        VoiceRecordingSession.Current.Finished += OnRecChanged;
        VoiceRecordingSession.Current.Cancelled += OnRecChanged;
    }

    private void OnDisable()
    {
        VoiceRecordingSession.Current.Started -= OnRecChanged;
        VoiceRecordingSession.Current.Finished -= OnRecChanged;
        VoiceRecordingSession.Current.Cancelled -= OnRecChanged;
    }

    private void OnRecChanged()
    {
        bool rec = VoiceRecordingSession.IsRecording;
        if (rec == sentRec) return;
        SetProps(tool != null ? tool.Id : (byte)0, rec);
    }

    private void SetProps(byte toolId, bool recording)
    {
        sentRec = recording;
        if (NetPlayer.Local == null || !Net.Session.InRoom) return;
        Net.State.SetPlayer(Net.Session.Local, new NetProps { { LobbyToolPresenter.ToolProp, toolId }, { LobbyToolPresenter.RecProp, recording } });
    }

    private void OnApplicationFocus(bool focus) { if (!focus) tool?.Release(); } // 창을 벗어나면 취소

    private void Update()
    {
        if (tool == null) return;
        if (RoomState.TryGetDouble(NetKeys.PrepareEndTime, out _)) { Give(null); return; } // 판 시작 — 치움
        bool blocked = PlayerInput.ShowCursorHeld || PlayerInput.IsGameplaySuppressed; // 커서를 꺼내(Alt) 버튼을 누르는 중·채팅 중에는 녹음하지 않음
        if (!blocked && PlayerInput.UseToolPressed) tool.Press();
        if (blocked || !PlayerInput.UseToolHeld) tool.Release();
        tool.Tick();
    }
}

// ---------------- 모든 화면: 속성 → 손 모델 + Recorder 레이어 ----------------
public class LobbyToolPresenter : NetBehaviour /* §115 S7: 예전 MonoBehaviourPunCallbacks */
{
    public const string ToolProp = "LTool", RecProp = "LRec";
    public const string LayerName = "Recorder", HoldState = "Hold", MouthState = "ToMouth";
    private const float Crossfade = 0.2f;

    private NetEntity view;
    private Animator animator;
    private int layer = -2;
    private Transform hand, forearm;
    private GameObject model;
    private float modelHalfHeight;
    private Quaternion modelBaseRotation = Quaternion.identity; // 프리팹 뿌리 회전(FBX 축 보정) — 몸 방향 회전 뒤에 곱한다
    private Vector3 modelLocalCenter;                           // 모델 뿌리 기준 메시 가운데(피벗이 가운데가 아니다)
    private byte shownTool;
    private bool recording;
    private string playing;

    private void Start()
    {
        view = GetComponent<NetEntity>();
        Refresh(view != null ? view.Owner : null);
    }

    // §115 S2: 예전 Photon 속성 콜백 자리 — 감싸는 층 공유 상태(Net.State)의 바뀜 알림을 받는다
    public override void OnEnable()
    {
        base.OnEnable();
        Net.State.PlayerChanged += OnPlayerStateChanged; // §115 S2
    }

    // §115 S2: 예전 Photon 속성 콜백 자리 — 감싸는 층 공유 상태(Net.State)의 바뀜 알림을 받는다
    public override void OnDisable()
    {
        base.OnDisable();
        Net.State.PlayerChanged -= OnPlayerStateChanged; // §115 S2
    }

    // public override void OnPlayerPropertiesUpdate(Player target, Hashtable changed)
    private void OnPlayerStateChanged(PlayerId targetId, IReadOnlyDictionary<string, object> changed)
    {
        NetPlayer target = RoomState.PlayerOf(targetId); // §115 S2: 감싸는 층 번호 → Photon Player(PhotonView 비교용, S4에서 정리)
        if (view == null || target != view.Owner) return;
        if (changed.ContainsKey(ToolProp) || changed.ContainsKey(RecProp)) Refresh(target);
    }

    // 속성 값 → 보여 줄 것(순수 — 시험)
    public static void Read(IReadOnlyDictionary<string, object> props, out byte tool, out bool rec) // §115 S2
    {
        tool = props != null && props.TryGetValue(ToolProp, out object t) && t is byte b ? b : (byte)0;
        rec = tool != 0 && props != null && props.TryGetValue(RecProp, out object r) && r is bool on && on;
    }

    private void Refresh(NetPlayer owner)
    {
        if (owner == null) return;
        Read(Net.State.PlayerSnapshot(RoomState.IdOf(owner)), out byte tool, out bool rec);
        if (RoomState.TryGetDouble(NetKeys.PrepareEndTime, out _)) { tool = 0; rec = false; }
        Show(tool);
        recording = rec;
        ApplyLayer();
    }

    private bool FindParts()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (animator == null || animator.runtimeAnimatorController == null) return false;
        if (layer < -1) layer = animator.GetLayerIndex(LayerName);
        if (hand == null && animator.isHuman) { hand = animator.GetBoneTransform(HumanBodyBones.RightHand); forearm = animator.GetBoneTransform(HumanBodyBones.RightLowerArm); }
        return true;
    }

    // 주먹 끝: 쿠키 손(벙어리장갑)에는 손가락 뼈가 없다 — 손목에서 아래팔 방향으로 아래팔 길이만큼(Blender 뼈대 비율: 손 ≈ 아래팔).
    public static Vector3 FistTip(Vector3 elbow, Vector3 wrist) => wrist + (wrist - elbow);

    // 렌더러 bounds는 만든 직후에는 갱신 전일 수 있어 메시 크기 × 크기로 잰다.
    private static float HalfHeight(GameObject go, out Vector3 center)
    {
        Vector3 lo = Vector3.one * float.MaxValue, hi = Vector3.one * float.MinValue;
        // 메시 경계의 8 꼭짓점을 세계로 옮겨 높이(모델 안쪽 회전·크기 포함)
        float min = float.MaxValue, max = float.MinValue;
        foreach (MeshFilter mf in go.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null) continue;
            Bounds b = mf.sharedMesh.bounds;
            for (int i = 0; i < 8; i++)
            {
                Vector3 c = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                Vector3 w = mf.transform.TransformPoint(c);
                lo = Vector3.Min(lo, w); hi = Vector3.Max(hi, w);
                float y = w.y;
                min = Mathf.Min(min, y); max = Mathf.Max(max, y);
            }
        }
        center = max > min ? (lo + hi) * 0.5f : go.transform.position;
        return max > min ? (max - min) * 0.5f : 0.1f;
    }

    private void Show(byte tool)
    {
        if (tool == shownTool && (tool == 0 || model != null)) return;
        shownTool = tool;
        if (model != null) Destroy(model);
        model = null;
        ItemSO item = tool == LobbyRecorderTool.RecorderId && EscapeCatalogSO.Current != null ? EscapeCatalogSO.Current.Find("Recorder") : null;
        if (item == null || item.ModelPrefab == null || !FindParts()) return;
        if (hand == null) return;
        // 게임에서 손에 든 아이템(HeldItemPresenter)과 같은 방법: 손 뼈 아래에 만들고 HeldScale만큼 키운다(크기가 손 뼈 크기를 따른다)
        model = EscapeVisuals.CreateItemModel(item, hand);
        model.name = "LobbyRecorder";
        if (item.HeldScale != 1f) model.transform.localScale *= item.HeldScale;
        modelBaseRotation = item.ModelPrefab.transform.localRotation;
        model.transform.rotation = modelBaseRotation;              // 세운 모습 기준으로 잰다
        modelHalfHeight = HalfHeight(model, out Vector3 worldCenter);
        modelLocalCenter = model.transform.InverseTransformPoint(worldCenter);
    }

    private void ApplyLayer()
    {
        if (!FindParts() || layer < 0) return;
        string want = shownTool == 0 ? "Empty" : recording ? MouthState : HoldState;
        animator.SetLayerWeight(layer, shownTool == 0 ? 0f : 1f);
        if (want == playing) return;
        playing = want;
        animator.CrossFadeInFixedTime(want, Crossfade, layer);
    }

    // 애니메이션이 끝난 뒤 손을 따라간다. 녹음기는 몸 방향으로 똑바로 세운다(손목 회전에 뒤집히지 않게).
    private void LateUpdate()
    {
        if (model == null || hand == null || forearm == null) return;
        Vector3 tipPos = FistTip(forearm.position, hand.position);
        Vector3 dir = (tipPos - hand.position).normalized;
        float upward = Mathf.Max(0f, (dir.y - 0.5f) * 2f);           // 손이 위를 향하면(입에 댐) 주먹에 조금 꽂는다
        Vector3 at = tipPos + Vector3.up * modelHalfHeight * 0.9f - dir * modelHalfHeight * 1.6f * upward;
        Vector3 fwd = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
        model.transform.rotation = Quaternion.LookRotation(fwd.sqrMagnitude > 1e-4f ? fwd : Vector3.forward, Vector3.up) * modelBaseRotation;
        model.transform.position += at - model.transform.TransformPoint(modelLocalCenter); // 메시 가운데를 at에
        if (animator != null && layer >= 0 && shownTool != 0 && animator.GetLayerWeight(layer) < 1f) animator.SetLayerWeight(layer, 1f);
    }

    private void OnDestroy() { if (model != null) Destroy(model); }
}

// ---------------- 대기실 안내(§109 N1·R5): 처음 들어왔을 때 한 번만 ----------------
public interface ILobbyNotice { string Text { get; } float Duration { get; } }

public abstract class LobbyNoticeBase : ILobbyNotice
{
    protected LobbyNoticeBase(float duration) { Duration = duration; }
    public abstract string Text { get; }
    public float Duration { get; }
}

public sealed class KeyHintNotice : LobbyNoticeBase
{
    private readonly KeyAction action; private readonly string format;
    public KeyHintNotice(KeyAction action, string format, float duration) : base(duration) { this.action = action; this.format = format; }
    public override string Text => string.Format(format, KeyBindings.DisplayName(KeyBindings.Get(action))); // 키를 바꿨으면 그 키 이름
}

public sealed class PlainNotice : LobbyNoticeBase
{
    private readonly string text;
    public PlainNotice(string text, float duration) : base(duration) { this.text = text; }
    public override string Text => text;
}

public interface IShownOnce { bool Shown { get; } void Mark(); }

public sealed class SessionShownOnce : IShownOnce
{
    private static bool shown; // 이 실행 동안(게임을 껐다 켜면 다시)
    public bool Shown => shown;
    public void Mark() => shown = true;
    public static void ResetForTest() => shown = false;
}

// §110 N 안내를 띄우는 방법(추상화·다형성): 게임 "모든 AI가 사라졌다!"와 같은 알림판 강조 모양 / 예전 ScreenToast.
public interface INoticeOutput { void Show(string text, float seconds); }

public sealed class HudBoardAlertOutput : INoticeOutput
{
    private readonly HudNoticeBoard board;
    public HudBoardAlertOutput(HudNoticeBoard board) { this.board = board; }
    public void Show(string text, float seconds)
    {
        if (board == null) { ScreenToast.Show(text, seconds); return; }
        board.Post(NoticeLaneKind.Toast, new HudNotice(text, true, seconds));
        UiSoundCues.Toast(true);
    }
}

public sealed class ScreenToastOutput : INoticeOutput
{
    public void Show(string text, float seconds) => ScreenToast.Show(text, seconds);
}

public class LobbyNoticeSequencer : MonoBehaviour
{
    public const float StartDelay = 5f, EachSeconds = 5f;
    private readonly List<ILobbyNotice> notices = new List<ILobbyNotice>();
    private IShownOnce once = new SessionShownOnce();
    private INoticeOutput output = new ScreenToastOutput();

    public void Add(ILobbyNotice n) => notices.Add(n);
    public void SetOutput(INoticeOutput o) { if (o != null) output = o; }
    public IReadOnlyList<ILobbyNotice> Notices => notices;

    private IEnumerator Start()
    {
        if (once.Shown) yield break;
        once.Mark();
        yield return new WaitForSecondsRealtime(StartDelay);
        foreach (ILobbyNotice n in notices)
        {
            if (RoomState.TryGetDouble(NetKeys.PrepareEndTime, out _)) yield break; // 판 시작 — 그만
            output.Show(n.Text, n.Duration);
            yield return new WaitForSecondsRealtime(n.Duration);
        }
    }
}

// ---------------- 대기실에서 위 것들을 붙인다 ----------------
public class LobbyRecorderBootstrap : MonoBehaviour
{
    private float nextScan;

    private void Start()
    {
        EscapeTextsSO t = EscapeTextsSO.Current;
        var seq = gameObject.AddComponent<LobbyNoticeSequencer>();
        seq.Add(new KeyHintNotice(KeyAction.ShowCursor, t.cursorKeyHint, LobbyNoticeSequencer.EachSeconds));   // 입장 5초 뒤 5초
        // §110 N 녹음기 소개를 두 줄로 나눠 각 5초(사용자 요청) → 이어서 "지금 녹음해 주세요!"
        seq.Add(new PlainNotice(t.lobbyRecorderHint1a, LobbyNoticeSequencer.EachSeconds));
        seq.Add(new PlainNotice(t.lobbyRecorderHint1b, LobbyNoticeSequencer.EachSeconds));
        seq.Add(new PlainNotice(t.lobbyRecorderHint2, LobbyNoticeSequencer.EachSeconds));
        // 모양: 게임 씬 "모든 AI가 사라졌다!"와 같은 알림판 강조 줄(대기실에는 알림판이 없어 녹음 패널 캔버스에 만든다)
        Canvas canvas = GetComponent<Canvas>();
        HudNoticeBoard board = HudNoticeBoard.Current != null ? HudNoticeBoard.Current : canvas != null ? HudNoticeBoard.Create(canvas.transform) : null;
        seq.SetOutput(new HudBoardAlertOutput(board));
    }

    private void Update()
    {
        if (Time.unscaledTime < nextScan) return;
        nextScan = Time.unscaledTime + 0.5f;
        bool started = RoomState.TryGetDouble(NetKeys.PrepareEndTime, out _);
        foreach (HideOrSeekPlayer p in FindObjectsByType<HideOrSeekPlayer>(FindObjectsSortMode.None))
        {
            if (p.GetComponent<LobbyToolPresenter>() == null) p.gameObject.AddComponent<LobbyToolPresenter>();
            if (!p.IsMine || started || p.GetComponent<LobbyToolHolder>() != null) continue;
            var holder = p.gameObject.AddComponent<LobbyToolHolder>();
            holder.Give(new LobbyRecorderTool(holder));
            Debug.Log("[LobbyRecorder] Gave the glue recorder to the local cookie.");
        }
    }
}
