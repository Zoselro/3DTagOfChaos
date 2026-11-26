using UnityEngine;

namespace TagOfChaos.Networking
{
    // 매 프레임 백엔드를 한 번 돌린다(받은 메시지 꺼내기). 씬이 바뀌어도 남는다.
    [DefaultExecutionOrder(-10000)]
    [AddComponentMenu("")]
    public sealed class NetRunner : MonoBehaviour
    {
        private static NetRunner instance;

        internal static void Ensure()
        {
            if (instance != null) return;
            var go = new GameObject("[Net]");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<NetRunner>();
        }

        private void Update() => Net.Tick();

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }
    }
}
