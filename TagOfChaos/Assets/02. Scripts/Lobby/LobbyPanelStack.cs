using System;
using UnityEngine;

// 로비 칸을 위에서부터 "켜진 줄만" 차례로 쌓는다(Request1127 6부 G2). 닉네임·스파이 칸을 없앤 자리와, 방식마다 숨는 줄(Steam은
// 지역 줄)의 빈자리가 저절로 메워지고, 남은 높이는 방 목록에 준다. 안쪽 묶음(RoomSettings)도 같은 부품으로 쌓고 높이를 맞춘다.
// LobbyController.Start가 지역 줄을 숨긴 뒤에 돌도록 실행 순서를 늦춘다.
[DefaultExecutionOrder(100)]
public sealed class LobbyPanelStack : MonoBehaviour
{
    [Serializable]
    public struct StackRow
    {
        public RectTransform Row;
        public float GapBefore; // 바로 위 줄과의 간격(첫 줄은 무시)
    }

    [SerializeField] private StackRow[] rows = new StackRow[0];
    [SerializeField] private float top;                 // 첫 줄 윗변(부모 위 끝 기준, 아래로 음수)
    [SerializeField] private bool fitHeight;            // 쌓은 높이로 내 높이를 맞춘다(안쪽 묶음)
    [SerializeField] private RectTransform fillBelow;   // 남은 아래 공간을 채울 칸(방 목록 — 위·아래로 늘어나는 칸)
    [SerializeField] private float fillGap = 10f;

    private void Start() => Apply();

    // 쌓은 뒤 마지막 줄 아랫변을 돌려준다
    public float Apply()
    {
        float y = top;
        bool first = true;
        foreach (StackRow entry in rows)
        {
            RectTransform row = entry.Row;
            if (row == null || !row.gameObject.activeSelf) continue;
            if (row.TryGetComponent(out LobbyPanelStack inner) && inner != this) inner.Apply();
            if (!first) y -= entry.GapBefore;
            first = false;
            float h = row.rect.height;
            row.anchoredPosition = new Vector2(row.anchoredPosition.x, y - (1f - row.pivot.y) * h);
            y -= h;
        }
        if (fitHeight && transform is RectTransform self) self.sizeDelta = new Vector2(self.sizeDelta.x, top - y);
        if (fillBelow != null) fillBelow.offsetMax = new Vector2(fillBelow.offsetMax.x, y - fillGap);
        return y;
    }

#if UNITY_EDITOR
    public void EditorSetup(StackRow[] value, float firstTop, bool fit, RectTransform fill, float gap)
    {
        rows = value;
        top = firstTop;
        fitHeight = fit;
        fillBelow = fill;
        fillGap = gap;
    }
#endif
}
