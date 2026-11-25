using System.Collections.Generic;
using UnityEngine;

// §109 G1 지붕 표시 아이콘 뒤판 색: 아이콘이 어두우면(기어 아이콘 평균 밝기 0.23) 검정 뒤판에 묻혀 안 보였다 — 밝은 뒤판으로.
public interface IIconBackdropPolicy
{
    Color BackColor(Sprite icon);
}

public sealed class ContrastBackdropPolicy : IIconBackdropPolicy
{
    public const float DarkIcon = 0.45f;
    public static readonly Color DarkBack = new Color(0f, 0f, 0f, 0.55f);
    public static readonly Color LightBack = new Color(1f, 1f, 1f, 0.85f);

    public Color BackColor(Sprite icon) => IconLuminanceCache.Get(icon) < DarkIcon ? LightBack : DarkBack;
}

// 아이콘(스프라이트)마다 불투명 부분 평균 밝기를 한 번만 잰다. 텍스처를 읽을 수 없으면 작은 RenderTexture로 복사해 읽는다.
public static class IconLuminanceCache
{
    private const int Sample = 32;
    private static readonly Dictionary<Sprite, float> cache = new Dictionary<Sprite, float>();

    public static float Get(Sprite sprite)
    {
        if (sprite == null || sprite.texture == null) return 1f;
        if (cache.TryGetValue(sprite, out float v)) return v;
        v = Measure(sprite);
        cache[sprite] = v;
        return v;
    }

    // 불투명(알파 0.5 이상) 화소의 평균 밝기(순수 계산 — 시험용).
    public static float AverageLuminance(Color[] px)
    {
        double sum = 0; int n = 0;
        foreach (Color c in px)
        {
            if (c.a < 0.5f) continue;
            sum += 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
            n++;
        }
        return n == 0 ? 1f : (float)(sum / n);
    }

    private static float Measure(Sprite sprite)
    {
        Texture2D src = sprite.texture;
        Rect r = sprite.textureRect;
        RenderTexture rt = RenderTexture.GetTemporary(Sample, Sample, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        RenderTexture prev = RenderTexture.active;
        try
        {
            var scale = new Vector2(r.width / src.width, r.height / src.height);
            var offset = new Vector2(r.x / src.width, r.y / src.height);
            Graphics.Blit(src, rt, scale, offset);
            RenderTexture.active = rt;
            var tex = new Texture2D(Sample, Sample, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, Sample, Sample), 0, 0);
            tex.Apply();
            float v = AverageLuminance(tex.GetPixels());
            if (Application.isPlaying) Object.Destroy(tex); else Object.DestroyImmediate(tex);
            return v;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"[RoofMarker] Icon brightness of '{sprite.name}' unknown: {e.Message}");
            return 1f;
        }
        finally
        {
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
        }
    }
}
