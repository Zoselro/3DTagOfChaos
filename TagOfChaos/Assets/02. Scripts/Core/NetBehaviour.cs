using TagOfChaos.Networking;
using UnityEngine;

// MonoBehaviourPunCallbacks 자리(Request1009Plan.md §115 S7). 게임 코드가 재정의하던 이름(OnJoinedRoom·OnLeftRoom·OnPlayerEnteredRoom·
// OnPlayerLeftRoom·OnMasterClientSwitched)을 그대로 두고, Photon 콜백 대신 감싸는 층 알림(Net.Session·Net.Lobby)으로 부른다.
// 켜질 때 지금 방식(backend)에 붙고, 꺼질 때 뗀다 — 방식이 바뀌어도(Net.Replace) 다음에 켜질 때 새 방식에 붙는다.
public abstract class NetBehaviour : MonoBehaviour
{
    private INetBackend attached;

    public virtual void OnEnable()
    {
        attached = Net.Backend;
        attached.Joined += HandleJoined;
        attached.Left += HandleLeft;
        attached.PlayerJoined += HandlePlayerJoined;
        attached.PlayerLeft += HandlePlayerLeft;
        attached.HostChanged += HandleHostChanged;
    }

    public virtual void OnDisable()
    {
        if (attached == null) return;
        attached.Joined -= HandleJoined;
        attached.Left -= HandleLeft;
        attached.PlayerJoined -= HandlePlayerJoined;
        attached.PlayerLeft -= HandlePlayerLeft;
        attached.HostChanged -= HandleHostChanged;
        attached = null;
    }

    private void HandleJoined() => OnJoinedRoom();
    private void HandleLeft() => OnLeftRoom();
    private void HandlePlayerJoined(PlayerId player) => OnPlayerEnteredRoom(NetPlayer.Of(player));
    private void HandlePlayerLeft(PlayerId player) => OnPlayerLeftRoom(NetPlayer.Of(player));
    private void HandleHostChanged(PlayerId previous, PlayerId current) => OnMasterClientSwitched(NetPlayer.Of(current));

    public virtual void OnJoinedRoom() { }
    public virtual void OnLeftRoom() { }
    public virtual void OnPlayerEnteredRoom(NetPlayer newPlayer) { }
    public virtual void OnPlayerLeftRoom(NetPlayer otherPlayer) { }
    public virtual void OnMasterClientSwitched(NetPlayer newMasterClient) { }
}
