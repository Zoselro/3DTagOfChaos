// 판 흐름 요청 처리기 설치기(AgentPlan.md 4.1). 주인: escape-core.
// 1b에서 판 흐름 처리기 12종(OpenChest·RocketInsert·RocketBoard·Exit·RepairBegin·RepairStop·RepairFinish·DismantleBegin·Dismantle·
// RainbowOpen·RainbowBreak·RainbowHit)을 여기 한 줄씩 등록한다. 등록한 요청은 EscapeAuthority의 임시 처리기(LegacyRequestHandler)가 저절로 빠진다.
// EscapeAuthority 생성자에서만 부른다.
public static class EscapeCoreHandlers
{
    public static void Install(EscapeAuthority authority, IEscapeHost host)
    {
        // 1b에서 채운다. 예: authority.Register(new OpenChestHandler(host));
    }
}
