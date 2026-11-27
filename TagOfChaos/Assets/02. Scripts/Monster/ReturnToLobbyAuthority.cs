using TagOfChaos.Networking;
using UnityEngine;

// 결과 화면의 "모두 대기실로" 요청을 받는 진행 방장 쪽(Request1127 6부 G9). 진행 방장이 결과 화면에서 혼자 먼저 대기실로 갔어도
// 받을 수 있게 씬과 무관하게 남는다(결과 화면 컴포넌트는 맵 씬과 함께 사라진다). 요청은 감싸는 층(NetEvents)으로 온다 — Photon·Steam 같음.
public sealed class ReturnToLobbyAuthority : NetBehaviour
{
    private static ReturnToLobbyAuthority instance;
    private NetEventListener listener;

    public static int Accepted { get; private set; } // 시험·로그용

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject(nameof(ReturnToLobbyAuthority));
        DontDestroyOnLoad(go);
        instance = go.AddComponent<ReturnToLobbyAuthority>();
    }

    public override void OnEnable()
    {
        base.OnEnable();
        if (listener == null) listener = new NetEventListener(OnNetEvent, NetEventCodes.ReturnToLobbyRequest);
        listener.Enable();
    }

    public override void OnDisable()
    {
        base.OnDisable();
        if (listener != null) listener.Disable();
    }

    // 방식이 바뀌면(Net.Replace) 새 메신저에 다시 붙는다(같으면 아무것도 하지 않는다)
    private void Update() => listener?.Enable();

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private void OnNetEvent(NetEvent e)
    {
        if (e.Code != NetEventCodes.ReturnToLobbyRequest || !Net.Session.IsHost) return;
        bool countdownDone = e.Data is bool b && b;
        bool resultShown = RoomState.TryGetInt(NetKeys.GameResult, out _);
        bool roomInLobby = RoomSceneFollower.RoomScene() == SceneNames.GameLobby;
        if (!ReturnToLobbyRules.Accept(e.Sender, RoomState.HostActor(), resultShown, countdownDone, roomInLobby))
        {
            Debug.Log($"[ReturnToLobby] Ignored a request from actor {e.Sender} (owner {RoomState.HostActor()}, result {resultShown}, countdown {countdownDone}, lobby {roomInLobby}).");
            return;
        }
        Accepted++;
        Debug.Log($"[ReturnToLobby] Actor {e.Sender} asked to move everyone to the lobby (countdown done: {countdownDone}).");
        RoomSceneTransition.LoadLevelForRoom(SceneNames.GameLobby);
    }
}
