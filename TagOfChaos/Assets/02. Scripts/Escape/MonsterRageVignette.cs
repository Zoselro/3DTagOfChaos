using UnityEngine;
using UnityEngine.UI;

// 마지막 재료 강화(Request1009Plan.md §99.5·§99.18): 술래 본인 화면 가장자리가 붉게 숨 쉬듯 깜빡인다 — 강화가 켜진 동안 계속(그 판 끝까지).
// EscapeManager.Start가 붙인다. 판단은 방장 상태(RageSince)만 본다.
public class MonsterRageVignette : MonoBehaviour
{
    private const float AlphaLow = 0.15f, AlphaHigh = 0.38f, PulseSpeed = 2.2f;
    private static readonly Color Red = new Color(0.85f, 0.05f, 0.03f, 1f);

    private EscapeManager manager;
    private RawImage image;
    private Texture2D texture;

    public bool Showing => image != null && image.enabled;

    public void Init(EscapeManager owner) => manager = owner;

    private void Update()
    {
        bool show = manager != null && RoomState.IsLocalMonster() && BuildingRules.RageActive(manager.State);
        if (show && image == null) Build();
        if (image == null) return;
        if (image.enabled != show) image.enabled = show;
        if (!show) return;
        float k = 0.5f + 0.5f * Mathf.Sin(Time.time * PulseSpeed * Mathf.PI);
        image.color = new Color(1f, 1f, 1f, Mathf.Lerp(AlphaLow, AlphaHigh, k));
    }

    private void Build()
    {
        var go = new GameObject("MonsterRageVignette");
        go.transform.SetParent(transform, false);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30;   // HUD 아래·화면 위
        image = new GameObject("Edge").AddComponent<RawImage>();
        image.transform.SetParent(go.transform, false);
        image.raycastTarget = false;
        var rt = image.rectTransform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        texture = MakeEdgeTexture(128);
        image.texture = texture;
    }

    // 가운데는 투명, 가장자리로 갈수록 붉은(모서리 더 진하게).
    private static Texture2D MakeEdgeTexture(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2f - 1f, v = (y + 0.5f) / size * 2f - 1f;
                float edge = Mathf.Max(Mathf.Abs(u), Mathf.Abs(v));                 // 화면 가장자리 띠(바깥 14%)
                float corner = Mathf.Clamp01((Mathf.Abs(u) + Mathf.Abs(v) - 1.5f) * 2f); // 모서리는 조금 더 진하게
                float a = Mathf.Max(Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.86f, 1f, edge)), corner);
                px[y * size + x] = new Color(Red.r, Red.g, Red.b, a);
            }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    private void OnDestroy()
    {
        if (texture != null) Destroy(texture);
    }
}
