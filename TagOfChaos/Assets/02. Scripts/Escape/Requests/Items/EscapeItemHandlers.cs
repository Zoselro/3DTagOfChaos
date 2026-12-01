// 아이템 요청 처리기 설치기(AgentPlan.md 4.1). 주인: escape-items, 1c에서 채움.
// escape-core가 1b 준비(AgentPlan.md 10.2 ①)에서 호출 자리만 빈 뼈대로 만들었다 — 이 파일의 내용은 escape-items가 고친다.
// 1c에서 아이템 처리기 19종(PickUp·Drop·DropAll·ToolUse·Throw·HatFly·HatEscape·PlaceBomb·RemoveBomb·CageMash·DecoyCatch·CarriageBoard·
// CannonBoard·SkyCannonBoard·MonsterWarp·GlideOpen·GlideClose·FellFromSky·SearchBomb)을 여기 한 줄씩 등록한다.
// 등록한 요청은 EscapeAuthority의 임시 처리기(LegacyRequestHandler)가 저절로 빠진다. EscapeAuthority 생성자에서만 부른다.
public static class EscapeItemHandlers
{
    public static void Install(EscapeAuthority authority, IEscapeHost host)
    {
        // 1c에서 채운다. 예: authority.Register(new CageMashHandler(host));
    }
}
