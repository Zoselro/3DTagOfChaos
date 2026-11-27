using System;
using System.Collections.Generic;

// 방장 임기 표지(Request1127 4부): 방 세대(방에 들어가기·나가기마다 증가) + 방장 ID. 다르면 다른 임기 — 그 임기에 쓴 기댓값은 쓰지 않는다.
// 같은 사람이 방을 나갔다가 새 방의 방장이 되어도 세대가 달라 구분된다.
public readonly struct AuthorityTerm : IEquatable<AuthorityTerm>
{
    public readonly int RoomEpoch;
    public readonly ulong Host;

    public AuthorityTerm(int roomEpoch, ulong host)
    {
        RoomEpoch = roomEpoch;
        Host = host;
    }

    public bool Equals(AuthorityTerm other) => RoomEpoch == other.RoomEpoch && Host == other.Host;
    public override bool Equals(object obj) => obj is AuthorityTerm t && Equals(t);
    public override int GetHashCode() => (RoomEpoch * 397) ^ Host.GetHashCode();
    public override string ToString() => RoomEpoch + "/" + (Host % 10000);
}

// 장부가 보는 세상(추상화) — 실제는 감싸는 층(NetAuthorityView), 시험은 가짜. Photon·Steam·Local의 차이는 이 아래로 숨는다.
public interface IAuthorityView
{
    bool InRoom { get; }
    bool IsHost { get; }
    AuthorityTerm Term { get; }

    // 방장이 쓴 값이 방장 자신의 사본에 즉시 들어가는가(방장 복제 저장소 — Steam·Local). 그렇다면 '아직 서버가 돌려주지 않은 값'이
    // 없으므로 기댓값을 읽을 필요가 없다. Photon은 서버를 돌아 늦게 들어오므로 거짓.
    bool HostCopyIsAuthoritative { get; }

    IEnumerable<KeyValuePair<string, object>> RoomSnapshot();
    IEnumerable<KeyValuePair<int, IEnumerable<KeyValuePair<string, object>>>> PlayerSnapshots();
}

// 방장이 쓴 값의 장부(캡슐화, Request1127 4부 — 예전 AuthorityProps의 정적 사전들). 기댓값은 그것을 쓴 임기에서만 유효하다:
// 임기가 바뀌면(방장 교체·방 나감·새 방) 방장이면 지금 상태로 새로 받고(Rebase), 아니면 비운다. 알림이 늦거나 순서가 바뀌어도
// 읽기·쓰기 전에 EnsureTerm이 먼저 맞춘다 — 예전에는 이 수명 관리가 Photon 콜백(RoomPropertyGuard)에만 있어 Steam·Local에서
// 다시 방장이 된 PC가 옛 괴물 목록(`sent [2]`)으로 가마솥 지원을 거절했다.
public sealed class AuthorityLedger
{
    public const float GraceSeconds = 1.5f; // 방장이 된 직후: 이전 방장이 보낸 변경이 늦게 도착하므로 받아들인다(Photon 감시)

    private readonly IAuthorityView view;
    private readonly Func<float> clock;
    private readonly Dictionary<string, object> room = new Dictionary<string, object>();
    private readonly Dictionary<string, object> players = new Dictionary<string, object>();
    private readonly Func<string, bool> isRoomKey;
    private readonly Func<string, bool> isPlayerKey;
    private AuthorityTerm term;
    private bool hasTerm;
    private float graceUntil = -1f;

    public AuthorityLedger(IAuthorityView view, Func<float> clock, Func<string, bool> isRoomKey, Func<string, bool> isPlayerKey)
    {
        this.view = view ?? throw new ArgumentNullException(nameof(view));
        this.clock = clock ?? throw new ArgumentNullException(nameof(clock));
        this.isRoomKey = isRoomKey ?? (_ => true);
        this.isPlayerKey = isPlayerKey ?? (_ => true);
    }

    public int PreviousMaster { get; private set; } = -1;
    public int Rebases { get; private set; }                    // 시험·로그용
    public bool InGrace => clock() < graceUntil;
    public AuthorityTerm Term => term;

    // 기댓값을 읽어도 되는가: 방장이고, 방장 사본이 서버 응답을 기다리는 방식(Photon)일 때만
    private bool Serves => view.InRoom && view.IsHost && !view.HostCopyIsAuthoritative;

    // 임기가 바뀌었으면 맞춘다(알림보다 먼저 읽힌 경우의 안전망 — 이전 방장 번호는 알림 쪽이 정확하다).
    public void EnsureTerm()
    {
        AuthorityTerm now = view.Term;
        if (hasTerm && now.Equals(term)) return;
        Rebase(now, -1);
    }

    // 새 임기로: 비우고, 방장이면 지금 상태를 기댓값으로 받는다(감시가 남의 변경과 비교할 기준).
    public void Rebase(AuthorityTerm now, int previousMaster)
    {
        room.Clear();
        players.Clear();
        term = now;
        hasTerm = true;
        Rebases++;
        PreviousMaster = previousMaster;
        if (!view.InRoom || !view.IsHost)
        {
            graceUntil = -1f;
            return;
        }
        graceUntil = clock() + GraceSeconds;
        foreach (KeyValuePair<string, object> e in view.RoomSnapshot())
            if (isRoomKey(e.Key)) room[e.Key] = e.Value;
        foreach (KeyValuePair<int, IEnumerable<KeyValuePair<string, object>>> p in view.PlayerSnapshots())
            foreach (KeyValuePair<string, object> e in p.Value)
                if (isPlayerKey(e.Key)) players[Key(p.Key, e.Key)] = e.Value;
    }

    // ---------------- 기록(방장이 쓴 값 · 유예 중 받아들인 값) ----------------
    public void RecordRoom(string key, object value)
    {
        EnsureTerm();
        room[key] = value;
    }

    public void RecordPlayer(int slot, string key, object value)
    {
        EnsureTerm();
        players[Key(slot, key)] = value;
    }

    // ---------------- 읽기 ----------------
    // 방장이 '이번 임기에' 마지막으로 보낸 값(서버 응답 전 이어서 계산하는 데 쓴다 — F-03·F-04). 방장이 아니거나 방장 사본이 곧 정답인
    // 방식이면 false — 부르는 쪽은 방 상태 사본을 읽는다.
    public bool TryGetRoom(string key, out object value)
    {
        EnsureTerm();
        value = null;
        return Serves && room.TryGetValue(key, out value);
    }

    public bool TryGetPlayer(int slot, string key, out object value)
    {
        EnsureTerm();
        value = null;
        return Serves && players.TryGetValue(Key(slot, key), out value);
    }

    // 감시(RoomPropertyGuard, Photon)가 비교할 기준 — 없으면 null
    public object ExpectedRoom(string key) => TryGetRoom(key, out object v) ? v : null;
    public object ExpectedPlayer(int slot, string key) => TryGetPlayer(slot, key, out object v) ? v : null;

    public void Clear()
    {
        room.Clear();
        players.Clear();
        hasTerm = false;
        graceUntil = -1f;
        PreviousMaster = -1;
    }

    private static string Key(int slot, string key) => slot + "|" + key;
}
