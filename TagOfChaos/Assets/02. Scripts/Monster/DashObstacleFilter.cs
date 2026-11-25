using System.Collections.Generic;
using UnityEngine;

// Request1009Plan.md §106 D3 — "이 콜라이더를 돌진이 뚫는가".
// - 추상화: IDashObstacleFilter.PassThrough
// - 상속: DashObstacleFilterBase(콜라이더별 결과 캐시 공통) ← MarkedPropFilter
// - 다형성: DashPassThrough는 어떤 필터인지 모른다(부서진 잔해 등 다른 규칙을 넣어도 돌진 코드는 그대로)
// - 캡슐화: 캐시는 기반 클래스 안에만
public interface IDashObstacleFilter
{
    bool PassThrough(Collider c);
}

public abstract class DashObstacleFilterBase : IDashObstacleFilter
{
    private readonly Dictionary<int, bool> cache = new Dictionary<int, bool>();   // 콜라이더 InstanceID → 결과(맵 소품은 판 동안 그대로)

    public bool PassThrough(Collider c)
    {
        if (c == null || c.isTrigger) return false;
        int id = c.GetInstanceID();
        if (!cache.TryGetValue(id, out bool pass)) cache[id] = pass = Evaluate(c);
        return pass;
    }

    public void ClearCache() => cache.Clear();

    protected abstract bool Evaluate(Collider c);
}

// 표시(DashPassable)가 붙은 소품의 콜라이더만. 캐릭터(쿠키·AI·술래)는 표시가 없어 언제나 막힌다 — 잡기는 따로(쿠키 층 SphereCast).
public sealed class MarkedPropFilter : DashObstacleFilterBase
{
    protected override bool Evaluate(Collider c) => c.GetComponentInParent<DashPassable>(true) != null && c.GetComponentInParent<IGameCharacter>() == null;
}
