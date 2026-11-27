// 결과 화면 "로비로 이동" 규칙(Request1127 6부 G9, 사용자 결정): 방 주인(방을 만든 사람)이 누르면 모두, 다른 사람은 혼자 먼저,
// 카운트다운이 끝나면 모두. 순수 판단이라 EditMode로 시험한다.
public enum LobbyButtonAction
{
    MoveEveryone,
    MoveSelf,
}

public static class ReturnToLobbyRules
{
    public static LobbyButtonAction OnPress(bool isRoomOwner) => isRoomOwner ? LobbyButtonAction.MoveEveryone : LobbyButtonAction.MoveSelf;

    // 진행 방장이 받아들이는 "모두 이동" 요청: 결과가 나온 판에서 방 주인이 보냈거나, 카운트다운이 끝난 사람이 보냈다.
    // 방이 이미 대기실로 가는 중이면(roomInLobby) 받을 필요가 없다.
    public static bool Accept(int sender, int roomOwner, bool resultShown, bool countdownDone, bool roomInLobby) =>
        !roomInLobby && resultShown && sender > 0 && (sender == roomOwner || countdownDone);
}
