using TagOfChaos.Networking;
using UnityEngine;

// 로비 닉네임 출처(Request1127 6부 G2). 닉네임 입력칸을 없앴다 — Steam은 프로필 이름을 그대로 쓰고, 프로필이 없는 방식
// (Photon·Local 개발)은 PC마다 저장되는 자동 이름 "Player####"(사용자 결정 Q4)을 쓴다. 구체 타입 검사 없이 백엔드가 이름을 주는지로 고른다.
public interface INicknameSource
{
    string Resolve();
}

// Steam: SteamBackend.Nickname = SteamFriends.GetPersonaName()
public sealed class BackendNickname : INicknameSource
{
    public string Resolve() => Net.Lobby.Nickname;
}

// Photon·Local: 저장된 이름, 없으면 만들어 저장(예전 입력칸의 기본값과 같은 규칙)
public sealed class GeneratedNickname : INicknameSource
{
    public const string PrefKey = "TagOfChaos.Nickname";

    public string Resolve()
    {
        string saved = PlayerPrefs.GetString(PrefKey, string.Empty);
        if (!string.IsNullOrEmpty(saved)) return saved;
        saved = "Player" + Random.Range(1000, 10000);
        PlayerPrefs.SetString(PrefKey, saved);
        PlayerPrefs.Save();
        return saved;
    }
}

public static class LobbyNickname
{
    // 백엔드가 이름을 주면(Steam) 그것, 아니면 만든 이름. 같은 세션의 Photon에서 이미 정한 이름도 "백엔드가 주는 이름"이다.
    public static INicknameSource For(string backendName) =>
        string.IsNullOrEmpty(backendName) ? (INicknameSource)new GeneratedNickname() : new BackendNickname();

    public static string Apply()
    {
        string name = For(Net.Lobby.Nickname).Resolve();
        Net.Lobby.Nickname = name; // Steam은 setter가 무시(프로필 이름 유지), Photon은 PhotonNetwork.NickName
        return name;
    }
}
