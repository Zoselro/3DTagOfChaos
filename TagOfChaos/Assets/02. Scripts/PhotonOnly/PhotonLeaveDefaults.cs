using System.Collections.Generic;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

// 방을 나가면 씬 불러오기 도중 이탈 등으로 바뀐 PUN 전역 설정을 되돌린다(AgentPlan.md 4.5 — 예전 RoomExitController.OnLeftRoom의 한 줄).
internal sealed class PhotonLeaveDefaults : IMatchmakingCallbacks
{
    private static PhotonLeaveDefaults instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (instance != null) return;
        instance = new PhotonLeaveDefaults();
        PhotonNetwork.AddCallbackTarget(instance);
        Application.quitting += () =>
        {
            if (instance == null) return;
            PhotonNetwork.RemoveCallbackTarget(instance);
            instance = null;
        }; // 에디터 Play 끝
    }

    public void OnLeftRoom() => PhotonNetwork.KeepAliveInBackground = NetworkDefaults.KeepAliveInBackgroundSeconds;

    public void OnFriendListUpdate(List<FriendInfo> friendList) { }
    public void OnCreatedRoom() { }
    public void OnCreateRoomFailed(short returnCode, string message) { }
    public void OnJoinedRoom() { }
    public void OnJoinRoomFailed(short returnCode, string message) { }
    public void OnJoinRandomFailed(short returnCode, string message) { }
}
