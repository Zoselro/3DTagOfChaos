using UnityEngine;
using UnityEngine.UI;

// 탭처럼 "고름 / 안 고름"이 있는 버튼의 모양(그림 + 색, Request1127 13부). 설정 창 탭·키 설정 탭·대기실 캐릭터 버튼이 같이 쓴다.
// 캡슐화: 바깥은 Apply(대상, 고름)만 부른다. 그림이 없으면 색만 바꾼다(예전 모양과 같음).
public readonly struct TabStyle
{
    public readonly Sprite SelectedSprite, NormalSprite;
    public readonly Color SelectedColor, NormalColor;

    public TabStyle(Sprite selectedSprite, Sprite normalSprite, Color selectedColor, Color normalColor)
    {
        SelectedSprite = selectedSprite;
        NormalSprite = normalSprite;
        SelectedColor = selectedColor;
        NormalColor = normalColor;
    }

    public void Apply(Graphic target, bool selected)
    {
        if (target == null) return;
        if (target is Image img)
        {
            Sprite s = selected ? SelectedSprite : NormalSprite;
            if (s != null && img.sprite != s) img.sprite = s;
        }
        Color c = selected ? SelectedColor : NormalColor;
        if (target.color != c) target.color = c;
    }

    // 나무 스킨: 고름 = 보라 버튼, 안 고름 = 나무 버튼(조금 어둡게). 스킨이 없으면 fallback(예전 색).
    public static TabStyle For(WoodSkinSO skin, Color fallbackSelected, Color fallbackNormal) =>
        skin != null && skin.primaryButton != null && skin.button != null
            ? new TabStyle(skin.primaryButton, skin.button, Color.white, skin.tabNormal)
            : new TabStyle(null, null, fallbackSelected, fallbackNormal);
}
