using System.Collections.Generic;
using UnityEngine;
using TagOfChaos.Networking;

// 사이렌 철창 안에서 점프 연타(EscapeOp.CageMash, §68 GP5). 예전 EscapeAuthority.CageMash와 같다. 주인: escape-items
// 철창 안(방장 기록 위치)이고 너무 빠르지 않으면 한 번 센다. 다 차면 부서진다. 연타 간격 표(mashAt)는 이 처리기 안에 둔다.
public sealed class CageMashHandler : EscapeRequestHandler, IPlayerScoped
{
    private readonly Dictionary<int, float> mashAt = new Dictionary<int, float>();

    public CageMashHandler(IEscapeHost host) : base(host) { }

    public override EscapeOp Op => EscapeOp.CageMash;
    protected override bool RequiresActiveEscaper => true;

    protected override bool Apply(in EscapeRequest request)
    {
        int actor = request.Sender;
        IEscapeStateView state = Host.View;
        int i = state.BombIndex(request.A);
        if (i < 0 || !state.Bombs[i].Caged || RoomState.IsMonster(actor)) return false;
        if (!Host.TryLastPosition(actor, out Vector3 at)) return false;
        EscapeState.Bomb bomb = state.Bombs[i];
        if (!SirenCage.Ring(Host.World.BuildingTransform(bomb.Building), out Vector3 c, out float r) || !SirenCage.Inside(at, c, r + 1f)) return false;
        if (mashAt.TryGetValue(actor, out float last) && Time.time - last < SirenCage.MashMinInterval) return false;
        mashAt[actor] = Time.time;
        bomb.Mash++;
        bool broken = SirenCage.ShouldRelease(bomb.Mash, bomb.CagedAt, Net.Clock.Time);
        if (broken) { bomb.Spent = true; bomb.SpentAt = Net.Clock.Time; }
        Writer.SetBomb(i, bomb);
        return broken || bomb.Mash % 3 == 0; // 게이지는 3번마다 보낸다(상태 전송 줄이기)
    }

    public void Forget(int actor) => mashAt.Remove(actor);
    public void ForgetAll() => mashAt.Clear();
}
