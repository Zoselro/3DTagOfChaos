// 바주카·거대 괴물 밟기가 함께 쓰는 "지금 해칠 수 없는가"(research.md V-04, Plan.md/V11FixPlan.md P7 — 사용자 결정 Q1).
// 잡기(GrabKillAuthority)와 같은 보호: 탈출함, 문 닫힌 호박 마차 안·콜라/하늘 대포 비행 중(IsVehicleProtected), 회피 중.
// 보호 중이면 처치도 기절도 없다.
public static class KillRules
{
    public static bool IsShielded(IGameCharacter c)
    {
        if (c == null || c.View == null || c.View.Owner == null) return true;
        int actor = c.View.Owner.ActorNumber;
        if (EscapeManager.HasLeftMap(actor) || EscapeManager.IsVehicleProtected(actor)) return true;
        return c is HideOrSeekPlayer cookie && cookie.IsDodgeInvulnerable;
    }

    // AI(미끼): 하늘 대포로 날아가는 중이면 보호한다 — 잡기(EscapeAuthority.DecoyCatch)가 비행 중인 AI를 거절하는 것과 같다.
    public static bool IsDecoyShielded(EscapeManager manager, int decoyId, double now) =>
        manager != null && manager.Routes.TryActive(decoyId, now, out DecoyRoute route) && route.Gait == DecoyGait.Fly && now < route.EndsAt;
}
