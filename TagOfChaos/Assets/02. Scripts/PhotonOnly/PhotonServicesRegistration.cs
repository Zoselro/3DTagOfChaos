using UnityEngine;

// Photon 전용 어셈블리(TagOfChaos.Photon, NET_PHOTON일 때만 컴파일)가 게임 쪽 계약에 자기 구현을 올린다(AgentPlan.md 4.5).
// 감싸는 층 방식 등록(PhotonBackendRegistration)과 같은 방식 — 출시 빌드(NET_STEAM만)에는 이 어셈블리가 없어 빈 구현이 남는다.
internal static class PhotonServicesRegistration
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void RegisterOnPlay() => Register();

#if UNITY_EDITOR
    [UnityEditor.InitializeOnLoadMethod]
    private static void RegisterInEditor() => Register();
#endif

    private static void Register()
    {
        RegionServices.Register(new PhotonRegionService());
        OfflineRooms.Register(new PhotonOfflineRoom());
        NetDiagnostics.Register(new PhotonDiagnostics());
    }
}
