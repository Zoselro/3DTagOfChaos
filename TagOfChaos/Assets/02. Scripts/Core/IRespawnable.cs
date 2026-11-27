using UnityEngine;

// 맵 밖으로 떨어졌을 때 스폰 지점으로 돌아갈 수 있는 캐릭터(쿠키·괴물 공통, Bug-fix-plan.md §30.4).
// VoidKillZone·FallGuard는 캐릭터 종류를 몰라도 이 계약만으로 처리한다 — 예전에는 둘 다 쿠키(HideOrSeekPlayer)만
// 알아서 괴물이 떨어지면 영원히 추락했다. 새 캐릭터 종류가 생겨도 이 인터페이스만 구현하면 된다.
public interface IRespawnable
{
    // 물리 소유자(PhotonView.IsMine)만 순간이동을 수행한다 — 원격 복사본은 동기화로 따라온다.
    bool IsLocallyControlled { get; }

    void RespawnToSpawnPoint();

    // Request1009Plan §99.2 HeavenOfBakery 허공: 되돌리지 않고 이 자리(순간이동되던 높이)에 붙잡아 둔다 — 방장이 부서짐을 확정하면 거기서 부서진다.
    // 쿠키만 붙잡고, 괴물은 아무것도 하지 않는다(괴물은 떨어져도 부서지지 않는다).
    void HoldForFallBreak(Vector3 at);

    // Request1127 6부 G8: 지금 되돌릴 수 있는 캐릭터인가 — 죽어서 관전 중인 술래는 false(되돌리지도, 소리 내지도 않는다)
    bool CanRespawn { get; }
}
