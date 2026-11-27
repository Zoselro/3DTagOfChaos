using System;
using System.Collections.Generic;

namespace TagOfChaos.Networking
{
    public enum LobbyPhase : byte { None, Creating, Joining, Confirming, InRoom }

    // 서버 없는 로비 한 곳의 멤버십(Request1127 K2). 로비 번호·단계·기대하던 입장·자리표·확정 방장을 혼자 가진다(캡슐화).
    //  - 요청하지 않은 입장은 곧바로 나간다(R5 — 나간 뒤 다시 멤버가 되어 목록에 1명이 남던 유령).
    //  - 참가자는 JoinGate가 맞을 때까지 방 밖(Confirming)이다(R1 — 덜 온 사본으로 '혼자·방장'이라 판단하던 문제).
    //  - 들어옴·나감 알림은 멤버 목록을 비교해서 낸다: 들어옴 = 멤버이고 자리 번호가 있음, 나감 = 알렸던 사람이 목록에서 빠짐.
    //    나감 알림은 그 사람의 번호를 지우기 전에 낸다(받는 쪽이 아직 ToSlot을 쓸 수 있게).
    // Steam을 모르므로(ILobbyApi) EditMode 시험에서 가짜로 돌린다.
    public sealed class LobbyMembership
    {
        public const double LateSlotSeconds = 5.0; // 손님: 방장이 번호를 이만큼 안 주면 번호 없이라도 들어옴을 알린다

        private readonly ILobbyApi api;
        private readonly List<ulong> members = new List<ulong>();
        private readonly HashSet<ulong> announced = new HashSet<ulong>();          // 들어옴을 알린 사람(나 제외)
        private readonly Dictionary<ulong, double> seenAt = new Dictionary<ulong, double>(); // 번호를 기다리는 사람
        private readonly List<ulong> scratch = new List<ulong>();
        private readonly SlotTable slots = new SlotTable();
        private readonly HostTracker host = new HostTracker();
        private readonly JoinGate gate = new JoinGate();
        private readonly LobbyHeartbeat heartbeat = new LobbyHeartbeat();
        private ulong lobby;
        private ulong expected;
        private bool created;

        public event Action Ready;                     // 입장 확정
        public event Action<string> Failed;            // 확정 실패(이유)
        public event Action<ulong> MemberJoined;
        public event Action<ulong> MemberLeft;
        public event Action<ulong, ulong> HostChanged; // (이전, 새)

        public LobbyMembership(ILobbyApi api) => this.api = api ?? throw new ArgumentNullException(nameof(api));

        public LobbyPhase Phase { get; private set; }
        public ulong Lobby => lobby;
        public bool WasCreated => created;
        public ulong Host => host.Confirmed;
        public bool InRoom => Phase == LobbyPhase.InRoom;
        public bool InLobby => Phase == LobbyPhase.InRoom || Phase == LobbyPhase.Confirming;
        public bool IsHost => InRoom && host.Confirmed != 0 && host.Confirmed == api.Local;
        public IReadOnlyList<ulong> Members => members;
        public int MembersVersion { get; private set; } // 멤버 목록이 바뀔 때마다 1씩(받는 쪽이 사본을 다시 만들지 판단)
        public SlotTable Slots => slots;
        public string WaitingFor => gate.Active ? gate.LastMissing : null;

        // 방 안이면 그 로비 멤버가 보낸 것만 받는다
        public bool AcceptsFrom(ulong sender) => InLobby && Contains(sender);

        // ---------------- 요청 ----------------
        public void ExpectCreate()
        {
            Abandon();
            Phase = LobbyPhase.Creating;
            LobbyTrace.Note("Create requested");
        }

        public void ExpectJoin(ulong id)
        {
            Abandon();
            expected = id;
            Phase = LobbyPhase.Joining;
            LobbyTrace.Note("Join requested " + LobbyTrace.Short(id));
        }

        // 만들기·들어가기 요청이 실패했다(아직 로비 안이 아님)
        public void CancelRequest()
        {
            if (Phase != LobbyPhase.Creating && Phase != LobbyPhase.Joining) return;
            expected = 0;
            Phase = LobbyPhase.None;
        }

        // 로비 만들기 결과가 왔다. 그 사이 취소했으면 바로 나간다(R5). 입장 알림이 먼저 왔어도 받아들인다.
        public bool AcceptCreated(ulong id)
        {
            if (Phase == LobbyPhase.Creating || (created && lobby == id)) return true;
            LobbyTrace.Note("Created lobby " + LobbyTrace.Short(id) + " arrived in phase " + Phase + " — leaving it");
            api.Leave(id);
            return false;
        }

        // 로비에 들어갔다(성공). 요청하지 않은 입장이면 곧바로 나간다.
        public void OnEntered(ulong id, double now)
        {
            if (InLobby && id == lobby) return; // 같은 알림이 두 번
            bool asCreator = Phase == LobbyPhase.Creating;
            bool asJoiner = Phase == LobbyPhase.Joining && id == expected;
            if (!asCreator && !asJoiner)
            {
                LobbyTrace.Note("Unexpected lobby entry " + LobbyTrace.Short(id) + " in phase " + Phase + " — leaving it");
                api.Leave(id);
                return;
            }
            ClearRoom();
            lobby = id;
            expected = 0;
            created = asCreator;
            if (asCreator)
            {
                host.Assume(api.Local); // 만든 사람 = 주인(사본을 기다리지 않는다)
                Phase = LobbyPhase.InRoom;
                api.ReadMembers(lobby, members);
                MembersVersion++;
                api.SetData(lobby, LobbyKeys.Owner, api.Local.ToString(System.Globalization.CultureInfo.InvariantCulture));
                LobbyTrace.Note("Entered own lobby", View());
                SyncSlots(View(), now);
                Ready?.Invoke();
                return;
            }
            Phase = LobbyPhase.Confirming;
            api.RequestData(lobby);   // 사본을 서버에서 다시 받는다(R1)
            gate.Begin(now);
            LobbyTrace.Note("Entered lobby — confirming", View());
            Refresh(now);
        }

        // ---------------- 갱신(콜백과 Tick에서) ----------------
        public void Refresh(double now)
        {
            if (!InLobby) return;
            ReadMembers();
            LobbyView view = View();

            if (Phase == LobbyPhase.Confirming)
            {
                slots.Load(view.SlotsText);
                JoinVerdict verdict = gate.Evaluate(view, slots.SlotOf(api.Local), now);
                if (verdict == JoinVerdict.Waiting) return;
                if (verdict == JoinVerdict.Failed)
                {
                    string reason = gate.LastMissing;
                    LobbyTrace.Note("Join not confirmed in " + JoinGate.TimeoutSeconds + " s (" + reason + ")", view);
                    Leave();
                    Failed?.Invoke(reason);
                    return;
                }
                host.Update(view, out _);
                Phase = LobbyPhase.InRoom;
                for (int i = 0; i < members.Count; i++)
                    if (members[i] != api.Local) announced.Add(members[i]); // 이미 있던 사람은 들어옴 알림을 내지 않는다(Photon과 같다)
                LobbyTrace.Note("Join confirmed", view);
                Ready?.Invoke();
                return;
            }

            DetectLeft(view);
            if (!InRoom) return; // 알림을 받은 쪽이 방을 나갔을 수 있다
            UpdateHost(view, now);
            if (!InRoom) return;
            SyncSlots(view, now);
            DetectJoined(now);
        }

        // 나가기(이벤트 없음 — 부른 쪽이 알린다). 프로그램을 끌 때도 쓴다.
        public void Leave()
        {
            if (lobby != 0)
            {
                api.Leave(lobby);
                LobbyTrace.Note("Left " + LobbyTrace.Short(lobby));
            }
            lobby = 0;
            expected = 0;
            created = false;
            Phase = LobbyPhase.None;
            gate.Cancel();
            ClearRoom();
        }

        // ---------------- 내부 ----------------
        private void Abandon()
        {
            if (InLobby) Leave(); // 다른 로비 안에서 새 요청 — 먼저 나간다
            expected = 0;
            created = false;
        }

        private LobbyView View() =>
            new LobbyView(lobby, api.Local, api.OwnerOf(lobby), members, api.GetData(lobby, LobbyKeys.Slots));

        private void ReadMembers()
        {
            scratch.Clear();
            scratch.AddRange(members);
            api.ReadMembers(lobby, members);
            if (!SameSet(scratch, members)) MembersVersion++;
        }

        private void DetectLeft(in LobbyView view)
        {
            scratch.Clear();
            foreach (ulong id in announced)
                if (!view.Has(id)) scratch.Add(id);
            for (int i = 0; i < scratch.Count; i++)
            {
                ulong id = scratch[i];
                announced.Remove(id);
                LobbyTrace.Note("Member left " + LobbyTrace.Short(id));
                MemberLeft?.Invoke(id);          // 번호는 아직 남아 있다
                if (!InRoom) return;
                if (IsHost && slots.Forget(id)) api.SetData(lobby, LobbyKeys.Slots, slots.Text);
            }
            scratch.Clear();
            foreach (ulong id in seenAt.Keys)
                if (!view.Has(id)) scratch.Add(id);
            for (int i = 0; i < scratch.Count; i++) seenAt.Remove(scratch[i]);
        }

        private void UpdateHost(in LobbyView view, double now)
        {
            if (!host.Update(view, out ulong previous)) return;
            LobbyTrace.Note("Host changed " + LobbyTrace.Short(previous) + " -> " + LobbyTrace.Short(host.Confirmed), view);
            if (IsHost)
            {
                // 넘겨받았다: 손님일 때 읽은 표를 이어 쓰고(다음 번호 유지) 그 사이 나간 사람을 지운다
                bool changed = slots.Prune(view, announced) | slots.Assign(view);
                if (changed) api.SetData(lobby, LobbyKeys.Slots, slots.Text);
                api.SetData(lobby, LobbyKeys.Owner, api.Local.ToString(System.Globalization.CultureInfo.InvariantCulture));
                heartbeat.Reset();
            }
            HostChanged?.Invoke(previous, host.Confirmed);
        }

        private void SyncSlots(in LobbyView view, double now)
        {
            if (IsHost)
            {
                if (slots.Assign(view)) api.SetData(lobby, LobbyKeys.Slots, slots.Text);
                long unix = LobbyHeartbeat.UnixNow;
                if (heartbeat.Due(unix)) api.SetData(lobby, LobbyKeys.Heartbeat, LobbyHeartbeat.Format(unix)); // 방장이 살아 있다(R6)
                return;
            }
            slots.Load(view.SlotsText);
        }

        private void DetectJoined(double now)
        {
            ulong me = api.Local;
            for (int i = 0; i < members.Count; i++)
            {
                ulong id = members[i];
                if (id == me || announced.Contains(id)) continue;
                if (slots.SlotOf(id) <= 0)
                {
                    if (!seenAt.TryGetValue(id, out double since)) { seenAt[id] = now; continue; }
                    if (now - since < LateSlotSeconds) continue;
                    LobbyTrace.Note("Member " + LobbyTrace.Short(id) + " has no slot after " + LateSlotSeconds + " s — announcing anyway");
                }
                seenAt.Remove(id);
                announced.Add(id);
                LobbyTrace.Note("Member joined " + LobbyTrace.Short(id) + " slot " + slots.SlotOf(id));
                MemberJoined?.Invoke(id);
                if (!InRoom) return;
            }
        }

        private void ClearRoom()
        {
            members.Clear();
            MembersVersion++;
            announced.Clear();
            seenAt.Clear();
            slots.Clear();
            host.Reset();
            heartbeat.Reset();
        }

        private bool Contains(ulong id)
        {
            for (int i = 0; i < members.Count; i++)
                if (members[i] == id) return true;
            return false;
        }

        private static bool SameSet(List<ulong> a, List<ulong> b)
        {
            if (a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++)
                if (!b.Contains(a[i])) return false;
            return true;
        }
    }
}
