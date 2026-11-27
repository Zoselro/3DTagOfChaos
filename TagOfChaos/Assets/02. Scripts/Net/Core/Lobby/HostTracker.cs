namespace TagOfChaos.Networking
{
    // 확정된 방장(Request1127 R1). 로비 사본의 주인이 멤버 목록에 있을 때만 믿는다 — 모르는 값(0)이나 목록 밖의 주인
    // (덜 온 사본에서 '주인 = 나'로 보이던 경우 포함)은 무시하고 이전 값을 유지한다.
    public sealed class HostTracker
    {
        public ulong Confirmed { get; private set; }

        // 확정된 방장이 바뀌었으면 true와 이전 값을 준다.
        public bool Update(in LobbyView view, out ulong previous)
        {
            previous = Confirmed;
            ulong owner = view.Owner;
            if (owner == 0 || owner == Confirmed || !view.Has(owner)) return false;
            // 넘겨받기(이전 방장이 아직 멤버인 채 SetLobbyOwner)도 정상이므로 '주인 = 나'를 따로 막지 않는다 — 들어가는 순간의 덜 온 사본은 JoinGate가 막는다
            Confirmed = owner;
            return true;
        }

        // 방을 만든 사람은 주인이다(사본을 기다릴 필요 없음)
        public void Assume(ulong owner) => Confirmed = owner;

        public void Reset() => Confirmed = 0;
    }
}
