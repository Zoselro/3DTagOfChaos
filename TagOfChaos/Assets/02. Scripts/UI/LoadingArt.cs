// 로딩 화면 그림 고르기(Request1202Plan.md 11장). 화면 그리기(LoadingOverlay)와 나눈 순수 함수 묶음 — 시험이 씬 없이 부른다.
// 갈 곳은 지금 활성 씬으로 판단한다: 맵에서 불러오는 중이면 대기실, 대기실에서 불러오는 중이면 방의 맵(RoomScene).
// 그림은 Resources/UI/Loading/<이름>_Loading. 대기실 그림 이름은 Lobby. 모르는 씬이면 null(예전 어두운 패널).
public static class LoadingArt
{
    public const string Folder = "UI/Loading/";
    public const string Suffix = "_Loading";
    public const string LobbyArt = "Lobby";

    // 활성 씬과 방의 씬으로 지금 불러오는 곳. 이름이 없으면 null.
    // 처음 로비(LobbyScene)에서는 방이 맵에 있을 때(진행 중인 판에 늦게 들어감)만 그 맵, 대기실로 들어가거나 모르면 null(예전 어두운 패널 그대로).
    // 활성 씬이 이미 방의 씬이면(불러오기가 끝나 막 바뀐 때) 그 씬 자체 — 대기실에서 맵을 불러 막 들어온 순간을 "맵 → 대기실"로 오판하지 않게.
    public static string Destination(string activeScene, string roomScene)
    {
        if (string.IsNullOrEmpty(activeScene)) return null;
        if (activeScene == SceneNames.Lobby) return SceneNames.IsMapScene(roomScene) ? roomScene : null;
        if (activeScene == SceneNames.GameLobby) return roomScene;
        if (activeScene == roomScene) return activeScene;
        return SceneNames.GameLobby;
    }

    // 씬 이름 → 그림 이름. 대기실 → Lobby, 맵(Test_ 포함) → 맵 이름, 그 밖 → null.
    public static string ArtName(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName)) return null;
        if (sceneName == SceneNames.GameLobby) return LobbyArt;
        string map = SceneNames.MapOf(sceneName);
        return System.Array.IndexOf(SceneNames.RealMapScenes, map) >= 0 ? map : null;
    }

    // 씬 이름 → Resources 경로(없으면 null).
    public static string ResourcePath(string sceneName)
    {
        string art = ArtName(sceneName);
        return art == null ? null : PathOf(art);
    }

    public static string PathOf(string artName) => Folder + artName + Suffix;

    // 불러오는 중일 때 띄울 그림 경로.
    public static string ForLoad(string activeScene, string roomScene) => ResourcePath(Destination(activeScene, roomScene));
}

// 로딩 문구 "Loading....(n %)". 점은 1~4개로 돌고, 남는 점 자리는 투명하게 남겨 글자 폭을 고정한다.
public static class LoadingCaption
{
    public const int MaxDots = 4;
    public const float DotSeconds = 0.25f;
    private const string Hide = "<alpha=#00>";
    private const string Show = "<alpha=#FF>";

    public static int DotsAt(float unscaledTime) => 1 + (int)(UnityEngine.Mathf.Max(0f, unscaledTime) / DotSeconds) % MaxDots;

    public static int Percent(float progress01) => UnityEngine.Mathf.Clamp(UnityEngine.Mathf.RoundToInt(progress01 * 100f), 0, 100);

    public static string Format(int dots, int percent)
    {
        dots = UnityEngine.Mathf.Clamp(dots, 1, MaxDots);
        percent = UnityEngine.Mathf.Clamp(percent, 0, 100);
        string shown = new string('.', dots);
        string hidden = dots < MaxDots ? Hide + new string('.', MaxDots - dots) + Show : string.Empty;
        return "Loading" + shown + hidden + "(" + percent + " %)";
    }

    // 꾸밈 태그를 뺀 글자(시험·로그용).
    public static string Plain(string caption) => caption?.Replace(Hide, string.Empty).Replace(Show, string.Empty);
}
