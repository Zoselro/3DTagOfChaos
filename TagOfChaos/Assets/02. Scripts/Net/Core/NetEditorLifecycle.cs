#if UNITY_EDITOR
using UnityEditor;

namespace TagOfChaos.Networking
{
    // 에디터 Play가 끝나면 백엔드를 닫는다(Request1127 R4). 에디터 프로세스는 계속 살아 있어서, 닫지 않으면 Steam이 그 계정을
    // 로비 멤버로 계속 둔다(방 목록의 '아무도 없는 1/4'). 장면 개체가 모두 정리된 뒤(EnteredEditMode)에 닫는다 —
    // 로비는 그보다 앞서 Application.quitting에서 이미 나간다(Net.OnQuitting).
    [InitializeOnLoad]
    internal static class NetEditorLifecycle
    {
        static NetEditorLifecycle()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredEditMode) Net.Shutdown();
        }
    }
}
#endif
