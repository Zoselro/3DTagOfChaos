// 대기실 문지기(Request1127 6부 G9): 결과 화면에서 혼자 먼저 대기실로 온 사람은 걷기·대화만 한다. 가마솥·시작·방 설정은
// 방 전체가 대기실로 온 뒤(방의 씬 = 대기실)에만 연다. 방의 씬은 감싸는 층(Net.Scenes)에서 읽는다 — Photon·Steam 같음.
public static class LobbyGate
{
    public static bool RoomArrived(string roomScene) => string.IsNullOrEmpty(roomScene) || roomScene == SceneNames.GameLobby;

    public static bool RoomArrivedNow() => RoomArrived(RoomSceneFollower.RoomScene());
}
