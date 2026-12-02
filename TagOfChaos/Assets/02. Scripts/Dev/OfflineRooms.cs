// 혼자 시험하는 방(오프라인 방) 계약(AgentPlan.md 4.5, 12차 X-01). 오프라인 방은 Photon 오프라인 모드만 가진 기능이라 구현은
// Photon 전용 어셈블리(TagOfChaos.Photon)에 있고 스스로 등록한다. 등록이 없으면(출시 빌드) 오프라인 방이 없다.
public interface IOfflineRoom
{
    bool Active { get; set; }     // 오프라인 모드(켜면 서버 없이 혼자 방을 만든다)
    bool HasLocalPlayer { get; }  // 내 플레이어 정보가 있나
    void CreateRoom(string roomName);
}

public static class OfflineRooms
{
    private static IOfflineRoom current = new None();

    public static IOfflineRoom Current => current;

    public static void Register(IOfflineRoom room) => current = room ?? new None();

    private sealed class None : IOfflineRoom
    {
        public bool Active { get => false; set { } }
        public bool HasLocalPlayer => true;
        public void CreateRoom(string roomName) { }
    }
}
