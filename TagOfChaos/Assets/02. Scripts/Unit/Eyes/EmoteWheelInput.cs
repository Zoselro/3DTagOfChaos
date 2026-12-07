using System;
using UnityEngine;
using UnityEngine.SceneManagement;

// 바퀴를 열지 판단할 때 캐릭터가 자기 상태를 채운다(Request1202Plan.md 8.1 E9). 캐릭터 종류를 내려 보지 않으려고 계약으로 둔다.
public interface IEmoteWheelCharacter
{
    void FillEmoteConditions(ref EmoteWheelConditions conditions);
}

// C 표정 바퀴 입력(쿠키 본인 전용, Request1202Plan.md 8.1 E3·E5·E7~E10·E13, 8.2 "입력").
// - 표정 바퀴 키(KeyAction.EmoteWheel)를 누르면 연다. 첫 화면·술래·E9 상태면 열지 않는다.
// - 열린 동안 PlayerInput.EmoteWheelOpen이 켜져 CursorPolicy가 커서를 풀고 시점을 멈춘다(이동은 그대로, E5).
//   잠긴 커서를 풀면 화면 가운데에서 시작한다.
// - 열린 중 E9가 되면 바로 닫고 취소(E10). 키를 떼면 화면(IEmoteWheelPicker)이 고른 칸을 EyeExpressionPresenter로 넘긴다.
// 화면(ui)은 정적 이벤트·속성만 본다 — 내 캐릭터가 나중에 생겨도 따로 찾지 않는다.
[DisallowMultipleComponent]
public class EmoteWheelInput : MonoBehaviour
{
    private static EmoteWheelInput local;
    private static IEmoteWheelPicker picker;

    public static event Action Opened;
    public static event Action<bool> Closed; // true = 취소(고른 것 없음)

    public static bool IsOpen => local != null && local.open;

    // 지금 내 캐릭터의 눈 표정 세트(바퀴 칸 그림용). 내 캐릭터가 없거나 눈이 없는 캐릭터면 null.
    public static EyeExpressionSetSO CurrentSet => local != null && local.presenter != null ? local.presenter.Set : null;

    public static void RegisterPicker(IEmoteWheelPicker wheel) => picker = wheel;

    public static void UnregisterPicker(IEmoteWheelPicker wheel)
    {
        if (ReferenceEquals(picker, wheel)) picker = null;
    }

    // 등록된 화면이 없으면(또는 파괴됐으면) 기본(0).
    public static int CurrentPick()
    {
        if (picker == null || (picker is UnityEngine.Object o && o == null)) return NetEyeExpression.Default;
        int pick = picker.CurrentPick();
        return NetEyeExpression.IsValid(pick) ? pick : NetEyeExpression.Default;
    }

    private IEmoteWheelCharacter character;
    private EyeExpressionPresenter presenter;
    private bool open;

    public void Init(IEmoteWheelCharacter owner, EyeExpressionPresenter eyes)
    {
        character = owner;
        presenter = eyes;
    }

    private void OnEnable() => local = this;

    private void OnDisable()
    {
        if (open) Close(true);
        if (local == this) local = null;
    }

    private void Update()
    {
        if (!open)
        {
            if (PlayerInput.EmoteWheelPressed && EmoteWheelRules.CanOpen(Gather(true))) Open();
            return;
        }
        if (EmoteWheelRules.ShouldCancel(Gather(false)))
        {
            Close(true);
            return;
        }
        if (PlayerInput.EmoteWheelHeld) return;
        int pick = CurrentPick();
        Close(false);
        if (presenter != null) presenter.PickLocal(pick);
    }

    // 여는 순간에만 장면·역할을 본다(판 중에는 바뀌지 않는다). 매 프레임은 E9만.
    private EmoteWheelConditions Gather(bool opening)
    {
        var c = new EmoteWheelConditions
        {
            TitleScene = opening && SceneManager.GetActiveScene().name == SceneNames.Lobby,
            Monster = opening && RoomState.IsLocalMonster(),
            Cutscene = PlayerInput.CutsceneActive,
            Chatting = PlayerInput.IsChatting,
            Menu = PlayerInput.IsMenuOpen || EscMenu.IsOpen || ConfirmDialog.AnyOpen || GamePhaseState.Current == GamePhase.Result,
        };
        if (character != null) character.FillEmoteConditions(ref c);
        return c;
    }

    private void Open()
    {
        open = true;
        PlayerInput.EmoteWheelOpen = true;
        Opened?.Invoke();
    }

    private void Close(bool cancelled)
    {
        open = false;
        PlayerInput.EmoteWheelOpen = false;
        Closed?.Invoke(cancelled);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        local = null;
        picker = null;
        Opened = null;
        Closed = null;
        PlayerInput.EmoteWheelOpen = false;
    }
}
