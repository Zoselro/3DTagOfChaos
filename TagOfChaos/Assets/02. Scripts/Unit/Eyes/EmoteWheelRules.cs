// 표정 바퀴를 열 수 있는지(순수 계산, Request1202Plan.md 8.1 E7·E8·E9·E10). 값을 모으는 곳은 EmoteWheelInput.
public struct EmoteWheelConditions
{
    public bool TitleScene;   // E7 첫 화면(LobbyScene)
    public bool Monster;      // E8 술래
    public bool Spectating;   // E9 관전(탈출·맵을 떠남 포함)
    public bool Broken;       // E9 부서짐
    public bool Carried;      // E9 잡혀 들림(쿠키·술래)
    public bool Hidden;       // E9 상자·옷장·탈것 안에 숨음
    public bool Cutscene;     // E9 컷신·연출
    public bool Chatting;     // E9 채팅 입력
    public bool Menu;         // E9 ESC 메뉴·확인창·결과 화면
}

public static class EmoteWheelRules
{
    // E9: 지금 바퀴를 쓸 수 없는 상태.
    public static bool IsBlocked(in EmoteWheelConditions c) =>
        c.Spectating || c.Broken || c.Carried || c.Hidden || c.Cutscene || c.Chatting || c.Menu;

    public static bool CanOpen(in EmoteWheelConditions c) => !c.TitleScene && !c.Monster && !IsBlocked(c);

    // E10: 열린 중에 이렇게 되면 바로 닫고 고른 것은 없던 일로 한다.
    public static bool ShouldCancel(in EmoteWheelConditions c) => c.Monster || IsBlocked(c);

    // Request1202Plan.md 9.1: releasing the key this soon after opening is a tap and cancels (no pick, no cooldown).
    public const float TapCancelSeconds = 0.15f;

    public static bool IsTapCancel(float openSeconds) => openSeconds < TapCancelSeconds;
}
