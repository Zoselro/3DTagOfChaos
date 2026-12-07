// §109 KB2 키 설정 탭 분류(사용자: 술래 전용 / 생존자 전용 따로, 같이 쓰는 키는 공통 하나).
// 겹침 경고 규칙은 KeyBindings.GroupOf 그대로 — 탭은 보여 주는 묶음일 뿐이다.
public enum KeyCategory { Common, Survivor, Monster }

public static class KeyLayout
{
    public static readonly KeyAction[] Common =
    {
        KeyAction.MoveForward, KeyAction.MoveBack, KeyAction.MoveLeft, KeyAction.MoveRight, KeyAction.Jump, KeyAction.Interact,
        KeyAction.SpectateNext, KeyAction.Chat, KeyAction.PushToTalk, KeyAction.PlayerList, KeyAction.ShowCursor,
    };

    public static readonly KeyAction[] Survivor =
    {
        KeyAction.Run, KeyAction.Dodge, KeyAction.Grab, KeyAction.Drop, KeyAction.UseTool,
        KeyAction.Slot1, KeyAction.Slot2, KeyAction.Slot3, KeyAction.Slot4, KeyAction.CameraRotate, KeyAction.Dance, KeyAction.EmoteWheel,
    };

    public static readonly KeyAction[] Monster =
    {
        KeyAction.MonsterGrab, KeyAction.MonsterDash, KeyAction.MonsterSkill, KeyAction.MonsterSearch, KeyAction.MonsterWarp, KeyAction.MonsterAim,
    };

    public static KeyAction[] Of(KeyCategory c) => c == KeyCategory.Common ? Common : c == KeyCategory.Survivor ? Survivor : Monster;

    public static KeyCategory CategoryOf(KeyAction a) =>
        System.Array.IndexOf(Common, a) >= 0 ? KeyCategory.Common : System.Array.IndexOf(Monster, a) >= 0 ? KeyCategory.Monster : KeyCategory.Survivor;

    public static string TabName(KeyCategory c) => c == KeyCategory.Common ? "공통" : c == KeyCategory.Survivor ? "생존자" : "술래";

    // 프리팹 이름표(actionLabels)를 덮어쓰는 이름 — 새 조작이거나 뜻이 바뀐 것만.
    public static string LabelOverride(KeyAction a)
    {
        switch (a)
        {
            case KeyAction.CameraRotate: return "도구 조준";
            // case KeyAction.MonsterAim: return "괴물: 바주카 조준";
            // case KeyAction.MonsterWarp: return "괴물: 순간이동 지도";
            case KeyAction.MonsterAim: return "술래: 바주카 조준";   // Request1127 11부: '술래'로 통일
            case KeyAction.MonsterWarp: return "술래: 순간이동 지도";
            default: return null;
        }
    }
}
