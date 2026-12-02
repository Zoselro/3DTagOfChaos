using UnityEngine;

// 재료 건물 규칙(Request1009Plan.md §99.5·§99.18, 순수 계산 — 시험). 숫자는 이 클래스에만 둔다(캡슐화).
// - 필요한 재료 = 쿠키 + 1(4명 → 3, 5명 → 4). 그만큼 넣으면 탈출구가 열린다 — 어느 건물에 넣어도 된다.
// - 재료를 받는 건물 = 필요 + 1(4명 → 4곳 중 3, 5명 → 5곳 중 4). 맵 건물이 그보다 많으면 뒤쪽(5번째)은 쉬는 건물(Active = false).
// - 마지막 재료 하나 남음(넣은 수 = 필요 − 1)이 처음 되면 술래 강화가 켜지고 그 판 끝까지 유지(방장이 RageSince에 적는다).
public static class BuildingRules
{
    public static int Required(int cookies, int buildings) => Mathf.Clamp(cookies + 1, 1, Mathf.Max(1, buildings));
    public static int ActiveCount(int required, int buildings) => Mathf.Clamp(required + 1, 1, Mathf.Max(1, buildings));

    public static bool ExitsShouldOpen(IEscapeStateView s) => s != null && s.RequiredBuildings > 0 && s.RepairedCount >= s.RequiredBuildings;
    public static bool ReachedLastOne(IEscapeStateView s) => s != null && s.RequiredBuildings > 0 && s.RepairedCount >= s.RequiredBuildings - 1;
    public static bool RageActive(IEscapeStateView s) => s != null && s.RageSince > 0;

    // Request1202 P2 #19 마녀 시간(타임어택)이 되면 새 수리를 받지 않고 하던 수리도 멈춘다. 이미 가동된 건물·열린 탈출구는 그대로.
    public static bool RepairOpen(WitchMode mode) => mode != WitchMode.TimeAttack;
}
