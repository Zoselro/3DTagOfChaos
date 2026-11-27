using System;
using UnityEngine;

namespace TagOfChaos.Networking
{
    // 게임이 부르는 유일한 창구(§115.4.10). 게임 코드는 Photon·Steam을 모르고 여기만 부른다.
    // 백엔드는 처음 쓰일 때 스위치(NetBackendFactory)가 한 번 고르고, 판 도중에는 바뀌지 않는다.
    // 역할별로 좁은 인터페이스만 내준다(인터페이스 분리) — 시계만 필요한 코드는 Net.Clock만 본다.
    public static class Net
    {
        private static INetBackend backend;

        public static event Action<INetBackend> BackendReady;

        public static INetBackend Backend
        {
            get
            {
                if (backend == null) Init(NetBackendFactory.Create());
                return backend;
            }
        }

        public static INetSession Session => Backend;
        public static INetClock Clock => Backend;
        public static INetMessenger Messages => Backend;
        public static ILobbyService Lobby => Backend;
        public static INetState State => Backend.State;
        public static ISceneSync Scenes => Backend.Scenes; // §115 S5

        public static string Mode => Backend.Name;
        public static bool HasBackend => backend != null;

        public static void Init(INetBackend chosen)
        {
            if (chosen == null) throw new ArgumentNullException(nameof(chosen));
            if (backend != null) throw new InvalidOperationException("[Net] Backend already selected: " + backend.Name);
            backend = chosen;
            _ = chosen.State; // 상태 저장소를 먼저 만들어 입장·메시지를 놓치지 않게
            if (Application.isPlaying)
            {
                NetRunner.Ensure();
                Debug.Log("[Net] Backend '" + chosen.Name + "' selected (" + (NetBackendFactory.LastSource ?? "manual") + ").");
            }
            BackendReady?.Invoke(chosen);
        }

        internal static void Tick() => backend?.Tick();

        // 시험용: 지금 백엔드를 닫고 바꾼다(null이면 다음에 쓸 때 다시 고른다)
        internal static void Replace(INetBackend next)
        {
            INetBackend old = backend;
            backend = null;
            old?.Dispose();
            if (next != null) Init(next);
        }

        // 도메인 재로드를 끈 에디터에서도 Play 때마다 새로 고르게 한다
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => Replace(null);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void SelectOnPlay()
        {
            if (backend == null) Init(NetBackendFactory.Create());
            Application.quitting -= OnQuitting; // 도메인 재로드를 끈 에디터에서 두 번 붙지 않게
            Application.quitting += OnQuitting;
        }

        // Request1127 R4: 프로그램 종료(에디터 Play 끝 포함). 게임 개체들이 아직 Net을 쓰므로 닫지 않고 흔적만 정리한다(Steam: 로비 나가기).
        private static void OnQuitting()
        {
            Application.quitting -= OnQuitting;
            if (backend is NetBackendBase b) b.NotifyQuitting();
        }

        // 지금 백엔드를 닫는다(Steam: 로비 나가기 + SteamAPI 종료). 에디터 Play가 완전히 끝난 뒤(NetEditorLifecycle) 부른다 —
        // 그 전에 닫으면 정리 중인 게임 개체가 Net을 다시 불러 새 백엔드가 생긴다.
        public static void Shutdown()
        {
            if (backend == null) return;
            Debug.Log("[Net] Shutting down backend '" + backend.Name + "'.");
            Replace(null);
        }
    }
}
