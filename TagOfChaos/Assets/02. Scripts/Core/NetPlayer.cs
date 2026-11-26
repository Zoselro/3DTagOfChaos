using System;
using System.Collections.Generic;
using TagOfChaos.Networking;

// Photon Player 자리(Request1009Plan.md §115 S7). 게임 코드가 쓰던 이름(ActorNumber·NickName·IsLocal·IsMasterClient·UserId)을 그대로 둬
// 바꾸는 범위를 줄인다. 번호 = 감싸는 층 번호(Photon은 ActorNumber 그대로, Steam은 slot 표). 같은 사람은 늘 같은 객체라 == 비교가 그대로 맞는다.
public sealed class NetPlayer : IEquatable<NetPlayer>
{
    private static readonly Dictionary<PlayerId, NetPlayer> cache = new Dictionary<PlayerId, NetPlayer>();
    private static readonly List<NetPlayer> all = new List<NetPlayer>();
    private static readonly List<NetPlayer> others = new List<NetPlayer>();
    private static readonly List<int> slots = new List<int>();
    private static readonly System.Collections.ObjectModel.ReadOnlyCollection<int> slotsView = slots.AsReadOnly();
    private static int builtFrame = -1;
    private static IReadOnlyList<PlayerId> builtFrom;

    public PlayerId Id { get; }

    private NetPlayer(PlayerId id) { Id = id; }

    private int lastSlot;
    // 나간 뒤에도(Steam 번호 표에서 빠진 뒤) 마지막으로 알던 번호를 돌려준다 — 퇴장 처리에서 번호가 필요하다
    public int ActorNumber { get { int s = Net.Session.ToSlot(Id); if (s > 0) lastSlot = s; return lastSlot; } }
    public string NickName => Net.Session.NicknameOf(Id);
    public bool IsLocal => Id == Net.Session.Local;
    public bool IsMasterClient => Id == Net.Session.Host;
    public string UserId => Net.Session.UserIdOf(Id); // 이 PC에 사람별 설정(음량)을 저장하는 열쇠(방이 바뀌어도 같은 값)

    public static NetPlayer Of(PlayerId id)
    {
        if (!id.IsValid) return null;
        if (!cache.TryGetValue(id, out NetPlayer p)) cache[id] = p = new NetPlayer(id);
        return p;
    }

    public static NetPlayer Find(int slot) => slot > 0 ? Of(Net.Session.FromSlot(slot)) : null;
    public static NetPlayer Local => Net.Session.InRoom || Net.Session.Local.IsValid ? Of(Net.Session.Local) : null;
    public static NetPlayer Host => Of(Net.Session.Host);
    public static int Count => Net.Session.InRoom ? Net.Session.Players.Count : 0;

    // 방 안 사람들(번호 순 — 예전 PhotonNetwork.PlayerList와 같은 순서). 한 프레임에 한 번만 다시 만든다(F-11).
    public static IReadOnlyList<NetPlayer> All { get { Rebuild(); return all; } }
    public static IReadOnlyList<NetPlayer> Others { get { Rebuild(); return others; } }
    // 번호 목록 — ICollection<int>·IReadOnlyList<int> 둘 다(예전 CurrentRoom.Players.Keys 자리, 규칙 함수가 그대로 받는다)
    public static System.Collections.ObjectModel.ReadOnlyCollection<int> Slots { get { Rebuild(); return slotsView; } }

    private static void Rebuild()
    {
        IReadOnlyList<PlayerId> players = Net.Session.InRoom ? Net.Session.Players : null;
        int frame = UnityEngine.Time.frameCount;
        if (frame == builtFrame && ReferenceEquals(players, builtFrom) && (players == null || players.Count == all.Count)) return;
        builtFrame = frame;
        builtFrom = players;
        all.Clear(); others.Clear(); slots.Clear();
        if (players == null) return;
        for (int i = 0; i < players.Count; i++)
        {
            NetPlayer p = Of(players[i]);
            if (p != null) all.Add(p);
        }
        all.Sort((a, b) => a.ActorNumber.CompareTo(b.ActorNumber));
        foreach (NetPlayer p in all)
        {
            slots.Add(p.ActorNumber);
            if (!p.IsLocal) others.Add(p);
        }
    }

    public bool Equals(NetPlayer other) => other is object && other.Id == Id;
    public override bool Equals(object obj) => obj is NetPlayer p && Equals(p);
    public override int GetHashCode() => Id.GetHashCode();
    public static bool operator ==(NetPlayer a, NetPlayer b) => ReferenceEquals(a, b) || (a is object && b is object && a.Id == b.Id);
    public static bool operator !=(NetPlayer a, NetPlayer b) => !(a == b);
    public override string ToString() => "#" + ActorNumber;

    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay()
    {
        cache.Clear();
        builtFrame = -1;
        builtFrom = null;
    }
}
