using UnityEngine;

public enum ToolKind
{
    // 번호는 ToolSO 에셋에 저장되므로 고정한다. 3(감옥 풍선)은 없앴다(Request1009Plan.md §47 CL4) — 다시 쓰지 않는다.
    RemovedHammer = 0, // Request1202 P2 #22: toy hammer removed — do not reuse this number (saved in ToolSO assets; 0 is also the default)
    StunGun = 1,
    WaterBalloon = 2,
    Skates = 4,      // 인라인스케이트: 잠시 이동속도 +100%(§25.5 I)
    Pumpkin = 5,     // 호박마차: 앞에 소환 → E로 타면 맵 안 무작위 지점으로 이동(§68.7)
    Recorder = 6,    // 접착 목소리 녹음기: 내 AI 하나가 내 목소리를 내며 걷는다
    Dismantle = 7,   // 해체 도구: 가동된 건물에서 재료를 뺀다(누르기, 왼쪽 클릭으로 쓰지 않음)
    HeliHat = 8,     // 헬리콥터 모자: 들고 아이템 사용 키 — 떠올라 맵 밖으로(§25.5 H, §82 H1)
    NoiseBomb = 9,   // 괴물 사이렌 함정(옛 소음폭탄 — §68 GP5에서 기절 대신 빼빼로 철창). 아이템으로 줍지 않는다
    Flashbang = 10,  // 섬광탄(§68 GP2): 던져 터진 둘레 모두(술래 포함) 흰 화면 + 기절
    // BoxingGlove = 11,// 권투 글러브(§68 GP3): 쿠키끼리만, 맞을 때마다 멈칫, 3초 안에 3번이면 쓰러져 기절 — §90 G6에서 폐기(상자에서 빠짐, 번호는 비워 둔다)
    SearchBomb = 12, // 술래 수색 폭탄(§68 GP5): 둘레의 진짜 사람만 기침(AI는 기침하지 않음). 아이템으로 줍지 않는다
    ColaCannon = 13, // 콜라 대포(§68.9): 앞에 설치 → 뒤 계단에서 E로 들어가 보는 방향 멀리 포물선으로 날아감(도망용, 맵 안)
    Bazooka = 14,    // §90 B3 술래 바주카포: 곧게 나는 로켓, 닿으면 폭발(사람·AI 잡힘, 재료 건물 제외 한 방). 아이템으로 줍지 않는다
    GumTrap = 15,    // §90 G6 껌 수류탄: 던져 맞히면 술래 50% 3.5초, 빗나가면 바닥 웅덩이(사람당 4개)
    Paraglider = 16, // §90 P5 패러글라이더: 공중에서 사용 키로 펴고 활공(Heaven Of Bakery 전용, 1회용)
    CloneBomb = 17,  // Request1202 P1 #15 분신술 폭탄: 그 자리에서 쓰면 "펑" + 연기와 함께 내 분신 AI 3마리가 흩어진다(1회용)
}

// 도구 하나의 수치(EscapePlan.md §1.8, D23). 코드를 고치지 않고 에셋 값만 바꿔 밸런스를 테스트한다.
[CreateAssetMenu(menuName = "TagOfChaos/Escape/Tool", fileName = "Tool_")]
public class ToolSO : ScriptableObject
{
    [SerializeField] private ToolKind kind;
    [SerializeField, Min(1)] private int charges = 3;
    [Tooltip("사거리(m). 뿅망치는 근접 거리, 스턴건은 사거리, 물풍선은 던지는 거리.")]
    [SerializeField, Min(0.5f)] private float range = 2f;
    [Tooltip("맞힘 판정 반지름(m). 물풍선은 터지는 범위.")]
    [SerializeField, Min(0.05f)] private float hitRadius = 0.6f;
    [SerializeField, Min(0f)] private float stunSecondsCookie = 1.5f;
    [SerializeField, Min(0f)] private float stunSecondsMonster = 1f;
    [SerializeField, Min(0f)] private float cooldownSeconds = 3f;
    [Tooltip("효과 시간(초): 스케이트 빠르기, 녹음기 AI가 걷는 시간.")]
    [SerializeField, Min(0f)] private float effectSeconds = 5f;
    [Tooltip("스케이트 빠르기 배율(1 = 그대로, 2 = +100%).")]
    [SerializeField, Min(1f)] private float speedMultiplier = 2f;
    [Tooltip("Thrown tools (water balloon, flashbang, search bomb): how the projectile flies (Request1009Plan.md §70.3).")]
    [SerializeField] private ProjectileConfigSO projectile;

    public ToolKind Kind => kind;
    // 종류별 동작(AgentPlan.md 4.2 — Escape/Tools/). 아래 규칙 값은 모두 그 동작에 맡긴다(에셋 값은 그대로).
    public IToolBehavior Behavior => ToolBehaviors.Default.For(kind);
    // 괴물을 맞힐 수 있는 도구는 스턴건(§59 AT1)과 섬광탄(§68 GP2)뿐이다. 뿅망치·물풍선·권투 글러브 등은 괴물을 건너뛴다 — 쓰는 쪽·방장·받는 쪽이 모두 이 규칙을 본다.
    public bool CanHitMonster => Behavior.CanHitMonster;
    // public static bool CanHitMonsterKind(ToolKind k) => k == ToolKind.StunGun || k == ToolKind.Flashbang;
    public static bool CanHitMonsterKind(ToolKind k) => ToolBehaviors.Default.For(k).CanHitMonster;
    // 떨어진 자리 둘레를 맞히는 던지는 도구(물풍선 — 한 명, 섬광탄 — 둘레 모두).
    // public bool IsThrown => kind == ToolKind.WaterBalloon || kind == ToolKind.Flashbang || kind == ToolKind.GumTrap;   // §90 G6 껌 수류탄도 물풍선처럼 던진다
    public bool IsThrown => Behavior.IsThrown;
    // public bool HitsArea => kind == ToolKind.Flashbang || kind == ToolKind.WaterBalloon;   // §104 물풍선도 터진 자리 둘레(HitRadius 5 m) 모두를 가둔다(사용자 요청)
    public bool HitsArea => Behavior.HitsArea;
    public int Charges => charges;
    public float Range => range;
    public float HitRadius => hitRadius;
    public float StunSecondsCookie => stunSecondsCookie;
    public float StunSecondsMonster => stunSecondsMonster;
    public float CooldownSeconds => cooldownSeconds;
    public float EffectSeconds => effectSeconds;
    public float SpeedMultiplier => speedMultiplier;
    public ProjectileConfigSO Projectile => projectile;

    // 왼쪽 클릭으로 쓰는 도구인지(해체 도구는 누르기, 모자는 E, 소음폭탄은 괴물 스킬, §90 바주카포는 술래 기술, 패러글라이더는 아이템 사용 키).
    // public bool UsedByClick => kind != ToolKind.Dismantle && kind != ToolKind.HeliHat && kind != ToolKind.NoiseBomb && kind != ToolKind.SearchBomb
    //                            && kind != ToolKind.Bazooka && kind != ToolKind.Paraglider;
    public bool UsedByClick => Behavior.UsedByClick;

#if UNITY_EDITOR
    public void EditorSetProjectile(ProjectileConfigSO config) => projectile = config;

    public void EditorSetup(ToolKind toolKind, int count, float rangeMeters, float radius, float cookieStun, float monsterStun, float cooldown,
        float effect = 5f, float speed = 2f)
    {
        effectSeconds = effect;
        speedMultiplier = speed;
        kind = toolKind;
        charges = count;
        range = rangeMeters;
        hitRadius = radius;
        stunSecondsCookie = cookieStun;
        stunSecondsMonster = monsterStun;
        cooldownSeconds = cooldown;
    }
#endif
}

