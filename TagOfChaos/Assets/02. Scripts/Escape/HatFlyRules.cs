using System.Collections.Generic;

// §110 H 헬리콥터 모자를 쓸 수 있는지(추상화 — 규칙 하나하나는 IHatFlyRule). 본인 화면(먼저 막고 안내)과 방장(조작 방지)이 같은 규칙을 쓴다.
public interface IHatFlyRule
{
    bool Allows(IGameCharacter wearer, out string why);
}

// 다른 쿠키를 든 채로는 쓸 수 없다(사용자 요청 — 들린 쿠키가 같이 날아가던 문제).
public sealed class NotCarryingRule : IHatFlyRule
{
    public bool Allows(IGameCharacter wearer, out string why)
    {
        why = "carrying";
        return !(wearer is HideOrSeekPlayer p) || !p.IsCarryingSomeone;
    }
}

public static class HatFlyRules
{
    private static readonly List<IHatFlyRule> rules = new List<IHatFlyRule> { new NotCarryingRule() };

    public static bool Allow(IGameCharacter wearer, out string why)
    {
        foreach (IHatFlyRule r in rules)
            if (!r.Allows(wearer, out why)) return false;
        why = null;
        return true;
    }

    public static bool Allow(int actor, out string why) => Allow(CharacterRegistry.FindByOwner(actor), out why);
}
