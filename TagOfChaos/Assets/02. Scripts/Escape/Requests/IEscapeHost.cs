using System.Collections.Generic;
using UnityEngine;

// 처리기가 빌려 쓰는 방장 기능(AgentPlan.md 4.1). EscapeAuthority의 비공개 도우미 가운데 처리기에 필요한 것만 연다.
// 3a단계(AgentPlan.md 4.3): 읽기는 View(IEscapeStateView), 쓰기는 Writer(EscapeStateWriter)로 한다(3c에서 State 창구를 없앴다).
// 1b 준비(AgentPlan.md 10.2 ①): 1b·1c 처리기가 EscapeAuthority를 고치지 않고 옮겨 갈 수 있게, 여러 요청·방장 틱·개발 도구가 함께 쓰는
// 공용 기록(이륙 자리·이동 검사 제외·도구 쿨타임·AI 갇힘·추락 판정)과 도우미를 연다. 모두 기존 비공개 멤버에 그대로 넘긴다(동작 변화 없음).
// 한 처리기만 쓰는 사람별 표(연타 간격·순간이동·수색 폭탄·바주카 쿨타임)는 여기 두지 않는다 — 1c에서 그 처리기 안으로 옮긴다.
public interface IEscapeHost
{
    IEscapeStateView View { get; }            // 읽기(같은 상태 객체, 판이 없으면 null)
    EscapeStateWriter Writer { get; }         // 쓰기 — 처리기 밖(화면 코드)으로 내보내지 않는다(판이 없으면 null)
    EscapeCatalogSO Catalog { get; }
    EscapeRecipeSO Recipe { get; }          // 이 맵의 레시피(없을 수 있다 — 시험·개발 방)
    IEscapeWorld World { get; }             // 씬 정보(EscapeManager가 구현)
    double Now { get; }                     // 공용 시계(실행 중 Net.Clock.Time — 시험은 EscapeAuthority.UseClock으로 고정)

    bool IsActiveEscaper(int actor);                        // 괴물이 아니고, 탈출·탑승하지 않았고, 잡히지 않은 참가자
    bool IsNear(int actor, Vector3 target, float reach);    // 방장이 받은 마지막 위치 기준 거리 검사
    bool TryLastPosition(int actor, out Vector3 at);        // 방장이 받은 마지막 위치
    int HeldTool(int actor, ToolKind kind);                 // 들고 있는 그 종류 도구의 아이템 번호(없으면 -1)
    void UseUpTool(int item);
    void Give(int actor, int item, Vector3 fallbackGround); // 받을 수 없으면 그 자리 바닥에
    NetPlayer FindPlayer(int actor);                        // 방 안의 그 사람(방 밖이면 null)
    int NextRandom();                                       // 방장 난수(System.Random.Next) — 부르는 순서가 결과를 정한다

    // 알림
    void NoticeTo(int actor, EscapeNoticeKind kind, string text);   // 한 사람에게만(EscapeAuthority.NoticeTo)

    // 떨어뜨리기(§101.1 ItemDropper) — 자리는 DropSites.Requested·Fixed·Takeoff
    IItemDropper Dropper { get; }

    // 모자 이륙 자리(§26 A): 탈출·잡힘 때 들고 있던 것을 둘 자리. 잡힘·나감 때 방장이 지운다(ClearPersonal).
    void RememberTakeoff(int actor, Vector3 at);
    bool TryTakeoff(int actor, out Vector3 at);
    void ForgetTakeoff(int actor);

    // 이동 검사 제외(탈것 순간이동·비행 — 방장 TrackPositions와 던지기 시작점 검사가 함께 본다). 시각은 Time.realtimeSinceStartup.
    void ExemptMoveUntil(int actor, float realtimeUntil);
    bool IsMoveExempt(int actor);

    // 도구 쿨타임(인벤토리 도구 — 클릭 도구와 던지는 도구가 함께 쓰고, 개발 도구·승인 기록(NoteApprovedUse)도 쓴다).
    bool ToolCoolingDown(int actor);                                // 클릭 도구(ToolUse): 방장 Time.time 기준, 여유 없음
    bool ToolThrowTooSoon(in EscapeRequest request, float cooldown); // 던지는 도구(Throw): 던진 사람 화면 시각 간격, 기록이 없으면 Time.time(여유 CooldownSlack)
    void RecordToolThrow(in EscapeRequest request);                 // 던진 사람 화면 시각을 적는다(Stamp가 0이면 적지 않음)
    void StartToolCooldown(int actor, float seconds);               // 지금(Time.time)부터 seconds 뒤까지

    // AI(§76 A3·A8): 맞은 AI 처리(물풍선이면 갇힘 기록)와 갇힘 조회
    void ApplyDecoyHits(int sender, ToolSO tool, int[] targets);
    bool TryDecoyJailedUntil(int decoyId, out double until);       // 갇힘이 풀리는 시각(Net.Clock.Time)

    // 술래 효과(Request1202 P1 #9·#18, MonsterEffectRules): 같은 술래·같은 종류는 새로 덮어쓴다. 시각은 Net.Clock.Time.
    void AddMonsterEffect(int monster, MonsterEffectKind kind, double now);

    // 사이렌 철창 부수기(Request1202 P1 #10, EscapeOp.CageBreak): 술래·봉인 아님·철창이 서 있음·거리를 확인하고 Spent로 끝낸다. 받았으면 true.
    bool TryBreakCage(int monster, int bombId, Vector3 pos);

    // 상자 위 쌓임(§110 R) — EscapeAuthority의 공개 메서드(IChestRoom.ChestUnder와 같은 것)
    int ChestUnder(Vector3 pos);
    List<int> ItemsOnChest(int chest);
    void LayoutChest(int chest, int bottomItem = -1);

    // 판 흐름
    void StartWitchTimerIfOthersLeft(Vector3 point);   // 아직 뛰는 사람이 있으면 마녀 타이머(첫 탈출)
    float BombCooldownNow { get; }                     // 사이렌 함정 쿨타임(§99.5 강화 반영)

    // 하늘 섬 추락(§90 P5·§91): 방장 틱(JudgeSkyFall)과 FellFromSky·GlideClose가 함께 쓴다.
    bool MapHasSkyFall { get; }
    bool IsFallJudged(int actor);
    void MarkFallJudged(int actor);
    void ResetFallSample(int actor, float y);          // 내려선 높이부터 다시 잰다(groundY·fallSampleY)

    // 하늘 대포 탑승(§89.24) — 쿠키(SkyCannonBoard)와 방장 AI(DecoySkyCannonBoard)가 함께 쓴다. owner: 사람 번호 또는 −AI 번호.
    bool TryBoardSky(SkyCannonView gun, int owner, out float flight);

    // 분신술 폭탄(Request1202 P1 #15): 쓴 사람 자리에 분신 AI 3마리(Decoy.Clone). 받았으면 true — 도구 동작(TryUse)이 부른다.
    bool SpawnClones(int owner, Vector3 at);

    // 콜라 대포 자동 조준(Request1202 P1 #16): 소환할 기록에 가장 먼 착지 방향(Yaw·AimYaw·Dest)을 채워 돌려준다(없으면 그대로).
    EscapeState.Cannon AimCannon(EscapeState.Cannon c);
    // 탑승 요청의 방향: 미리 정한 대포면 그 방향, 아니면 요청 방향(CannonBoardHandler).
    int CannonBoardYaw(int cannonId, int requestedYaw);
}

// 처리기가 보는 씬 정보. 맵 씬의 EscapeManager가 구현한다(모두 EscapeManager의 공개 메서드 그대로).
public interface IEscapeWorld
{
    Transform BuildingTransform(int b);
    Vector3 ChestPosition(int anchor);
    Vector3 SafeGroundPoint(Vector3 requested, int roll);
    Vector3 FallbackDropPoint(int roll);
    Vector3 SnapToGround(Vector3 pos);
    int MaterialBuildingAt(Vector3 pos, float radius);
    bool IsOutsideMap(Vector3 p, float margin);
    bool IsValidTeleport(Vector3 p);
    bool IsLowerLevel(Vector3 p);
    bool IsWalkableFromSpawn(Vector3 feet);
    bool TryRandomPointOnLevel(System.Random random, Vector3 near, out Vector3 point);
    bool TryRandomPointAnyFloor(System.Random random, out Vector3 point);
    bool TryCeilingAbove(Vector3 pos, float maxUp, out float ceiling);
    bool TryGroundBelow(Vector3 from, float maxDown, out Vector3 ground);
    DecoyRouteBook Routes { get; }          // AI 경로(모든 화면이 같은 경로로 그린다)
}
