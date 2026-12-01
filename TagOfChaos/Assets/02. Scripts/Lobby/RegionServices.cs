using TagOfChaos.Networking;

// 서버 지역 접속 계약(AgentPlan.md 4.5, 12차 X-01). 지역 고르기·옮기기는 Photon만 가진 기능이라 그 구현은 Photon 전용 어셈블리
// (TagOfChaos.Photon, NET_PHOTON일 때만 컴파일)에 있고 스스로 등록한다. 등록이 없으면(출시 빌드 = Steam만) 빈 구현이 남는다.
// 로비 코드는 이 계약만 보므로 Photon 타입을 만질 수 없다(컴파일러가 막는다).
public interface IRegionService
{
    bool Available { get; }         // 지역 접속 구현이 있나(없으면 로비가 지역 칸을 숨긴다)
    string ConnectedRegion { get; } // 지금 접속한 지역 코드(접속 전이면 null)
    bool Connected { get; }         // 지역 서버에 붙어 있다(다시 붙는 중 포함)
    bool Ready { get; }             // 요청을 보낼 수 있다
    bool InLobby { get; }

    void Prepare(string gameVersion);   // 로비 씬 시작 때: 씬 자동 동기화·빌드 버전
    void Connect(string region);
    void Disconnect();
    void JoinLobby();
    void LeaveLobby();
    // 지역 옮기기(RegionMove): 같은 이름의 방에 들어가거나, 먼저 도착했으면 만든다. initialState는 방을 만들 때 넣을 값.
    void JoinOrCreate(string roomName, int maxPlayers, NetProps initialState);

    void AddListener(IRegionListener listener);
    void RemoveListener(IRegionListener listener);
}

// 지역 접속 알림. 붙어 있는 동안만 받는다(로비 화면이 켜져 있을 때).
public interface IRegionListener
{
    void OnRegionConnected(string serverRegion);
    void OnRegionDisconnected();
    void OnRegionLobbyJoined();
    void OnRegionLobbyLeft();
}

public static class RegionServices
{
    private static IRegionService current = new NoRegions();

    public static IRegionService Current => current;

    public static void Register(IRegionService service) => current = service ?? new NoRegions();

    private sealed class NoRegions : IRegionService
    {
        public bool Available => false;
        public string ConnectedRegion => null;
        public bool Connected => false;
        public bool Ready => false;
        public bool InLobby => false;
        public void Prepare(string gameVersion) { }
        public void Connect(string region) { }
        public void Disconnect() { }
        public void JoinLobby() { }
        public void LeaveLobby() { }
        public void JoinOrCreate(string roomName, int maxPlayers, NetProps initialState) { }
        public void AddListener(IRegionListener listener) { }
        public void RemoveListener(IRegionListener listener) { }
    }
}
