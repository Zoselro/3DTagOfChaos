using UnityEngine;

// 처리기가 빌려 쓰는 방장 기능(AgentPlan.md 4.1). EscapeAuthority의 비공개 도우미 가운데 처리기에 필요한 것만 연다.
// 1a단계에는 지금 있는 기능만 둔다 — 읽기 보기(IEscapeStateView)·쓰기 창구(EscapeStateWriter)는 3단계에서 더한다.
public interface IEscapeHost
{
    EscapeState State { get; }
    EscapeCatalogSO Catalog { get; }
    IEscapeWorld World { get; }             // 씬 정보(EscapeManager가 구현)

    bool IsActiveEscaper(int actor);                        // 괴물이 아니고, 탈출·탑승하지 않았고, 잡히지 않은 참가자
    bool IsNear(int actor, Vector3 target, float reach);    // 방장이 받은 마지막 위치 기준 거리 검사
    bool TryLastPosition(int actor, out Vector3 at);        // 방장이 받은 마지막 위치
    int HeldTool(int actor, ToolKind kind);                 // 들고 있는 그 종류 도구의 아이템 번호(없으면 -1)
    void UseUpTool(int item);
    void Give(int actor, int item, Vector3 fallbackGround); // 받을 수 없으면 그 자리 바닥에
}

// 처리기가 보는 씬 정보. 맵 씬의 EscapeManager가 구현한다.
public interface IEscapeWorld
{
    Transform BuildingTransform(int b);
    Vector3 ChestPosition(int anchor);
    Vector3 SafeGroundPoint(Vector3 requested, int roll);
}
