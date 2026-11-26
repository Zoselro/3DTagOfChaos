using System;

namespace TagOfChaos.Networking
{
    // 네트워크 방식 하나 = 역할별 인터페이스를 모두 가진 것(§115.4.2). Photon·Steam·Local이 같은 자리에 들어간다.
    public interface INetBackend : INetSession, INetClock, INetMessenger, ILobbyService, IDisposable
    {
        string Name { get; }

        // 방·플레이어 공유 상태(§115.4.5) — 방식마다 맞는 저장소(Photon: 방 속성, Steam·Local: 방장 복제)
        INetState State { get; }

        // 방 전체 씬 맞추기(§115 S5) — Photon: LoadLevel·curScn, Steam·Local: 공유 상태 + SceneManager
        ISceneSync Scenes { get; }

        // 매 프레임 한 번: 받은 메시지 꺼내기(Photon은 PUN이 대신 꺼내 주므로 할 일이 거의 없다)
        void Tick();

        // 씬 로드 중에는 받은 메시지를 보류했다가 순서대로 푼다(지금의 IsMessageQueueRunning 자리)
        bool Holding { get; set; }
    }
}
