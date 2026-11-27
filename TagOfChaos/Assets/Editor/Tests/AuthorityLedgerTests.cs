using System.Collections.Generic;
using NUnit.Framework;

// Request1127 4부: 방장 기댓값 장부 — 임기가 바뀌면 옛 기댓값을 쓰지 않는다(Steam·Local에서 다시 방장이 된 PC의 옛 괴물 목록).
public class AuthorityLedgerTests
{
    private const string Monsters = "MonsterKey";
    private const ulong Me = 76561198000000022UL;
    private const ulong Other = 76561198000000033UL;

    // 가짜 세상 — 값을 바꿔 가며 방장 교체·방 나감을 흉내 낸다
    private sealed class FakeView : IAuthorityView
    {
        public bool InRoomValue = true;
        public ulong Local = Me;
        public ulong Host = Me;
        public int Epoch = 1;
        public bool Replicated;
        public readonly Dictionary<string, object> Room = new Dictionary<string, object>();
        public readonly Dictionary<int, Dictionary<string, object>> Players = new Dictionary<int, Dictionary<string, object>>();

        public bool InRoom => InRoomValue;
        public bool IsHost => InRoomValue && Host == Local;
        public AuthorityTerm Term => new AuthorityTerm(Epoch, InRoomValue ? Host : 0UL);
        public bool HostCopyIsAuthoritative => Replicated;
        public IEnumerable<KeyValuePair<string, object>> RoomSnapshot() => Room;

        public IEnumerable<KeyValuePair<int, IEnumerable<KeyValuePair<string, object>>>> PlayerSnapshots()
        {
            foreach (KeyValuePair<int, Dictionary<string, object>> p in Players)
                yield return new KeyValuePair<int, IEnumerable<KeyValuePair<string, object>>>(p.Key, p.Value);
        }
    }

    private float now;
    private (AuthorityLedger ledger, FakeView view) Make(bool replicated = false)
    {
        now = 100f;
        var view = new FakeView { Replicated = replicated };
        var ledger = new AuthorityLedger(view, () => now, null, null);
        ledger.Rebase(view.Term, -1);
        return (ledger, view);
    }

    [Test]
    public void RegainedHost_DoesNotReadOldMonsterList()   // 2026-11-27 로그: Master switched to 2 … monsters - sent [2]
    {
        var (ledger, view) = Make();
        ledger.RecordRoom(Monsters, new[] { 2 });           // 내가 방장일 때 나를 술래로 확정
        view.Host = Other; ledger.Rebase(view.Term, 2);     // 방장이 3번(남)에게
        Assert.IsFalse(ledger.TryGetRoom(Monsters, out _), "not the host — no expected values");
        view.Room.Remove(Monsters);                         // 3번이 판을 끝내고 목록을 지움
        view.Host = Me; ledger.Rebase(view.Term, 3);        // 다시 나에게
        Assert.IsFalse(ledger.TryGetRoom(Monsters, out _), "the old [2] is gone; callers read the empty room copy");
    }

    [Test]
    public void RegainedHost_AdoptsCurrentState()
    {
        var (ledger, view) = Make();
        ledger.RecordRoom(Monsters, new[] { 2 });
        view.Host = Other; ledger.Rebase(view.Term, 2);
        view.Room[Monsters] = new[] { 4 };                  // 남이 방장일 때 바뀐 값
        view.Host = Me; ledger.Rebase(view.Term, 3);
        Assert.IsTrue(ledger.TryGetRoom(Monsters, out object v));
        CollectionAssert.AreEqual(new[] { 4 }, (int[])v, "adopts what the room holds now, not what I sent before");
    }

    [Test]
    public void SafetyNet_WithoutLifecycleEvent()          // 다른 컴포넌트가 알림보다 먼저 읽어도
    {
        var (ledger, view) = Make();
        ledger.RecordRoom(Monsters, new[] { 2 });
        view.Host = Other;                                  // Rebase를 부르지 않는다
        Assert.IsFalse(ledger.TryGetRoom(Monsters, out _));
        view.Host = Me;
        Assert.IsFalse(ledger.TryGetRoom(Monsters, out _), "term changed twice — still no stale value");
        Assert.GreaterOrEqual(ledger.Rebases, 3);
    }

    [Test]
    public void NewRoom_SameHostId_ForgetsPreviousRoom()
    {
        var (ledger, view) = Make();
        ledger.RecordRoom(Monsters, new[] { 2 });
        view.InRoomValue = false; ledger.Clear(); view.Epoch++;   // 방을 나감
        view.InRoomValue = true; view.Epoch++;                      // 새 방을 만들어 다시 방장(같은 ID)
        Assert.IsFalse(ledger.TryGetRoom(Monsters, out _), "a new room starts without the previous room's values");
    }

    [Test]
    public void SameTerm_KeepsWhatTheHostSent()             // 서버 응답 전 이어서 계산(F-03·F-04) — 예전 동작 유지
    {
        var (ledger, _) = Make();
        ledger.RecordRoom(Monsters, new[] { 4 });
        ledger.RecordRoom(Monsters, new[] { 4, 6 });
        Assert.IsTrue(ledger.TryGetRoom(Monsters, out object v));
        CollectionAssert.AreEqual(new[] { 4, 6 }, (int[])v);
        ledger.RecordPlayer(3, "Hit", 1);
        Assert.AreEqual(1, ledger.ExpectedPlayer(3, "Hit"));
    }

    [Test]
    public void ReplicatedStore_NeverServesExpectedValues() // Steam·Local: 방장 사본이 곧 정답
    {
        var (ledger, _) = Make(replicated: true);
        ledger.RecordRoom(Monsters, new[] { 2 });
        Assert.IsFalse(ledger.TryGetRoom(Monsters, out _));
        Assert.IsNull(ledger.ExpectedRoom(Monsters));
    }

    [Test]
    public void Grace_OnlyRightAfterBecomingHost()
    {
        var (ledger, view) = Make();
        Assert.IsTrue(ledger.InGrace);
        now += AuthorityLedger.GraceSeconds + 0.01f;
        Assert.IsFalse(ledger.InGrace);
        view.Host = Other; ledger.Rebase(view.Term, 2);
        Assert.IsFalse(ledger.InGrace, "no grace when I am not the host");
        Assert.AreEqual(2, ledger.PreviousMaster);
    }

    [Test]
    public void KeyFilter_OnlyMasterKeysAreAdopted()
    {
        now = 0f;
        var view = new FakeView();
        view.Room["master"] = 1;
        view.Room["self"] = 2;
        var ledger = new AuthorityLedger(view, () => now, k => k == "master", null);
        ledger.Rebase(view.Term, -1);
        Assert.IsTrue(ledger.TryGetRoom("master", out _));
        Assert.IsFalse(ledger.TryGetRoom("self", out _));
    }
}
