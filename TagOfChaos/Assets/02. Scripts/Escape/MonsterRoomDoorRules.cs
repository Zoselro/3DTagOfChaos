// 술래방 문 규칙(Request1127 6부 G1) — 모습(열림)과 막힘(통과)을 나눈다. 순수 판단이라 EditMode로 시험한다.
public static class MonsterRoomDoorRules
{
    // 준비 시간이 끝나면 문이 열린다 — 모두에게 같은 모습(단계는 공유 상태에서 오므로 Photon·Steam 같음)
    public static bool IsOpen(GamePhase phase) => phase != GamePhase.Prepare && phase != GamePhase.Lobby;

    // 내 화면에서 문 충돌체를 끌지: 열렸고 내 캐릭터가 술래일 때만. 쿠키는 열린 문에도 막힌다(사용자 결정 Q1)
    public static bool PassableForMe(bool open, bool localIsMonster) => open && localIsMonster;
}
