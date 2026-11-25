using UnityEngine;

// 물리 층 이름·번호(§104). ItemSurface = 사탕 숲 풀밭 수풀·버섯 충돌체 층 — 일반 충돌체처럼 모든 층(플레이어·술래 포함)과 부딪히고
// 아이템은 그 위에 놓인다(기본 레이캐스트). 카메라만 이 층을 무시한다(수풀에 카메라가 당겨지지 않게). 사용자 요청으로 플레이어 충돌 켬.
public static class GameLayers
{
    public const string ItemSurfaceName = "ItemSurface";
    public const int ItemSurface = 13;
    public const int ItemSurfaceMask = 1 << ItemSurface;
    public static readonly string[] CharacterLayers = { "PlayerCapsule", "Cookie", "Monster", "BrokenCookie" };
    public const string ItemOnlyName = "ItemOnly";   // 낮은 풀 혹: 어느 층과도 부딪히지 않고 레이캐스트(아이템 높이)에만 걸린다
    public const int ItemOnly = 14;
    public const int ItemOnlyMask = 1 << ItemOnly;
    public static int WithoutItemSurface(int mask) => mask & ~ItemSurfaceMask & ~ItemOnlyMask;
}
