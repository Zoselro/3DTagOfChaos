using UnityEngine;

namespace TagOfChaos.Networking
{
    // NET_PHOTON 빌드에서만 컴파일된다(asmdef defineConstraints). 스위치 목록에 "photon"을 올린다.
    internal static class PhotonBackendRegistration
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void RegisterOnPlay() => Register();

#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
        private static void RegisterInEditor() => Register();
#endif

        private static void Register() => NetBackendRegistry.Register(NetModes.Photon, () => new PhotonBackend());
    }
}
