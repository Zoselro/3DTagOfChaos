// 아이템 요청 처리기 설치기(AgentPlan.md 4.1). 주인: escape-items.
// 1c: 아이템 처리기 19종을 한 줄씩 등록한다(옛 임시 처리기는 3c에서 지웠다).
// 아이템 요청을 더하면 여기 한 줄을 더한다(같은 Op 두 번은 Register가 막는다). EscapeAuthority 생성자에서만 부른다.
public static class EscapeItemHandlers
{
    public static void Install(EscapeAuthority authority, IEscapeHost host)
    {
        // 들기·인벤토리
        authority.Register(new PickUpHandler(host));
        authority.Register(new DropHandler(host));
        authority.Register(new DropAllHandler(host));
        // 도구·던지기
        authority.Register(new ToolUseHandler(host));
        authority.Register(new ThrowHandler(host));
        authority.Register(new SearchBombHandler(host));   // 옛 요청 — 언제나 받지 않는다
        // 헬리콥터 모자
        authority.Register(new HatFlyHandler(host));
        authority.Register(new HatEscapeHandler(host));
        // 함정(사이렌)
        authority.Register(new PlaceBombHandler(host));
        authority.Register(new RemoveBombHandler(host));
        authority.Register(new CageMashHandler(host));
        authority.Register(new CageBreakHandler(host));   // Request1202 P1 #10 술래 내려찍기로 철창 부수기
        // 괴물: AI 잡기·순간이동
        authority.Register(new DecoyCatchHandler(host));
        authority.Register(new MonsterWarpHandler(host));
        // 탈것
        authority.Register(new CarriageBoardHandler(host));
        authority.Register(new CannonBoardHandler(host));
        authority.Register(new SkyCannonBoardHandler(host));
        // 하늘 섬: 패러글라이더·추락
        authority.Register(new GlideOpenHandler(host));
        authority.Register(new GlideCloseHandler(host));
        authority.Register(new FellFromSkyHandler(host));
    }
}
