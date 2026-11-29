using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Request1127 14부 D2: 게임 안 HUD(아이템 칸·재료 목록·스킬 칸)를 첫 로비와 같은 나무 틀 + 크림 글자로.
// HUD는 실행 중 코드(EscapeHud·SkillHud)가 만들므로 에디터 설치 도구 대신 이 도우미가 WoodSkinSO에서 그림·글꼴을 읽는다.
// 게임 화면을 가리지 않도록 바탕은 반투명(사용자 결정 Q11). 스킨이 없으면 아무것도 바꾸지 않는다(예전 단색 그대로).
public static class HudWood
{
    public const float FramePpu = 8f;      // 작은 칸(86~104px)에 맞는 얇은 테두리
    public const float FrameAlpha = 0.82f; // 반투명
    public static readonly Color Selected = new Color(0.86f, 0.62f, 1f, 1f); // 고른 칸: 보라 빛

    public static bool Available => WoodSkinSO.Current != null && WoodSkinSO.Current.subPanel != null;

    // 나무 칸 바탕(안쪽 칸 그림). 스킨이 없으면 false(부르는 쪽이 예전 색을 쓴다).
    public static bool Frame(Image image, float alpha = FrameAlpha)
    {
        WoodSkinSO skin = WoodSkinSO.Current;
        if (image == null || skin == null || skin.subPanel == null) return false;
        image.sprite = skin.subPanel;
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = FramePpu;
        image.fillCenter = true;
        image.color = new Color(1f, 1f, 1f, alpha);
        return true;
    }

    public static Color SlotColor(bool selected) => selected ? Selected : new Color(1f, 1f, 1f, FrameAlpha);

    // 크림 글자 + 게임 한글 글꼴
    public static void Text(TMP_Text text)
    {
        WoodSkinSO skin = WoodSkinSO.Current;
        if (text == null || skin == null) return;
        if (skin.font != null) text.font = skin.font;
        text.color = skin.cream;
    }

    public static Color TextColor => WoodSkinSO.Current != null ? WoodSkinSO.Current.cream : Color.white;
}
