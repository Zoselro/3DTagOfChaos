using UnityEngine;

// 부서질 때 함께 멈추는 것(Request1127 6부 G4). 예전에는 부서짐이 메시 렌더러·충돌체·조명만 꺼서, 분수의 물 파티클·물소리·물 흐름이
// 부서진 뒤에도 계속 돌았다. 부서지는 물체 아래의 이 계약을 가진 것을 모두 모아(DestructibleCatalog) 부서짐/되살림 때 함께 부른다.
// 부서짐 상태는 방장이 복제하고 각 화면이 적용하므로 Photon·Steam 같다.
public interface IBreakReactor
{
    void SetBroken(bool broken);
}

// 파티클(유니티 컴포넌트라 계약을 직접 붙일 수 없다 — 어댑터)
public sealed class ParticleBreakReactor : IBreakReactor
{
    private readonly ParticleSystem particles;

    public ParticleBreakReactor(ParticleSystem particles)
    {
        this.particles = particles;
    }

    public void SetBroken(bool broken)
    {
        if (particles == null) return;
        if (broken) particles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear); // 남은 물방울도 바로 지운다(자식 파티클은 각자 모인다)
        else particles.Play(false);
    }
}
