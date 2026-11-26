using TagOfChaos.Networking;
using UnityEditor;

// 에디터에서 쓸 네트워크 방식(§115.4.10 스위치). 실행 옵션 -net이 있으면 그쪽이 먼저다.
// 빌드에 없는 방식(예: NET_STEAM 없이 Steam)은 메뉴가 회색이 된다.
public static class NetModeMenu
{
    private const string Root = "Tools/TagOfChaos/Network Mode/";

    [MenuItem(Root + "Build Default", false, 0)]
    private static void UseDefault() => EditorPrefs.DeleteKey(NetBackendFactory.EditorPrefKey);

    [MenuItem(Root + "Build Default", true)]
    private static bool UseDefaultCheck()
    {
        Menu.SetChecked(Root + "Build Default", string.IsNullOrEmpty(NetBackendFactory.EditorMode));
        return true;
    }

    [MenuItem(Root + "Photon", false, 11)]
    private static void UsePhoton() => Set(NetModes.Photon);

    [MenuItem(Root + "Photon", true)]
    private static bool UsePhotonCheck() => Check("Photon", NetModes.Photon);

    [MenuItem(Root + "Steam", false, 12)]
    private static void UseSteam() => Set(NetModes.Steam);

    [MenuItem(Root + "Steam", true)]
    private static bool UseSteamCheck() => Check("Steam", NetModes.Steam);

    [MenuItem(Root + "Local (offline)", false, 13)]
    private static void UseLocal() => Set(NetModes.Local);

    [MenuItem(Root + "Local (offline)", true)]
    private static bool UseLocalCheck() => Check("Local (offline)", NetModes.Local);

    private static void Set(string mode)
    {
        EditorPrefs.SetString(NetBackendFactory.EditorPrefKey, mode);
        UnityEngine.Debug.Log("[Net] Editor network mode set to '" + mode + "' (applies on next Play).");
    }

    private static bool Check(string label, string mode)
    {
        Menu.SetChecked(Root + label, NetBackendFactory.EditorMode == mode);
        return NetBackendRegistry.IsAvailable(mode) && !EditorApplication.isPlaying;
    }
}
