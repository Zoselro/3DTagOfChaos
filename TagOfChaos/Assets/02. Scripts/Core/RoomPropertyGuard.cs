// 권위 속성 감시 계약(AgentPlan.md 4.5, 12차 X-01). Photon Cloud는 누구의 방 속성 쓰기든 받으므로, Photon 전용 어셈블리
// (TagOfChaos.Photon)의 PhotonRoomPropertyGuard가 속성 변경 이벤트의 보낸 사람을 기억하고 남의 조작을 되돌린다.
// 게임 코드는 받자마자 되돌릴 수 없는 동작(지역 이동·결과 화면 등) 앞에서 WrittenByMaster만 묻는다.
// 감시가 없으면(Steam·Local — 방장 복제 저장소가 쓰기 요청을 걸러 남이 쓸 수 없다) 막지 않는다.
public interface IRoomWriterCheck
{
    bool WrittenByMaster(string key);
}

public static class RoomPropertyGuard
{
    private static IRoomWriterCheck check;

    public static void Register(IRoomWriterCheck writerCheck) => check = writerCheck;

    // 이 방 키를 마지막으로 쓴 사람이 방장(또는 방금 바뀐 이전 방장)인지. 보낸 사람을 모르면 막지 않는다.
    public static bool WrittenByMaster(string key) => check == null || check.WrittenByMaster(key);
}
