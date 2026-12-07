using UnityEngine;

// 게임 입력을 읽는 유일한 창구(research.md §12 E5). 게임 코드는 "의도"(이동·점프·회피·그랩·도구·시점 회전)만
// 묻고, 어떤 키인지와 어떤 입력 API인지는 여기서만 안다. 레거시 Input Manager를 쓰고 있으며, Input System
// 패키지로 옮길 때는 이 파일만 바꾸면 된다. 키 값은 KeyBindings(사용자 설정 → 없으면 Resources/InputBindings 기본값)에서 읽는다.
public static class PlayerInput
{
    private const string ResourcePath = "InputBindings";
    private static InputBindingsSO bindings;

    public static InputBindingsSO Bindings
    {
        get
        {
            if (bindings == null)
            {
                bindings = Resources.Load<InputBindingsSO>(ResourcePath);
                if (bindings == null)
                {
                    Debug.LogWarning($"[PlayerInput] Resources/{ResourcePath} not found. Using default bindings.");
                    bindings = ScriptableObject.CreateInstance<InputBindingsSO>();
                }
            }
            return bindings;
        }
    }

    // 채팅 입력 중처럼 키보드가 게임 조작이 아닌 곳에 쓰이는 동안 true(Bug-fix-plan.md §41 ㊵). 게임플레이 키 입력이 모두 중립값을
    // 돌려주므로 쿠키·괴물·관전·상호작용, 그리고 이후 추가될 캐릭터도 따로 잠그지 않아도 멈추고 Idle로 돌아간다. 채팅을 닫는 키와
    // 마우스(시점 회전)는 막지 않는다. 정적 값이라 켠 쪽(GameManager)이 비활성·파괴될 때 반드시 되돌린다.
    public static bool IsGameplaySuppressed
    {
        get => chatSuppressed || IsMenuOpen || CutsceneActive;
        set => chatSuppressed = value;
    }
    private static bool chatSuppressed;

    // 모두가 함께 보는 짧은 연출(마녀 등장 카메라, Request1009Plan.md §18.4) 동안 true — 조작을 멈춘다. 켠 쪽(WitchRevealCamera)이 끝나면 되돌린다.
    public static bool CutsceneActive { get; set; }

    // ESC 메뉴(나가기 확인창 포함)가 열려 있는 동안 true(EscapeVisualPlan.md §1.2). 키 입력에 더해 시점 회전도 막는다.
    public static bool IsMenuOpen { get; set; }

    // 이동 입력(x=좌우, y=앞뒤), 각 축 -1~1. 설정한 4개 키 + 방향키(고정 보조).
    public static Vector2 Move => IsGameplaySuppressed
        ? Vector2.zero
        : EditorMove != Vector2.zero ? EditorMove : new Vector2(
            Axis(KeyAction.MoveRight, KeyCode.RightArrow) - Axis(KeyAction.MoveLeft, KeyCode.LeftArrow),
            Axis(KeyAction.MoveForward, KeyCode.UpArrow) - Axis(KeyAction.MoveBack, KeyCode.DownArrow));

    private static float Axis(KeyAction action, KeyCode secondary) => Input.GetKey(KeyBindings.Get(action)) || Input.GetKey(secondary) ? 1f : 0f;
    private static bool Down(KeyAction action) => Input.GetKeyDown(KeyBindings.Get(action));
    private static bool Held(KeyAction action) => Input.GetKey(KeyBindings.Get(action));
    private static bool Up(KeyAction action) => Input.GetKeyUp(KeyBindings.Get(action));

    // 카메라가 바라보는 방향 기준의 수평 이동 방향(정규화, 입력이 없으면 0). 쿠키·괴물 공용(3인칭 궤도 카메라 전제).
    public static Vector3 CameraRelativeMove(Transform cameraTransform)
    {
        if (cameraTransform == null) return Vector3.zero;
        Vector2 move = Move;
        Vector3 forward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
        Vector3 right = Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized;
        return (forward * move.y + right * move.x).normalized;
    }

    // 들린 채 좌우 연타로 빠져나가기(§69 C2) — 설정한 좌우 키 + 방향키.
    public static bool MoveLeftPressed => !IsGameplaySuppressed && (Down(KeyAction.MoveLeft) || Input.GetKeyDown(KeyCode.LeftArrow));
    public static bool MoveRightPressed => !IsGameplaySuppressed && (Down(KeyAction.MoveRight) || Input.GetKeyDown(KeyCode.RightArrow));

    public static bool RunHeld => !IsGameplaySuppressed && (Held(KeyAction.Run) || EditorRunHeld);
    public static bool JumpPressed => !IsGameplaySuppressed && Down(KeyAction.Jump);
    public static bool DodgePressed => !IsGameplaySuppressed && Down(KeyAction.Dodge);
    public static bool GrabPressed => !IsGameplaySuppressed && Down(KeyAction.Grab);
    public static bool InteractPressed => !IsGameplaySuppressed && (Down(KeyAction.Interact) || EditorTakeInteractPress());
    public static bool SkillPressed => !IsGameplaySuppressed && (Down(KeyAction.MonsterSkill) || EditorTakeSkillPress()); // 괴물 소음폭탄(§25.5 K)
    public static bool EditorSkillPress;
    private static bool EditorTakeSkillPress()
    {
        if (!EditorSkillPress) return false;
        EditorSkillPress = false;
        return true;
    }
    public static bool InteractHeld => !IsGameplaySuppressed && (Held(KeyAction.Interact) || EditorInteractHeld); // 상자·장치 길게 누르기(IHoldInteractable)

#if UNITY_EDITOR
    // Play Mode 자동 검증용(에디터 전용, 빌드에는 없다): E를 누른 것처럼 한 번 / 누르고 있는 것처럼.
    // 누름은 처음 읽힌 프레임 한 번 동안만 true다(GetKeyDown처럼 같은 프레임의 여러 읽기에 모두 보인다).
    public static bool EditorInteractPress;
    public static bool EditorInteractHeld;
    public static bool EditorSpectateNextPress;
    public static Vector2 EditorMove; // 이동 키를 누른 것처럼(괴물·쿠키 걷기 소리 시험)
    public static bool EditorRunHeld; // 달리기 키를 누른 것처럼(들고 달리기 자세 시험)
    private static int editorPressFrame = -1, editorSpectateFrame = -1;
    private static bool EditorTakeInteractPress() => TakeEditorPress(ref EditorInteractPress, ref editorPressFrame);
    private static bool EditorTakeSpectateNextPress() => TakeEditorPress(ref EditorSpectateNextPress, ref editorSpectateFrame);
    private static bool TakeEditorPress(ref bool request, ref int frame)
    {
        if (request)
        {
            request = false;
            frame = Time.frameCount;
        }
        return frame == Time.frameCount;
    }
#else
    private const bool EditorInteractHeld = false;
    private static bool EditorTakeInteractPress() => false;
    private static bool EditorTakeSpectateNextPress() => false;
    private static readonly Vector2 EditorMove = Vector2.zero;
    private const bool EditorRunHeld = false;
#endif
    // public static bool MonsterGrabPressed => !IsGameplaySuppressed && !ShowCursorHeld && (Down(KeyAction.MonsterGrab) || EditorTakeGrabPress()); // 술래 잡기(§69 F3)
    public static bool MonsterGrabPressed => !IsGameplaySuppressed && !ShowCursorHeld && !BazookaAiming && !WarpMapOpen && (Down(KeyAction.MonsterGrab) || EditorTakeGrabPress()); // 술래 잡기(§69 F3) — §90 바주카 조준 중에는 잡지 않는다
    // §90 B3 바주카포: 조준 중(우클릭 = 시점 키)에는 잡기·돌진이 막히고, 잡기 키(좌클릭)가 발사.
    public static bool BazookaAiming;
    public static bool WarpMapOpen;   // §90 T2 건물 고르기 지도가 떠 있으면 좌클릭은 고르기(잡기 아님)
    public static bool BazookaFirePressed => !IsGameplaySuppressed && !ShowCursorHeld && (Down(KeyAction.MonsterGrab) || EditorTakeFirePress());
    public static bool EditorFirePress;
    private static bool EditorTakeFirePress() { bool p = EditorFirePress; EditorFirePress = false; return p; }
    public static bool EditorAimHeld;
    public static bool BazookaAimHeld => !IsGameplaySuppressed && (Held(KeyAction.MonsterAim) || EditorAimHeld); // §109 KB1 술래 전용 키
    // §90 T2 술래 순간이동: T = 건물 고르기 창 열기·닫기, 1~4 = 고르기.
    public static bool MonsterWarpPressed => !IsGameplaySuppressed && (Down(KeyAction.MonsterWarp) || EditorTakeWarpPress());
    public static bool EditorWarpPress;
    private static bool EditorTakeWarpPress() { bool p = EditorWarpPress; EditorWarpPress = false; return p; }
    public static int WarpPickPressed()
    {
        if (IsGameplaySuppressed) return -1;
        for (int i = 0; i < 4; i++) if (Down(KeyAction.Slot1 + i)) return i;
        if (Input.GetKeyDown(KeyCode.Alpha5)) return 4;   // §99.5 5번째 건물(술래는 아이템 칸이 없어 숫자 5를 그대로 쓴다)
        return -1;
    }
    public static bool EditorGrabPress;
    private static bool EditorTakeGrabPress() { bool p = EditorGrabPress; EditorGrabPress = false; return p; }
    // public static bool TentacleDashPressed => !IsGameplaySuppressed && Down(KeyAction.MonsterDash);
    public static bool TentacleDashPressed => !IsGameplaySuppressed && !BazookaAiming && (Down(KeyAction.MonsterDash) || EditorTakeDashPress());   // §90 바주카 조준 중에는 돌진하지 않는다
    public static bool EditorDashPress;   // Play Mode 검증(§106 D6): 돌진 키를 누른 것처럼 한 번
    private static bool EditorTakeDashPress() { bool p = EditorDashPress; EditorDashPress = false; return p; }
    public static bool SearchBombPressed => !IsGameplaySuppressed && (Down(KeyAction.MonsterSearch) || EditorTakeSearchPress()); // 술래 수색 폭탄(§68 GP5)
    public static bool EditorSearchPress;
    private static bool EditorTakeSearchPress() { bool p = EditorSearchPress; EditorSearchPress = false; return p; }
    // 인벤토리(EscapePlan.md §1.9): G키로 떨어뜨리기, 숫자키 1~4로 칸 고르기, 마우스로 도구 쓰기.
    public static bool DancePressed => !IsGameplaySuppressed && Down(KeyAction.Dance); // 춤(§44.9)
    public static bool DropPressed => !IsGameplaySuppressed && Down(KeyAction.Drop);
    public static bool UseToolHeld => !IsGameplaySuppressed && (Held(KeyAction.UseTool) || EditorUseToolHeld); // §109 R8 대기실 녹음기(누르고 있는 동안 녹음)
    public static bool EditorUseToolHeld;
    public static bool UseToolPressed => !IsGameplaySuppressed && (Down(KeyAction.UseTool) || EditorTakeUseToolPress());
    public static bool EditorUseToolPress; // 에디터 시험용(한 번 누름) — §82 H1 헬리콥터 모자
    private static int editorUseToolFrame = -1;
    private static bool EditorTakeUseToolPress() // 그 프레임 동안 계속 true — 같은 프레임에 여러 곳이 읽어도(춤 취소·인벤토리) 모두 본다
    {
        if (EditorUseToolPress) { EditorUseToolPress = false; editorUseToolFrame = Time.frameCount; }
        return editorUseToolFrame == Time.frameCount;
    }

    // 눌린 칸 번호(1~4 → 0~3), 없으면 -1.
    public static int SlotKeyPressed
    {
        get
        {
            if (IsGameplaySuppressed) return -1;
            for (int i = 0; i < 4; i++)
                if (Down(KeyAction.Slot1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i)) return i; // 숫자판은 고정 보조 키
            return -1;
        }
    }

    public static bool SpectateNextPressed => !IsGameplaySuppressed && (Down(KeyAction.SpectateNext) || EditorTakeSpectateNextPress());
    public static bool ChatSubmitReleased => Up(KeyAction.Chat);
    // 대기실 음성 채팅 "누르면서 말하기"(§26 H11). 채팅 입력 중에는 말하지 않는다.
    public static bool PushToTalkHeld => !chatSuppressed && Held(KeyAction.PushToTalk);

    public static float SlotWheelDelta => Input.mouseScrollDelta.y; // 마우스 휠 — 인벤토리 칸 고르기

    public static bool CameraRotateHeld => Held(KeyAction.CameraRotate);
    public static bool CameraRotatePressed => !IsMenuOpen && Down(KeyAction.CameraRotate);
    // 마우스 감도(§74 P5, 쿠키·괴물 공용)를 곱한다. 시험용 EditorLook은 감도와 무관하게 그대로 더한다.
    public static Vector2 CameraRotateDelta => IsMenuOpen ? Vector2.zero
        : new Vector2(Input.GetAxis(Bindings.MouseXAxis), Input.GetAxis(Bindings.MouseYAxis)) * MouseSensitivity.Value + EditorLook;
    public static Vector2 EditorLook; // 마우스를 움직인 것처럼(Play Mode 시점 시험, §59 CL5)

    // 참가자 목록(§59 PL1): 누르고 있는 동안. 채팅 입력 중에는 열지 않는다.
    public static bool PlayerListHeld => !chatSuppressed && (Held(KeyAction.PlayerList) || EditorPlayerListHeld);
    public static bool EditorPlayerListHeld;
    // 커서 보이기(§59 CL): 누르고 있는 동안 커서를 풀고 시점을 멈춘다(대기실 버튼 누르기).
    public static bool ShowCursorHeld => Held(KeyAction.ShowCursor) || EditorShowCursorHeld;
    public static bool EditorShowCursorHeld;
    public static bool IsChatting => chatSuppressed;

    // 표정 바퀴(Request1202Plan.md 8.2 "입력"): 누르면 열고, 누르고 있는 동안 떠 있고, 떼면 고른다. 열지 말지(E7~E9)는 EmoteWheelInput이 정한다.
    public static bool EmoteWheelPressed => !IsGameplaySuppressed && (Down(KeyAction.EmoteWheel) || EditorTakeEmoteWheelPress());
    public static bool EmoteWheelHeld => Held(KeyAction.EmoteWheel) || EditorEmoteWheelHeld;
    public static bool EmoteWheelReleased => Up(KeyAction.EmoteWheel);
    public static bool EditorEmoteWheelPress;
    public static bool EditorEmoteWheelHeld;
    private static bool EditorTakeEmoteWheelPress() { bool p = EditorEmoteWheelPress; EditorEmoteWheelPress = false; return p; }
    // 표정 바퀴가 떠 있는 동안 true — 커서를 풀고 시점을 멈춘다(CursorPolicy, E5). 이동은 막지 않는다. 켠 쪽(EmoteWheelInput)이 닫을 때 되돌린다.
    public static bool EmoteWheelOpen;

    // 1인칭 시점 회전(GameFixPlan.md F6): 우클릭 없이 마우스 이동만으로 돌린다. 채팅 중에는 멈춘다.
    public static Vector2 LookDelta => IsGameplaySuppressed ? Vector2.zero : CameraRotateDelta;
}
