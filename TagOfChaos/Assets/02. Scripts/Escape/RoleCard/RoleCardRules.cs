using UnityEngine;

// Request1127 10부: 시작할 때 역할 카드(뒷면 → 2초 → 스파이/러너 앞면).
// 이 화면이 어떤 카드를 보여 줄지, 언제 시작해도 되는지(순수 규칙 — EditMode 시험).
public enum RoleCardKind : byte { None, Runner, Spy }

public static class RoleCardRules
{
    // 술래는 카드가 없다. 역할이 확정되지 않았으면(스파이 배열이 아직 안 옴) 아직 모른다.
    public static RoleCardKind KindFor(bool rolesSettled, bool localMonster, bool localSpy)
    {
        if (!rolesSettled || localMonster) return RoleCardKind.None;
        return localSpy ? RoleCardKind.Spy : RoleCardKind.Runner;
    }

    // 로딩 화면이 걷혔고, 판 시작 값을 다 받았고, 결과 화면이 아니고, 보여 줄 카드가 있을 때.
    public static bool CanStart(bool loadingShowing, bool gateWaiting, bool resultShown, RoleCardKind kind) =>
        !loadingShowing && !gateWaiting && !resultShown && kind != RoleCardKind.None;

    // 시작 버튼 때 방장이 판 시작 값과 함께 한 번에 쓴다(스파이 0명이면 빈 배열). 술래는 그 전에 대기실에서 정해진다.
    // 공유 상태(Net.State)만 읽으므로 Photon·Steam·Local이 같다.
    public static bool RolesSettled() => RoomState.TryGetIntArray(NetKeys.SpyActorNumbers, out _);

    public static RoleCardKind LocalKind() => KindFor(RolesSettled(), RoomState.IsLocalMonster(), RoomState.IsLocalSpy());

    // 술래라면 이번 맵에서는 카드를 영영 만들지 않는다. 술래는 대기실에서 정해지므로 스파이 목록을 기다리지 않는다
    // (오프라인 개발 방의 술래 시작은 스파이 목록을 쓰지 않는다).
    // public static bool NeverForLocal() => RolesSettled() && RoomState.IsLocalMonster();
    public static bool NeverForLocal() => RoomState.IsLocalMonster();
}
