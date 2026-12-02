// §110 S "스파이가 아는 것"을 한 곳에(캡슐화).
// - 물건 자체(그림·이름)는 모두 안다(사용자: 재료 모양까지 모르는 건 이상하다 — 예전 진저브레드 색 숨김도 더는 필요 없음).
// - 어느 건물에 필요한지는 쿠키만 안다(스파이·괴물은 모름, §25 그대로).
// - Request1202 P1 #17: 스파이도 지붕 빛기둥·재료 종류는 보지만, 건물 진행(완료 표시·꽂힌 재료 모델)은 모른다.
public static class SpyKnowledge
{
    public static bool KnowsItem(ItemSO item) => item != null;

    public static bool KnowsWhereNeeded(bool localSpy, bool localMonster) => !localSpy && !localMonster;

    public static bool LocalKnowsWhereNeeded => KnowsWhereNeeded(RoomState.IsLocalSpy(), RoomState.IsLocalMonster());

    public static bool KnowsProgress(bool localSpy) => !localSpy;

    public static bool LocalKnowsProgress => KnowsProgress(RoomState.IsLocalSpy());
}
