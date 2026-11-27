namespace TagOfChaos.Networking
{
    public enum JoinVerdict : byte { Waiting, Ready, Failed }

    // 참가 확정 조건(Request1127 R1·R3). 로비에 들어간 직후의 사본은 덜 와 있을 수 있으므로 아래가 모두 맞을 때까지 '방에 들어왔다'고 하지 않는다.
    //  ① 주인을 안다 ② 주인이 내가 아니다 ③ 주인과 내가 모두 멤버다 ④ 방장이 쓴 자리표에 내 번호가 있다.
    // ④가 가장 확실한 증거다 — 방장이 나를 보고 표를 썼고 그 글이 내 사본까지 왔다. 제한 시간 안에 맞지 않으면 실패.
    public sealed class JoinGate
    {
        public const double TimeoutSeconds = 10.0;

        private double deadline;

        public bool Active { get; private set; }
        public string LastMissing { get; private set; } // 진단: 무엇을 기다리는지(맞으면 null)

        public void Begin(double now)
        {
            Active = true;
            deadline = now + TimeoutSeconds;
            LastMissing = null;
        }

        public void Cancel() => Active = false;

        public JoinVerdict Evaluate(in LobbyView view, int localSlot, double now)
        {
            if (!Active) return JoinVerdict.Ready;
            LastMissing = Missing(view, localSlot);
            if (LastMissing == null)
            {
                Active = false;
                return JoinVerdict.Ready;
            }
            if (now >= deadline)
            {
                Active = false;
                return JoinVerdict.Failed;
            }
            return JoinVerdict.Waiting;
        }

        public static string Missing(in LobbyView view, int localSlot)
        {
            if (view.Owner == 0) return "owner unknown";
            if (view.Owner == view.Local) return "owner is me (stale lobby copy)";
            if (!view.Has(view.Owner)) return "owner not in members";
            if (!view.Has(view.Local)) return "me not in members";
            if (localSlot <= 0) return "no slot from the host yet";
            return null;
        }
    }
}
