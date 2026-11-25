// §109 H1 몸 동작을 이동 갱신 대신 정하는 쪽(헬리콥터 모자 비행 등). 이동이 잠긴 동안 HideOrSeekPlayer가 이 상태를 쓴다.
public interface IMotionOverride
{
    PlayerMoveState State { get; }
}

// 헬리콥터 모자로 나는 동안: 서 있는 자세(뛰던 동작이 남지 않게).
public sealed class FlightIdleOverride : IMotionOverride
{
    public PlayerMoveState State => PlayerMoveState.Idle;
}
