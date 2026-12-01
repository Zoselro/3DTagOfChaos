using System.Collections.Generic;

// 스파이 해체(§25.3 Q8): 누가 어느 건물을 언제부터 누르고 있는지. DismantleBegin·Dismantle 두 처리기가 함께 쓴다. 주인: escape-core.
// EscapeAuthority가 하나 만들어 두 처리기에 넘기고, 잡힘·나감 때 ClearPersonal이 Forget한다(예전 dismantleStarts와 같은 시점).
// 그래서 IPlayerScoped(나감 때만 비움)로 두지 않는다 — 잡혔을 때도 비워야 지금 동작과 같다.
public sealed class DismantleTracker
{
    private struct HoldStart
    {
        public int Target;
        public float At; // 방장 시계(Time.realtimeSinceStartup)
    }

    private readonly Dictionary<int, HoldStart> starts = new Dictionary<int, HoldStart>();

    public void Begin(int actor, int building, float at) => starts[actor] = new HoldStart { Target = building, At = at };

    // 같은 건물을 seconds(여유 포함) 이상 누르고 있었는지.
    public bool HeldLongEnough(int actor, int building, float now, float seconds) =>
        starts.TryGetValue(actor, out HoldStart started) && started.Target == building
        && EscapeAuthority.HeldLongEnough(started.At, now, seconds);

    public void Forget(int actor) => starts.Remove(actor);
}
