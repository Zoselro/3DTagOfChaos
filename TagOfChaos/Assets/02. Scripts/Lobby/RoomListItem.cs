// using Photon.Realtime;
using TagOfChaos.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RoomListItem : MonoBehaviour
{
    [SerializeField] private TMP_Text roomNameText;
    [SerializeField] private TMP_Text playerCountText;
    [SerializeField] private Button joinButton;

    private string roomName;
    private LobbyController lobby;

    private void Awake()
    {
        joinButton.onClick.AddListener(() => lobby.JoinRoom(roomName));
    }

    // public void Refresh(RoomInfo info, LobbyController owner) … (§115 S3: 감싸는 층 방 목록 한 줄을 받는다)
    public void Refresh(RoomListing info, LobbyController owner)
    {
        lobby = owner;
        roomName = info.Key;                                  // 들어갈 때 쓰는 열쇠(Photon: 방 이름, Steam: 로비 번호)
        roomNameText.text = info.Name;
        playerCountText.text = $"{info.PlayerCount} / {info.MaxPlayers}"; // 1/4, 2/4 ...
        joinButton.interactable = info.IsOpen; // 방장이 이미 게임을 시작했으면 비활성화 (0.1-5)
    }
}
