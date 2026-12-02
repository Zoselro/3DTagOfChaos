// 탈출 모드 요청 종류(EscapePlan.md §5.2). 누른 클라이언트가 방장에게 보내고, 방장(EscapeAuthority)만 상태를 바꾼다.
// 5·6·11(예전 장치 설치·훔치기)은 Request1009Plan.md §25에서 없앴다 — 옛 빌드와 섞이지 않게 번호를 다시 쓰지 않는다.
public enum EscapeOp : byte
{
    OpenChest = 1,      // A = 상자 번호
    PickUp = 2,         // A = 아이템 번호(바닥)
    Drop = 3,           // A = 인벤토리 칸, Pos = 떨어뜨릴 위치
    DropAll = 4,        // Pos = 떨어뜨릴 위치(잡힘·탈출)
    RocketInsert = 7,   // A = 인벤토리 칸 → 스파이 로켓
    RocketBoard = 8,
    Exit = 9,           // A = 탈출구 번호(0~3) — 쿠키가 열린 탈출구로 걸어 나감
    ToolUse = 10,       // A = 인벤토리 칸, B = 물풍선 색, Pos = 맞힌 지점·이동할 곳, Targets = 맞은 캐릭터 ViewID
    RepairBegin = 12,   // A = 건물 번호, B = 인벤토리 칸 — 재료를 들고 E를 누르기 시작(§25.5 E)
    RepairStop = 13,    // A = 건물 번호 — E를 뗐다(게이지는 방장이 들고 있다)
    RepairFinish = 14,  // A = 건물 번호 — 누르는 사람 화면에서 게이지가 다 찼다(방장이 자기 계산으로 확인)
    DismantleBegin = 15,// A = 건물 번호 — 스파이가 해체 도구로 누르기 시작(§25.5 J)
    Dismantle = 16,     // A = 건물 번호 — 20초를 다 눌렀다
    RainbowOpen = 17,   // 무지개 상자 열기(쿠키·스파이)
    RainbowBreak = 18,  // 무지개 상자 부수기(괴물)
    HatFly = 19,        // A = 인벤토리 칸 — 헬리콥터 모자를 쓰고 떠오르기 시작
    HatEscape = 20,     // 모자 비행으로 맵 밖에 나갔다
    PlaceBomb = 21,     // Pos = 놓을 자리(괴물)
    RemoveBomb = 22,    // A = 폭탄 번호(괴물이 자기 폭탄을 치움)
    DecoyCatch = 23,    // A = AI 번호(괴물이 AI를 잡음)
    SearchBomb = 24,    // Pos = 던진 자리(괴물 수색 폭탄, §68 GP5)
    CageMash = 25,      // A = 함정 번호(사이렌 철창 안에서 점프 키 연타, §68 GP5)
    CarriageBoard = 26, // A = 마차 번호(주인이 문 앞에서 E — 문 열림·탑승·순간이동, §68.7)
    CannonBoard = 27,   // A = 대포 번호, B = 보는 방향(도) — 주인이 뒤 계단에서 E(해치·탑승·겨눔·발사, §68.9)
    Throw = 28,         // A = 인벤토리 칸(-1 = 술래 수색 폭탄), B = 물풍선 색, Pos = 손(시작점), Dir = 처음 속도, Stamp = 손을 떠난 시각, Targets[0] = 던진 사람 번호(§70.3)
    SkyCannonBoard = 29, // A = 하늘 대포 번호(씬의 SkyCannonView.Index) — 쿠키가 대포 뒤 계단에서 E(쿠키·AI만, 한 대 한 명, §89.24·§89.25)
    MonsterWarp = 30,    // §90 T2 A = 재료 건물 번호(0~3) — 술래가 그 건물 벽장으로 순간이동
    GlideOpen = 31,      // §90 P5 A = 인벤토리 칸 — 패러글라이더를 편다(공중에서)
    GlideClose = 32,     // §90 P5 땅에 닿았거나 Space로 접었다(1회용 — 아이템이 없어진다)
    RainbowHit = 34,     // §110 W 술래 내려찍기가 무지개 상자에 닿았다(3번이면 부서짐)
    FellFromSky = 33,    // §90 P5 본인 화면이 "떨어져 부서짐"을 알림 — 방장이 위치 기록으로 확인한다
    CageBreak = 35,      // Request1202 P1 #10 A = 함정 번호, Pos = 내려찍은 자리 — 술래 내려찍기가 사이렌 철창에 닿았다(1번이면 부서짐)
}

public enum EscapeNoticeKind : byte
{
    SpyCaught = 1,
    // 2(StolenToRocket)는 2026-10-03에 StolenFromDevice로 바뀌어 지웠다 — 번호를 비워 둔다.
    DeviceComplete = 3,
    StolenFromDevice = 4, // 내용: 아이템 ID, 아이템 번호, 보여 줄 시각(PhotonNetwork.Time) — 괴물 제외 대상에게만
    Respawned = 5,        // 로켓에 넣은 재료가 다른 상자(또는 장치 옆 바닥)에 다시 생김. 내용: 위 셋 + 바닥이면 true(Request1009Plan.md §22.6 M4)
    BuildingRepaired = 6, // 건물 하나가 가동됐다(§25.5 E). 내용: 재료 ID
    ExitsOpened = 7,      // 모든 건물이 가동돼 탈출구 2개가 열렸다
    RainbowAppeared = 8,  // 마녀 시간에 무지개 상자가 나타났다(§25.5 H)
    RainbowBroken = 9,    // 괴물이 무지개 상자를 부쉈다
    NoiseBomb = 10,       // 사이렌 함정에 걸렸다(옛 소음폭탄 — 비상벨, 건물이 철창에 갇힘). 내용: 건물 번호(문자열)
    MaterialRestored = 11, // 닿는 곳에 하나도 없던 재료를 방장이 다시 만들었다(§26 D). 내용: 아이템 ID, 아이템 번호, 보여 줄 시각 — 괴물 제외
    AllDecoysGone = 12,    // 마녀 시간이 시작돼 AI가 모두 사라졌다(§26 Q16)
    CookieCaught = 13,     // 괴물이 진짜 쿠키(스파이 포함)를 잡았다. 내용: 잡힌 사람 액터 번호(문자열)
    DecoyCatchRejected = 14, // 방장이 AI 잡기를 거절했다(요청한 술래에게만, §70.2.5 D5). 내용: AI 번호(문자열)
    ThrowRejected = 15,      // 방장이 던지기를 받지 않았다(던진 사람에게만, §71 T1). 내용: "던진 사람 번호|이유(ThrowReject)"
    RequestAck = 16,         // 방장이 요청을 받았다(보낸 사람에게만, §72 E3). 내용: 요청 번호(문자열)
    BombRejected = 17,       // 사이렌 함정을 놓지 못했다(놓은 괴물에게만, §74 P12). 내용: 이유(EscapeRules.BombPlace, 문자열)
    ChestsRefilled = 18,
    MonsterRage = 19,        // §99.5 마지막 재료 하나 남음 — 술래가 빨라지고 쿨타임이 줄었다(모두에게)     // §90 C8 상자가 모두 되돌려졌다(쿠키·스파이 화면만 "상자가 다시 채워졌습니다")
}

// 던지기를 받지 않은 이유(§71 T1). 번호는 알림에 실려 가므로 고정한다.
public enum ThrowReject : byte
{
    Unknown = 0,
    Cooldown = 1,
    NotHolding = 2,
    FarFromHand = 3,
    NoCharges = 4,
    NotAllowed = 5,
    BadVelocity = 6,
}

// 게임이 끝난 이유(NetKeys.EscapeEndReason).
public enum EscapeEndReason
{
    AllResolved = 1, // 모두 탈출했거나 잡혔다
    TimeUp = 2,      // 제한시간이 끝났다(D8)
    WitchStrike = 3, // 마녀가 내리쳤다
}

// 죽은 이유(NetKeys.DeathCause, 결과 화면).
public enum DeathCause
{
    None = 0,
    Monster = 1,
    Witch = 2,
    Giant = 3, // 거대 괴물에게 밟힘(Request1009Plan.md §64) — 쿠키·스파이·술래
    Bazooka = 4, // §90 B3 술래 바주카포 폭발 3.5 m 안
    Fall = 5,    // §90 P5 Heaven Of Bakery 하늘 섬·경사로에서 12 m 넘게 떨어짐
}

// 보낸 사람별로 최근 받은 요청 번호(방장, §72 E3). 같은 번호가 다시 오면(재전송) 처리하지 않는다. 오래된 번호는 Capacity개를 넘으면 버린다.
public sealed class RequestSeqWindow
{
    public const int Capacity = 128;
    private readonly System.Collections.Generic.HashSet<int> seen = new System.Collections.Generic.HashSet<int>();
    private readonly System.Collections.Generic.Queue<int> order = new System.Collections.Generic.Queue<int>();

    // 처음 받은 번호면 true.
    public bool Add(int seq)
    {
        if (!seen.Add(seq)) return false;
        order.Enqueue(seq);
        if (order.Count > Capacity) seen.Remove(order.Dequeue());
        return true;
    }
}

public struct EscapeRequest
{
    public EscapeOp Op;
    public int Sender;
    public int A;
    public int B;
    public UnityEngine.Vector3 Pos;
    public int[] Targets;
    public UnityEngine.Vector3 Dir; // 던지기: 처음 속도(§70.3)
    public int Stamp;               // 던지기: 손을 떠난 시각(PhotonNetwork.ServerTimestamp)
    public int Seq;                 // 요청 번호(§72 E3) — 방장이 받았다고 알리고(RequestAck), 다시 온 같은 번호는 처리하지 않는다. 0 = 번호 없음

    // 옛 요청(길이 5)과 같은 앞부분 뒤에 Dir·Stamp·Seq를 덧붙인다.
    public object[] ToPayload() => new object[] { (byte)Op, A, B, Pos, Targets ?? new int[0], Dir, Stamp, Seq };

    // 방장이 바뀐 뒤 새 방장에게 다시 보내도 되는 요청인지(§72 E3). 이전 방장이 이미 처리했을 수 있으므로, 두 번 처리되면
    // 결과가 달라지는 요청(던지기·도구·떨어뜨리기·연타)은 다시 보내지 않는다. 같은 방장에게는 번호로 중복을 거르므로 모두 다시 보낸다.
    public static bool IsResendSafe(EscapeOp op) =>
        op != EscapeOp.Throw && op != EscapeOp.ToolUse && op != EscapeOp.Drop && op != EscapeOp.DropAll && op != EscapeOp.CageMash;

    // 끝내 답이 없을 때 알릴 요청인지(자주 보내는 보조 요청은 조용히 버린다).
    public static bool NotifyOnFailure(EscapeOp op) => op != EscapeOp.RepairStop && op != EscapeOp.CageMash && op != EscapeOp.DismantleBegin;

    public static bool TryParse(object data, int sender, out EscapeRequest request)
    {
        request = default;
        if (!(data is object[] d) || d.Length < 5) return false;
        if (!(d[0] is byte op) || !(d[1] is int a) || !(d[2] is int b) || !(d[3] is UnityEngine.Vector3 pos)) return false;
        request = new EscapeRequest { Op = (EscapeOp)op, Sender = sender, A = a, B = b, Pos = pos, Targets = d[4] as int[] ?? new int[0] };
        if (d.Length > 6 && d[5] is UnityEngine.Vector3 dir && d[6] is int stamp) { request.Dir = dir; request.Stamp = stamp; }
        if (d.Length > 7 && d[7] is int seq) request.Seq = seq;
        return true;
    }
}
