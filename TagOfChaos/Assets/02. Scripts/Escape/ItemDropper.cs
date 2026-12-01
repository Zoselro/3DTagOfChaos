using UnityEngine;

// 들고 있는 아이템을 땅에 놓기(Request1009Plan.md §101.1). 방장 규칙(EscapeAuthority)에서 떼어 냈다.
// - 캡슐화: 퍼뜨리는 각도·간격, 상태 쓰기(Loc·Pos), 안전한 땅 고르기는 이 클래스만 안다.
// - 추상화: 부르는 쪽은 IItemDropper·IDropSite만 본다.
// - 다형성: "어디에 놓을지"는 IDropSite 구현마다 다르다(요청 자리 검사 / 정해진 자리 / 모자 이륙 자리).
public interface IItemDropper
{
    bool DropOne(int actor, int slot, IDropSite site);
    int DropAll(int actor, IDropSite site);   // 떨어뜨린 개수
    void PutOnGround(int item, Vector3 pos);
}

// 떨어뜨릴 자리를 정하는 데 필요한 방장 정보(읽기 전용).
public interface IDropContext
{
    bool TryLastPosition(int actor, out Vector3 at);   // 방장이 받은 마지막 위치
    bool TryTakeoff(int actor, out Vector3 at);        // 모자 이륙 자리
    Vector3 Fallback();                                // 위치를 모를 때(맵의 안전한 점)
    float Reach { get; }                               // 요청 자리가 이보다 멀면 조작으로 보고 발밑으로
}

public interface IDropSite
{
    Vector3 Resolve(IDropContext ctx, int actor);
}

public static class DropSites
{
    // 요청한 자리(그 사람에게서 Reach보다 멀면 발밑으로) — 예전 ValidDropPosition
    public static IDropSite Requested(Vector3 pos) => new RequestedSite(pos);
    // 방장이 정한 자리 그대로(검사 없음) — 예전 trusted: true
    public static IDropSite Fixed(Vector3 pos) => new FixedSite(pos);
    // 모자 이륙 자리(없으면 마지막 위치, 그것도 없으면 Fallback) — §101.1
    public static readonly IDropSite Takeoff = new TakeoffSite();

    private sealed class RequestedSite : IDropSite
    {
        private readonly Vector3 pos;
        public RequestedSite(Vector3 p) => pos = p;
        public Vector3 Resolve(IDropContext ctx, int actor) =>
            ctx.TryLastPosition(actor, out Vector3 at) && Vector3.Distance(at, pos) > ctx.Reach ? at : pos;
    }

    private sealed class FixedSite : IDropSite
    {
        private readonly Vector3 pos;
        public FixedSite(Vector3 p) => pos = p;
        public Vector3 Resolve(IDropContext ctx, int actor) => pos;
    }

    private sealed class TakeoffSite : IDropSite
    {
        public Vector3 Resolve(IDropContext ctx, int actor)
        {
            if (ctx.TryTakeoff(actor, out Vector3 t)) return t;
            return ctx.TryLastPosition(actor, out Vector3 at) ? at : ctx.Fallback();
        }
    }
}

public sealed class ItemDropper : IItemDropper
{
    public const float Spread = 0.6f;   // 여러 개를 놓을 때 자리에서 떨어진 거리(90°씩 돌려 놓는다)

    private readonly System.Func<EscapeStateWriter> writer;   // read each call: the host swaps state on Initialize/Adopt
    private readonly IDropContext ctx;
    private readonly System.Func<Vector3, Vector3> safeGround;   // 술래방 안·맵 밖·닿지 않는 높이면 가까운 안전한 땅으로(EscapeManager.SafeGroundPoint)

    // 3단계(AgentPlan.md 4.3): 쓰기는 EscapeStateWriter로만, 읽기는 그 창구의 View로.
    public ItemDropper(System.Func<EscapeStateWriter> writer, IDropContext context, System.Func<Vector3, Vector3> safeGround)
    {
        this.writer = writer;
        ctx = context;
        this.safeGround = safeGround;
    }

    // 예전 부르는 쪽(EscapeAuthority·시험)용: 상태를 주면 상태 객체마다 창구를 하나 만들어 다시 쓴다.
    public ItemDropper(System.Func<EscapeState> state, IDropContext context, System.Func<Vector3, Vector3> safeGround)
        : this(WriterFor(state), context, safeGround) { }

    private static System.Func<EscapeStateWriter> WriterFor(System.Func<EscapeState> state)
    {
        EscapeState last = null;
        EscapeStateWriter cached = null;
        return () =>
        {
            EscapeState s = state();
            if (!ReferenceEquals(s, last))
            {
                last = s;
                cached = s != null ? new EscapeStateWriter(s) : null;
            }
            return cached;
        };
    }

    public bool DropOne(int actor, int slot, IDropSite site)
    {
        IEscapeStateView s = writer()?.View;
        int item = s != null ? s.HeldItemAt(actor, slot) : -1;
        if (item < 0) return false;
        PutOnGround(item, site.Resolve(ctx, actor));
        return true;
    }

    public int DropAll(int actor, IDropSite site)
    {
        IEscapeStateView s = writer()?.View;
        if (s == null) return 0;
        Vector3 origin = site.Resolve(ctx, actor);
        int n = 0;
        for (int i = 0; i < s.Items.Count; i++)
        {
            if (s.Items[i].Loc != ItemLocation.Held || s.Items[i].A != actor) continue;
            PutOnGround(i, SpreadPoint(origin, n++));
        }
        return n;
    }

    public void PutOnGround(int item, Vector3 pos)
    {
        EscapeStateWriter w = writer();
        EscapeState.Item it = w.View.Items[item];
        it.Loc = ItemLocation.Ground;
        it.Pos = safeGround(pos);
        w.SetItem(item, it);
    }

    public static Vector3 SpreadPoint(Vector3 origin, int index) => origin + Quaternion.Euler(0f, index * 90f, 0f) * Vector3.forward * Spread;
}
