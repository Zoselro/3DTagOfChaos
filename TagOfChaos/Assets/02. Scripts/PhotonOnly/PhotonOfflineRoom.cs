using Photon.Pun;

// 오프라인 방 계약(IOfflineRoom)의 Photon 구현(AgentPlan.md 4.5) — PUN 오프라인 모드.
internal sealed class PhotonOfflineRoom : IOfflineRoom
{
    public bool Active
    {
        get => PhotonNetwork.OfflineMode;
        set => PhotonNetwork.OfflineMode = value;
    }

    public bool HasLocalPlayer => PhotonNetwork.LocalPlayer != null;

    public void CreateRoom(string roomName) => PhotonNetwork.CreateRoom(roomName);
}
