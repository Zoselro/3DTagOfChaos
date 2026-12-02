using System.Collections.Generic;
using UnityEngine;
using TagOfChaos.Networking;

// Request1202 P1 #10 사이렌 철창을 술래가 무지개 상자처럼 내려찍어 부순다(ISlamTarget, 1회). 주인: escape-items
// SirenTrapPresenter가 철창(건물 둘레 원)을 세울 때 붙이고, 철창이 풀리면 끈다(Active에서 빠짐).
// 손바닥이 닿는 자리 = 술래에게 가장 가까운 둘레 점(허리 높이). 판정은 방장(EscapeOp.CageBreak → Host.TryBreakCage).
public sealed class SirenCageSlamTarget : MonoBehaviour, ISlamTarget
{
    private static readonly List<SirenCageSlamTarget> active = new List<SirenCageSlamTarget>();
    public static IReadOnlyList<SirenCageSlamTarget> Active => active;

    private EscapeManager manager;
    private int bombId;
    private Vector3 center;
    private float radius;
    private Transform aim;   // 마지막으로 CanSlam을 물은 술래(SlamPoint를 그 술래 쪽 둘레에 둔다)

    public int BombId => bombId;

    public void Init(EscapeManager owner, int bomb, Vector3 ringCenter, float ringRadius)
    {
        manager = owner;
        bombId = bomb;
        center = ringCenter;
        radius = ringRadius;
    }

    private void OnEnable() { if (!active.Contains(this)) active.Add(this); }
    private void OnDisable() => active.Remove(this);

    // 술래 쪽 둘레 점, 높이는 땅 + 허리 높이 내려찍기(SlamRules.HighHand)
    public Vector3 SlamPoint => RingPoint(center, radius, aim != null ? aim.position : center + Vector3.forward * radius);

    public static Vector3 RingPoint(Vector3 ringCenter, float ringRadius, Vector3 from)
    {
        Vector3 d = from - ringCenter;
        d.y = 0f;
        if (d.sqrMagnitude < 1e-4f) d = Vector3.forward;
        Vector3 p = ringCenter + d.normalized * ringRadius;
        p.y = ringCenter.y + SlamRules.HighHand;
        return p;
    }

    public bool CanSlam(MonsterController monster)
    {
        if (monster == null || !EscapeManager.ActionsAllowed || manager == null) return false;
        IEscapeStateView s = manager.State;
        if (s == null) return false;
        int i = s.BombIndex(bombId);
        if (i < 0 || !s.Bombs[i].Caged) return false;
        if (monster.View != null && monster.View.Owner != null && MonsterEffectRules.IsSealed(s, monster.View.Owner.ActorNumber, Net.Clock.Time)) return false;   // #9 봉인 중
        aim = monster.transform;
        return true;
    }

    public bool IsFinalBlow => true;   // 1번이면 부서진다

    public void RequestHit()
    {
        if (manager != null) manager.Request(EscapeOp.CageBreak, bombId, 0, SlamPoint);
    }
}
