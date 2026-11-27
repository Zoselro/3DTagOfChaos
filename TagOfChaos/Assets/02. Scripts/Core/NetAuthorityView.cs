using System.Collections.Generic;
using TagOfChaos.Networking;

// 장부(AuthorityLedger)가 보는 실제 세상(Request1127 4부) — 감싸는 층(Net.Session·Net.State)만 쓴다. Photon·Steam·Local 어느 방식이든 같다.
public sealed class NetAuthorityView : IAuthorityView
{
    // 방 세대: AuthorityLifecycle이 방에 들어가거나 나갈 때마다 올린다(같은 방장 ID라도 다른 방이면 다른 임기)
    public static int RoomEpoch { get; private set; }

    public static void NextRoomEpoch() => RoomEpoch++;

    public bool InRoom => RoomState.IsInRoom();
    public bool IsHost => InRoom && Net.Session.IsHost;
    // 방장 = 자리 번호(한 방 안에서 겹치지 않고 다시 쓰지 않는다 — 64비트 ID는 감싸는 층 밖으로 나오지 않는다)
    public AuthorityTerm Term => new AuthorityTerm(RoomEpoch, InRoom ? (ulong)System.Math.Max(0, Net.Session.HostSlot()) : 0UL);

    // 방장 복제 저장소(Steam·Local)는 방장이 쓴 값이 방장 사본에 바로 들어간다 — 서버를 도는 Photon만 아니다
    public bool HostCopyIsAuthoritative => Net.State is ReplicatedState;

    public IEnumerable<KeyValuePair<string, object>> RoomSnapshot() => Net.State.RoomSnapshot();

    public IEnumerable<KeyValuePair<int, IEnumerable<KeyValuePair<string, object>>>> PlayerSnapshots()
    {
        foreach (PlayerId p in Net.Session.Players)
            yield return new KeyValuePair<int, IEnumerable<KeyValuePair<string, object>>>(Net.Session.ToSlot(p), Net.State.PlayerSnapshot(p));
    }
}
