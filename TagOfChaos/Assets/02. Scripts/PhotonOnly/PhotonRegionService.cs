using System.Collections.Generic;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using TagOfChaos.Networking;

// 지역 접속 계약(IRegionService)의 Photon 구현(AgentPlan.md 4.5). 예전 LobbyController가 직접 하던 PUN 호출과 콜백을 옮겼다.
// 알림은 듣는 쪽(로비 화면)이 붙어 있는 동안만 PUN 콜백 목록에 올라간다 — 예전 MonoBehaviourPunCallbacks.OnEnable/OnDisable과 같다.
internal sealed class PhotonRegionService : IRegionService, IConnectionCallbacks, ILobbyCallbacks
{
    private readonly List<IRegionListener> listeners = new List<IRegionListener>();

    public bool Available => true;
    public string ConnectedRegion => PhotonNetwork.IsConnected ? RegionCodes.Normalize(PhotonNetwork.CloudRegion) : null;
    public bool Connected => PhotonNetwork.IsConnected;
    public bool Ready => PhotonNetwork.IsConnectedAndReady;
    public bool InLobby => PhotonNetwork.InLobby;

    public void Prepare(string gameVersion)
    {
        PhotonNetwork.AutomaticallySyncScene = true;
        PhotonNetwork.GameVersion = gameVersion;
    }

    // 설정 에셋은 건드리지 않고 사본에 지역만 넣어 접속한다(ConnectToRegion은 PUN에서 사용 중단 예정).
    public void Connect(string region)
    {
        var settings = new AppSettings();
        PhotonNetwork.PhotonServerSettings.AppSettings.CopyTo(settings);
        settings.FixedRegion = region;
        PhotonNetwork.ConnectUsingSettings(settings);
    }

    public void Disconnect() => PhotonNetwork.Disconnect();
    public void JoinLobby() => PhotonNetwork.JoinLobby();
    public void LeaveLobby() => PhotonNetwork.LeaveLobby();

    public void JoinOrCreate(string roomName, int maxPlayers, NetProps initialState)
    {
        var props = new Hashtable();
        if (initialState != null)
            foreach (KeyValuePair<string, object> kv in initialState) props[kv.Key] = kv.Value;
        var options = new RoomOptions { MaxPlayers = maxPlayers, CustomRoomProperties = props };
        PhotonNetwork.JoinOrCreateRoom(roomName, options, TypedLobby.Default);
    }

    public void AddListener(IRegionListener listener)
    {
        if (listener == null || listeners.Contains(listener)) return;
        listeners.Add(listener);
        if (listeners.Count == 1) PhotonNetwork.AddCallbackTarget(this);
    }

    public void RemoveListener(IRegionListener listener)
    {
        if (!listeners.Remove(listener)) return;
        if (listeners.Count == 0) PhotonNetwork.RemoveCallbackTarget(this);
    }

    // ---------------- PUN 콜백 → 알림 ----------------

    public void OnConnectedToMaster()
    {
        string region = PhotonNetwork.CloudRegion;
        for (int i = listeners.Count - 1; i >= 0; i--) if (i < listeners.Count) listeners[i].OnRegionConnected(region);
    }

    public void OnDisconnected(DisconnectCause cause)
    {
        for (int i = listeners.Count - 1; i >= 0; i--) if (i < listeners.Count) listeners[i].OnRegionDisconnected();
    }

    public void OnJoinedLobby()
    {
        for (int i = listeners.Count - 1; i >= 0; i--) if (i < listeners.Count) listeners[i].OnRegionLobbyJoined();
    }

    public void OnLeftLobby()
    {
        for (int i = listeners.Count - 1; i >= 0; i--) if (i < listeners.Count) listeners[i].OnRegionLobbyLeft();
    }

    public void OnConnected() { }
    public void OnRegionListReceived(RegionHandler regionHandler) { }
    public void OnCustomAuthenticationResponse(Dictionary<string, object> data) { }
    public void OnCustomAuthenticationFailed(string debugMessage) { }
    public void OnRoomListUpdate(List<RoomInfo> roomList) { }
    public void OnLobbyStatisticsUpdate(List<TypedLobbyInfo> lobbyStatistics) { }
}
