using UnityEngine;

// 4단계(AgentPlan.md 4.4): 탈출 모드 밖(괴물·플레이어·맵·UI·소리)이 탈출 판에 묻는 것만 모은 계약(추상화).
// 구현은 EscapeManager를 감싼 EscapeManagerSession 하나이고, 판이 없으면 빈 세션(Null Object)이 지금의 정적 창구와 같은 값을 돌려준다.
// Photon 타입은 쓰지 않는다 — 사람은 우리 번호(actor slot), 시간은 Net.Clock 기준 double.
public interface IEscapeSession
{
    bool IsActive { get; }
    bool ActionsAllowed { get; }
    IEscapeStateView State { get; }   // 판이 없거나 아직 상태가 없으면 null

    bool HasLeftMap(int actor);
    bool HasEscaped(int actor);
    bool IsRidingVehicle(int actor);
    bool IsVehicleProtected(int actor);
    bool IsDeparting(double now);

    Transform FirstEscapeFocus { get; }   // 판이 없으면 null
    Transform RocketTransform { get; }    // 판이 없거나 로켓이 없으면 null

    void Request(EscapeOp op, int a = 0, int b = 0, Vector3 pos = default, int[] targets = null);
    void StartWitchTimer(Vector3 point);
}

public static class EscapeSessions
{
    private static readonly IEscapeSession none = new NoEscapeSession();
    private static IEscapeSession current;

    public static IEscapeSession Current => current ?? none;

    internal static void Bind(IEscapeSession session) => current = session;
    internal static void Unbind(IEscapeSession session) { if (ReferenceEquals(current, session)) current = null; }

    // 판이 없을 때: EscapeManager의 정적 창구가 Instance == null일 때 돌려주던 값과 같다(동작 변화 0).
    private sealed class NoEscapeSession : IEscapeSession
    {
        public bool IsActive => false;
        public bool ActionsAllowed => EscapeManager.ActionsAllowed;   // 판 단계만 보는 규칙이라 판이 없어도 같은 값
        public IEscapeStateView State => null;
        public bool HasLeftMap(int actor) => false;
        public bool HasEscaped(int actor) => false;
        public bool IsRidingVehicle(int actor) => false;
        public bool IsVehicleProtected(int actor) => false;
        public bool IsDeparting(double now) => false;
        public Transform FirstEscapeFocus => null;
        public Transform RocketTransform => null;
        public void Request(EscapeOp op, int a = 0, int b = 0, Vector3 pos = default, int[] targets = null) { }
        public void StartWitchTimer(Vector3 point) { }
    }
}

// EscapeManager는 같은 이름의 정적 창구(IsActive·HasLeftMap…)를 어댑터로 남겨 두므로, 계약은 이 감싸는 객체가 구현한다(캡슐화).
public sealed class EscapeManagerSession : IEscapeSession
{
    private readonly EscapeManager manager;

    public EscapeManagerSession(EscapeManager manager) { this.manager = manager; }

    public bool IsActive => manager != null && manager.isActiveAndEnabled;
    public bool ActionsAllowed => EscapeManager.ActionsAllowed;
    public IEscapeStateView State => manager != null ? manager.State : null;
    public bool HasLeftMap(int actor) => EscapeManager.HasLeftMap(actor);
    public bool HasEscaped(int actor) => EscapeManager.HasEscaped(actor);
    public bool IsRidingVehicle(int actor) => EscapeManager.IsRidingVehicle(actor);
    public bool IsVehicleProtected(int actor) => EscapeManager.IsVehicleProtected(actor);
    public bool IsDeparting(double now) => manager != null && manager.IsDeparting(now);
    public Transform FirstEscapeFocus => manager != null ? manager.FirstEscapeFocus : null;
    public Transform RocketTransform => manager != null && manager.Rocket != null ? manager.Rocket.transform : null;
    public void Request(EscapeOp op, int a = 0, int b = 0, Vector3 pos = default, int[] targets = null) { if (manager != null) manager.Request(op, a, b, pos, targets); }
    public void StartWitchTimer(Vector3 point) { if (manager != null) manager.StartWitchTimer(point); }
}
