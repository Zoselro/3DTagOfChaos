using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 채팅 칸(PanelLogMsg)의 회색 바탕과 스크롤 막대를 쉬는 동안 숨긴다(Request1127 12부 O3). 글자는 건드리지 않는다.
// 바탕 그림만 직접 흐리게 한다 — 그룹(CanvasGroup)으로 흐리게 하면 안쪽 가림(Mask)까지 같이 사라질 수 있다.
// 최적화: 값이 바뀔 때만 색을 쓴다. 내 화면 표시만 바꾼다(네트워크 무관).
public sealed class ChatIdleFade : MonoBehaviour
{
    private readonly ChatActivity activity = new ChatActivity();
    private readonly List<Graphic> backs = new List<Graphic>();
    private readonly List<float> baseAlpha = new List<float>();
    private TMP_InputField input;
    private float shown = -1f;

    public static ChatIdleFade Current { get; private set; }
    public float Alpha => shown;

    // panel = 채팅 칸 뿌리, text = 채팅 글자(제외), input = 채팅 입력 칸(켜져 있으면 입력 중)
    public static ChatIdleFade Attach(RectTransform panel, Graphic text, TMP_InputField input)
    {
        if (panel == null) return null;
        if (!panel.TryGetComponent(out ChatIdleFade f)) f = panel.gameObject.AddComponent<ChatIdleFade>();
        f.input = input;
        f.backs.Clear();
        f.baseAlpha.Clear();
        foreach (Image img in panel.GetComponentsInChildren<Image>(true))
        {
            if (input != null && img.transform.IsChildOf(input.transform)) continue; // 입력 칸은 제외
            if (text != null && img.transform.IsChildOf(text.transform)) continue;
            Mask mask = img.GetComponent<Mask>();
            if (mask != null && !mask.showMaskGraphic) continue; // 가림용 그림은 건드리지 않는다
            f.backs.Add(img);
            f.baseAlpha.Add(img.color.a);
        }
        f.Touch();
        Current = f;
        return f;
    }

    public void Touch() => activity.Touch(Time.unscaledTime);

    private void OnDestroy()
    {
        if (Current == this) Current = null;
    }

    private void Update()
    {
        bool typing = input != null && input.gameObject.activeInHierarchy;
        float a = activity.AlphaAt(Time.unscaledTime, typing);
        if (Mathf.Approximately(a, shown)) return;
        shown = a;
        for (int i = 0; i < backs.Count; i++)
        {
            if (backs[i] == null) continue;
            Color c = backs[i].color;
            c.a = baseAlpha[i] * a;
            backs[i].color = c;
        }
    }
}
