using TMPro;
using UnityEngine;

// 첫 로비(LobbyScene)의 나무 틀·보라 보석 모양을 다른 화면에도 쓰기 위한 그림·색·글꼴 묶음(Request1127 13부).
// 캡슐화: 모양 값은 여기 한 곳. 편집기 설치 도구(WoodSkinInstaller)와 실행 중 코드(TabStyle·녹음기 버튼)가 같이 읽는다.
// 기본값은 LobbySkinInstaller와 같다(첫 로비와 같은 색·배율).
[CreateAssetMenu(menuName = "TagOfChaos/UI/Wood Skin")]
public class WoodSkinSO : ScriptableObject
{
    public const string ResourcePath = "UI/WoodSkin";

    [Header("Sprites (Assets/08. Resources/LobbyUI)")]
    public Sprite panel;          // Frame_Main
    public Sprite subPanel;       // Frame_List
    public Sprite button;         // Btn_Wood
    public Sprite primaryButton;  // Btn_Primary
    public Sprite field;          // Field
    public Sprite arrowLeft;      // Btn_ArrowL
    public Sprite arrowRight;     // Btn_ArrowR
    public Sprite scrollTrack;    // ScrollTrack
    public Sprite scrollHandle;   // ScrollHandle
    public Sprite row;            // Row_Room
    public Sprite bar;            // Bar

    public TMP_FontAsset font;    // NotoSansKR SDF

    [Header("Colours")]
    public Color cream = new Color(1f, 0.92f, 0.76f, 1f);
    public Color ink = new Color(0.26f, 0.15f, 0.07f, 1f);
    public Color inkFaint = new Color(0.26f, 0.15f, 0.07f, 0.55f);
    public Color purple = new Color(0.72f, 0.32f, 1f, 0.9f);
    public Color backdrop = new Color(0f, 0f, 0f, 0.55f);   // 창 뒤 어둡게(사용자 결정 55%)
    public Color tabNormal = new Color(0.82f, 0.76f, 0.70f, 1f);

    [Header("Pixels per unit (art was cut at 2x)")]
    public float panelPpu = 2f;
    public float smallPanelPpu = 4f;   // 작은 창: 테두리를 얇게
    public float buttonPpu = 2.6f;
    public float smallButtonPpu = 3.6f;
    public float fieldPpu = 3f;

    public bool Complete => panel != null && subPanel != null && button != null && primaryButton != null && field != null
                            && arrowLeft != null && arrowRight != null && scrollTrack != null && scrollHandle != null && row != null && bar != null && font != null;

    private static WoodSkinSO current;
    public static WoodSkinSO Current => current != null ? current : current = Resources.Load<WoodSkinSO>(ResourcePath);
}
