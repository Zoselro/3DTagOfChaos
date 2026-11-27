using UnityEngine;

// 술래방 문이 열리는 모습(Request1127 6부 G1). 맵마다 문 모양이 달라 방법을 고른다(다형성). 문 충돌체는 움직이지 않고
// 모습 전용 물체(MonsterRoomDoor가 만든 DoorLook)만 움직인다.
public enum DoorOpenStyle
{
    Sink,   // 바닥으로 내려감(기본 — 벽 위로 튀어나오지 않는다)
    Lift,   // 위로 올라감(창살문처럼)
    Swing,  // 한쪽 끝을 축으로 옆으로 열림
}

public abstract class DoorOpenMotion
{
    public const float Seconds = 0.8f;

    // t: 0 닫힘 → 1 열림. look은 hinge 아래에 있고, hinge의 닫힌 자리·방향을 기준으로 움직인다.
    public abstract void Apply(Transform hinge, Vector3 closedPos, Quaternion closedRot, Vector3 size, float t);

    // 다 열리면 그리지 않는다(그리기 비용 0) — 옆으로 열린 문은 열린 채 보인다
    public virtual bool HideWhenOpen => true;

    protected static float Ease(float t) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));

    private static readonly DoorOpenMotion sink = new VerticalDoorMotion(-1f);
    private static readonly DoorOpenMotion lift = new VerticalDoorMotion(1f);
    private static readonly DoorOpenMotion swing = new SwingDoorMotion(100f);

    public static DoorOpenMotion For(DoorOpenStyle style) =>
        style == DoorOpenStyle.Lift ? lift : style == DoorOpenStyle.Swing ? swing : sink;
}

public sealed class VerticalDoorMotion : DoorOpenMotion
{
    private readonly float direction; // +1 위, -1 아래

    public VerticalDoorMotion(float direction)
    {
        this.direction = direction;
    }

    public override void Apply(Transform hinge, Vector3 closedPos, Quaternion closedRot, Vector3 size, float t)
    {
        hinge.SetPositionAndRotation(closedPos + Vector3.up * (direction * size.y * 1.02f * Ease(t)), closedRot);
    }
}

public sealed class SwingDoorMotion : DoorOpenMotion
{
    private readonly float angle;

    public SwingDoorMotion(float angle)
    {
        this.angle = angle;
    }

    public override bool HideWhenOpen => false;

    public override void Apply(Transform hinge, Vector3 closedPos, Quaternion closedRot, Vector3 size, float t)
    {
        hinge.SetPositionAndRotation(closedPos, Quaternion.AngleAxis(angle * Ease(t), Vector3.up) * closedRot);
    }
}
