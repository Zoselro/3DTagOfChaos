using Steamworks;
using UnityEngine;

namespace TagOfChaos.Networking
{
    // NET_STEAM 빌드에서만 컴파일된다(asmdef defineConstraints). 스위치 목록에 "steam"을 올린다.
    internal static class SteamBackendRegistration
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void RegisterOnPlay() => Register();

#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
        private static void RegisterInEditor() => Register();
#endif

        private static void Register() => NetBackendRegistry.Register(NetModes.Steam, () => new SteamBackend());

        // 출시 빌드(개발용 앱 480이 아니고, 개발 빌드도 아닐 때): Steam으로 켜지 않았으면 Steam을 거쳐 다시 실행한다.
        // 개발 중에는 실행 파일 옆(에디터는 프로젝트 폴더)의 steam_appid.txt(480)가 이 단계를 건너뛰게 한다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void RestartThroughSteamIfNeeded()
        {
            if (Application.isEditor || Debug.isDebugBuild || SteamBackend.AppId == 480) return;
            if (SteamAPI.RestartAppIfNecessary(new AppId_t(SteamBackend.AppId))) Application.Quit();
        }
    }
}
