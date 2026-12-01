// 판 흐름 요청 처리기 설치기(AgentPlan.md 4.1). 주인: escape-core.
// 판 흐름 처리기 12종(OpenChest·RocketInsert·RocketBoard·Exit·RepairBegin·RepairStop·RepairFinish·DismantleBegin·Dismantle·
// RainbowOpen·RainbowBreak·RainbowHit)을 한 줄씩 등록한다(처리기는 Requests/Core). 등록한 요청은 EscapeAuthority의 임시 처리기(LegacyRequestHandler)가 저절로 빠진다.
// EscapeAuthority 생성자에서만 부른다.
public static class EscapeCoreHandlers
{
    public static void Install(EscapeAuthority authority, IEscapeHost host)
    {
        authority.Register(new OpenChestHandler(authority, host));
        authority.Register(new RocketInsertHandler(authority, host));
        authority.Register(new RocketBoardHandler(authority, host));
        authority.Register(new ExitHandler(authority, host));
        authority.Register(new RepairBeginHandler(authority, host));
        authority.Register(new RepairStopHandler(authority, host, finish: false));   // EscapeOp.RepairStop
        authority.Register(new RepairStopHandler(authority, host, finish: true));    // EscapeOp.RepairFinish

        // 해체 시작·끝이 같은 기록을 본다 — 잡힘·나감 때 EscapeAuthority.ClearPersonal이 비운다.
        DismantleTracker dismantles = authority.Dismantles;
        authority.Register(new DismantleBeginHandler(authority, host, dismantles));
        authority.Register(new DismantleHandler(authority, host, dismantles));

        authority.Register(new RainbowOpenHandler(authority, host));
        authority.Register(new RainbowBreakHandler(authority, host));
        authority.Register(new RainbowHitHandler(authority, host));   // §110 W
    }
}
