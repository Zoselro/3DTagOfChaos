using UnityEditor;
using UnityEngine;

// Request1127 10부: 역할 카드 그림마다 카드 몸통 사각형(알파 경계)을 재서 RoleCardStyle 에셋에 적는다.
// PNG 파일을 직접 읽으므로 텍스처를 Read/Write로 바꿀 필요가 없다. 그림을 바꾸면 다시 실행한다.
public static class RoleCardArtTool
{
    public const string StylePath = "Assets/Resources/Escape/RoleCardStyle.asset";
    private const byte Opaque = 128;

    [MenuItem("Tools/TagOfChaos/UI/Measure Role Card Art")]
    public static void Measure()
    {
        var style = AssetDatabase.LoadAssetAtPath<RoleCardStyleSO>(StylePath);
        if (style == null)
        {
            style = ScriptableObject.CreateInstance<RoleCardStyleSO>();
            AssetDatabase.CreateAsset(style, StylePath);
        }
        style.backBody = MeasureBody(style.back);
        style.spyBody = MeasureBody(style.spy);
        style.runnerBody = MeasureBody(style.runner);
        EditorUtility.SetDirty(style);
        AssetDatabase.SaveAssets();
        Debug.Log($"[RoleCard] Bodies — back {style.backBody}, spy {style.spyBody}, runner {style.runnerBody}");
    }

    public static RectInt MeasureBody(Sprite sprite)
    {
        if (sprite == null) return default;
        string path = AssetDatabase.GetAssetPath(sprite.texture);
        return string.IsNullOrEmpty(path) ? default : MeasureBody(path);
    }

    // 알파가 절반 넘는 픽셀의 경계(텍스처 왼쪽 아래 기준, Sprite rect와 같은 좌표).
    public static RectInt MeasureBody(string assetPath)
    {
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        try
        {
            if (!tex.LoadImage(System.IO.File.ReadAllBytes(assetPath))) return default;
            Color32[] px = tex.GetPixels32();
            int w = tex.width, h = tex.height;
            int minX = w, maxX = -1, minY = h, maxY = -1;
            for (int y = 0; y < h; y++)
            {
                int row = y * w;
                for (int x = 0; x < w; x++)
                {
                    if (px[row + x].a < Opaque) continue;
                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }
            }
            return maxX < 0 ? default : new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1);
        }
        finally
        {
            Object.DestroyImmediate(tex);
        }
    }
}
