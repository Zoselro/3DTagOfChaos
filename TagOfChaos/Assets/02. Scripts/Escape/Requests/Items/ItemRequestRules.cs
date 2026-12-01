using System.Collections.Generic;
using UnityEngine;
using TagOfChaos.Networking;

// 아이템 요청 처리기들이 함께 쓰는 상태 없는 도우미(AgentPlan.md 4.1, 1c). 주인: escape-items.
// EscapeAuthority의 같은 이름 비공개 정적 도우미를 그대로 옮겨 왔다(원본은 1 정리 단계에서 escape-core가 지운다).
public static class ItemRequestRules
{
    // 도구 사거리 여유(동기화 지연·몸 크기) — 예전 EscapeAuthority.ToolReachSlack
    public const float ToolReachSlack = 3f;

    // 수평 거리
    public static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

    // 그 사람의 술래 캐릭터(없으면 그 사람의 아무 캐릭터).
    public static IGameCharacter MonsterOf(int actor)
    {
        foreach (IGameCharacter c in CharacterRegistry.All)
            if (c.Role == CharacterRole.Monster && c.View != null && c.View.Owner != null && c.View.Owner.ActorNumber == actor) return c;
        return CharacterRegistry.FindByOwner(actor);
    }

    // 쓴 사람 자신의 캐릭터(스케이트 등 자기에게 쓰는 도구).
    public static int[] SelfView(int actor)
    {
        IGameCharacter c = CharacterRegistry.FindByOwner(actor);
        return c != null && c.View != null ? new[] { c.View.ViewID } : new int[0];
    }

    // 괴물을 뺀 대상(스턴건만 괴물을 맞힌다, §59 AT3).
    public static int[] WithoutMonsters(int[] targets)
    {
        var kept = new List<int>(targets.Length);
        foreach (int viewId in targets)
        {
            NetEntity view = NetEntity.Find(viewId);
            IGameCharacter c = view != null ? view.GetComponent<IGameCharacter>() : null;
            if (c == null || c.Role != CharacterRole.Monster) kept.Add(viewId);
        }
        return kept.ToArray();
    }

    // §108 C4: 던진 사람 화면 시각(미래로 꾸민 시각은 그 사람 시계의 '지금'으로 자름).
    public static int ThrowStamp(in EscapeRequest r) =>
        GrabIntervalClock.EffectiveStamp(r.Stamp, unchecked(GrabKillAuthority.Clock.SenderNowStamp(r.Sender) + GrabKillAuthority.FutureSlackMs));

    // 쿨타임이 아직인가: 던진 사람 시각 기록이 있으면 그 간격으로, 없으면(방장이 막 바뀜·옛 클라이언트) 예전 readyAt(방장 Time.time)으로.
    public static bool ThrowTooSoon(GrabIntervalClock clock, Dictionary<int, float> readyAt, in EscapeRequest r, float cooldown)
    {
        float since = r.Stamp != 0 ? clock.SecondsSinceLast(r.Sender, ThrowStamp(r)) : float.MaxValue;
        if (since != float.MaxValue) return CooldownRules.TooSoon(since, cooldown, EscapeAuthority.CooldownSlack);
        return readyAt.TryGetValue(r.Sender, out float ready) && Time.time < ready - EscapeAuthority.CooldownSlack;
    }

    // AI 잡기 거절 알림 내용: "AI 번호|이유"(§108 C3 — 옛 클라이언트는 이유를 읽지 않고 그대로 동작한다).
    public static string DecoyRejectText(int id, string why) => string.IsNullOrEmpty(why) ? id.ToString() : $"{id}|{why}";
}
