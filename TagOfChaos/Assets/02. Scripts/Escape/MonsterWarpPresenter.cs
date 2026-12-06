using System.Collections.Generic;
// using Photon.Pun; // §115 S7
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TagOfChaos.Networking;

// §90 T2 술래 순간이동 — 모든 화면. EscapeManager.Start가 붙인다.
// 본인(술래): T = 화면 가운데 지도(§106 — 구워 둔 맵 그림 위에 재료 건물의 재료 그림·이름·번호·넣었으면 ✓, 내 위치 화살표; 그리기는 MonsterWarpMapView),
// 1~4 또는 마우스 클릭으로 고름(재료를 넣은 건물도 고를 수 있다 — §106 Q9), T/Esc = 닫기 → EscapeOp.MonsterWarp.
// 모든 화면(State.Warps 시각, Request1206 — MonsterWarpRules 시간표): 술래 앞에 출발 문(씬 벽장 복제)이 솟고 열림(DoorOpen) → 술래가 걸어 들어감
// → GoneAt에 연기·몸 숨김, 출발 문 닫히고 내려감 → 벽장 안 2초 노크(MonsterWarpKnock) → 0.5초에 열리며 걸어 나옴 → 3초 뒤 닫힘.
// 본인: At부터 3.8초 못 움직이고, 걸어 들어감·나옴은 WarpHold로 몸을 옮긴다(다른 화면은 위치 동기화로 본다). 사라질 때 잠깐 어두워진다.
public class MonsterWarpPresenter : MonoBehaviour
{
    public static float ReadyAt { get; private set; }
    public static bool MapOpen { get; private set; }
    // Request1206 Q13 본인 순간이동 연출 중(고른 때부터 연출 끝까지, Time.time 기준) — 스킬 칸 "사용 중"·T 거절음만
    private static float busyUntil;
    public static bool Busy => Time.time < busyUntil;
    // 본인 술래가 지금 연출로 걷는 중(MonsterWarpRules.WalkingAt) — 걷는 애니메이션 허용용
    public static bool LocalWalking { get; private set; }

    // PR #5 리뷰 1 방장 확인을 기다리는 내 요청(거절되면 ReadyAt·busyUntil을 요청 전 값으로 되돌린다)
    private bool pending;
    private float pendingTime;
    private double pendingClock;
    private float pendingPrevReadyAt;
    private float pendingPrevBusyUntil;

    private EscapeManager manager;
    private readonly HashSet<(int, double)> started = new HashSet<(int, double)>();   // (actor, At) — 출발 문 소리를 한 번만
    private readonly HashSet<(int, double)> gone = new HashSet<(int, double)>();      // 사라짐(연기·벽장으로 옮김)을 한 번만
    private readonly Dictionary<(int, double), int> knocked = new Dictionary<(int, double), int>();   // 이미 낸 노크 수
    private readonly HashSet<int> keep = new HashSet<int>();
    private readonly List<int> release = new List<int>();
    private readonly Dictionary<int, Renderer[]> hidden = new Dictionary<int, Renderer[]>();
    private readonly HashSet<MonsterController> holding = new HashSet<MonsterController>();   // §92-5 이번 프레임 뚜껑 아래에 붙잡은 본인 술래
    private MonsterWarpMapView view;
    private readonly List<WarpBuildingInfo> buildingInfos = new List<WarpBuildingInfo>();

    // Request1206 출발 문: 씬 벽장 하나를 복제해 쓰고 돌려받는다(술래마다 하나, 재사용).
    private sealed class DepartDoor
    {
        public MonsterCloset Closet;
        public Transform Root;
        public float Height;
        public Vector3 Start, Spot, Forward;
        public Quaternion Facing;
    }
    private readonly Dictionary<(int, double), DepartDoor> departs = new Dictionary<(int, double), DepartDoor>();
    private readonly Stack<DepartDoor> doorPool = new Stack<DepartDoor>();
    private readonly List<(int, double)> doorDone = new List<(int, double)>();
    private readonly HashSet<(int, double)> doorLive = new HashSet<(int, double)>();
    private readonly RaycastHit[] probeHits = new RaycastHit[8];
    private bool fading;
    private static Material smokeMaterial;

    public void Init(EscapeManager owner) { manager = owner; }

    private void OnDestroy()
    {
        SetMap(false);
        PlayerInput.WarpMapOpen = false;
        if (view != null) view.Destroy();
        if (fading) CutsceneFade.Set(0f);
        LocalWalking = false;
        busyUntil = 0f;
        pending = false;
        foreach (DepartDoor d in departs.Values) if (d.Root != null) Destroy(d.Root.gameObject);
        foreach (DepartDoor d in doorPool) if (d.Root != null) Destroy(d.Root.gameObject);
    }

    private void Update()
    {
        UpdateInput();
        UpdateWarps();
        UpdatePending();
    }

    private void UpdatePending()
    {
        if (!pending) return;
        IEscapeStateView s = manager != null ? manager.State : null;
        bool accepted = MonsterWarpRules.Accepted(s, Net.Session.LocalSlot(), pendingClock);
        if (accepted) { pending = false; return; }
        if (!MonsterWarpRules.ShouldRollBack(pending, accepted, Time.time, pendingTime)) return;
        ReadyAt = pendingPrevReadyAt;
        busyUntil = pendingPrevBusyUntil;
        pending = false;
    }

    // ---------------- 본인 입력·지도 ----------------

    private static MonsterController LocalMonster()
    {
        if (!RoomState.IsLocalMonster()) return null;
        foreach (IGameCharacter c in CharacterRegistry.All)
            if (c is MonsterController m && c.View != null && c.View.IsMine) return m;
        return null;
    }

    private bool CanUse(MonsterController m) =>
        m != null && EscapeManager.ActionsAllowed && MonsterElevator.PhaseAllows(GamePhaseState.Current) && m.CanInteract && manager.State != null
        && NetPlayer.Local != null && manager.State.WarpIndex(Net.Session.LocalSlot()) < 0
        && !MonsterEffectRules.IsSealed(manager.State, Net.Session.LocalSlot(), Net.Clock.Time);   // Request1202 P1 #9 껌 적중 봉인 중

    private void UpdateInput()
    {
        MonsterController m = LocalMonster();
        if (MapOpen && (!CanUse(m) || Input.GetKeyDown(KeyCode.Escape))) { SetMap(false); return; }
        if (PlayerInput.MonsterWarpPressed)
        {
            if (MapOpen) { SetMap(false); return; }
            if (m == null) return;
            if (!CanUse(m) || Time.time < ReadyAt) { UiSoundCues.Error(); if (!Busy && Time.time < ReadyAt) EscapeHud.Toast(string.Format(EscapeTextsSO.Current.warpCooldown, Mathf.CeilToInt(ReadyAt - Time.time))); return; }
            SetMap(true);
        }
        if (!MapOpen) return;
        RefreshMap(m);
        int pick = PlayerInput.WarpPickPressed();
        if (pick < 0 && Input.GetMouseButtonDown(0) && view != null) pick = view.MarkerUnderMouse(Input.mousePosition);
        if (pick >= 0) Pick(pick);
    }

    // 고르기(시험에서도 부른다). 보냈으면 true.
    public bool Pick(int building)
    {
        if (pending) { UiSoundCues.Error(); return false; }   // PR #5 리뷰 Low: 확인을 기다리는 동안 다시 보내지 않는다(되돌릴 값 보존)
        if (!MonsterWarpRules.CanPick(manager.State, building)) { UiSoundCues.Error(); return false; }
        pending = true;
        pendingTime = Time.time;
        pendingClock = Net.Clock.Time;
        pendingPrevReadyAt = ReadyAt;
        pendingPrevBusyUntil = busyUntil;
        // ReadyAt = Time.time + MonsterModifiers.Cooldown(MonsterWarpRules.Cooldown);   // §99.5
        ReadyAt = Time.time + MonsterWarpRules.ReadyDelayFromRequest(MonsterModifiers.Cooldown(MonsterWarpRules.Cooldown));   // Request1206 Q12 연출 끝부터(상태가 오면 UpdateWarps가 At 기준으로 맞춘다)
        busyUntil = Time.time + MonsterWarpRules.BusyFromRequest;
        manager.Request(EscapeOp.MonsterWarp, building, 0, Vector3.zero);
        SetMap(false);
        GameAudio.Play(SoundId.UiConfirm);
        return true;
    }

    private void SetMap(bool open)
    {
        if (open && view == null) view = new MonsterWarpMapView(transform, SceneManager.GetActiveScene().name, EscapeState.BuildingCount);
        MapOpen = open;
        PlayerInput.WarpMapOpen = open;
        if (view != null) view.SetVisible(open);
    }

    // 지도에 그릴 값만 모아 뷰에 넘긴다(뷰는 EscapeState를 모른다).
    private void RefreshMap(MonsterController me)
    {
        IEscapeStateView s = manager.State;
        if (view == null || s == null) return;
        buildingInfos.Clear();
        for (int i = 0; i < EscapeState.BuildingCount; i++)
        {
            bool active = i < s.Buildings.Count && s.Buildings[i].Active;
            ItemSO material = active && manager.Catalog != null ? manager.Catalog.Find(s.Buildings[i].MaterialId) : null;
            buildingInfos.Add(new WarpBuildingInfo(manager.BuildingRepairPoint(i), active, material, active && s.Buildings[i].Repaired));
        }
        view.Refresh(buildingInfos, me != null ? me.transform.position : (Vector3?)null, me != null ? me.transform.eulerAngles.y : 0f);
    }

    // 시험(§106 W5): 지도가 열렸을 때의 뷰
    public MonsterWarpMapView View => view;

    // ---------------- 모든 화면: 사라짐·덜컹·열림 ----------------

    private void UpdateWarps()
    {
        IEscapeStateView s = manager != null ? manager.State : null;
        double now = Net.Clock.Time;
        keep.Clear();
        holding.Clear();
        doorLive.Clear();
        float fade = 0f;
        bool walking = false;
        if (s != null)
            for (int wIndex = 0; wIndex < s.Warps.Count; wIndex++)
            {
                EscapeState.Warp w = s.Warps[wIndex];
                MonsterWarpRules.Phase phase = MonsterWarpRules.PhaseAt(w, now);
                if (phase == MonsterWarpRules.Phase.Before) continue;
                if (phase == MonsterWarpRules.Phase.Done)
                {
                    // PR #5 리뷰 4 연출이 끝나고 쿨타임 동안만 남은 항목: 몸·걷기·어둡게·노크는 다시 켜지 않는다(늦게 들어온 화면 포함).
                    // 도착 문은 닫히는 동안만 계속 닫고(덜컹 없음), 본인 쿨타임만 맞춘다.
                    if (w.Actor == Net.Session.LocalSlot())
                        ReadyAt = Time.time + (float)(MonsterWarpRules.ReadyClock(w, MonsterModifiers.Cooldown(MonsterWarpRules.Cooldown)) - now);
                    if (MonsterWarpRules.ArrivingAt(w, now))
                    {
                        MonsterCloset closing = MonsterCloset.For(manager.BuildingTransform(w.Building));
                        if (closing != null) closing.Pose(MonsterWarpRules.DoorOpen(w, now), 0f, (float)now);
                    }
                    continue;
                }
                MonsterCloset closet = MonsterCloset.For(manager.BuildingTransform(w.Building));
                var key = (w.Actor, w.At);
                IGameCharacter c = CharacterRegistry.FindByOwner(w.Actor);
                bool mine = c is MonsterController && c.View != null && c.View.IsMine;
                bool hatch = closet != null && closet.Type == MonsterCloset.Kind.Hatch;
                DepartDoor door = UpdateDepartDoor(key, w, c, now);   // Request1206 출발 문
                if (c != null && now >= MonsterWarpRules.DoorOpenAt(w) && now < MonsterWarpRules.WalkInAt(w) && started.Add(key))
                    GameAudio.PlayAt(SoundId.DoorOpen, door != null ? door.Spot : c.gameObject.transform.position);   // 출발 문이 열릴 때(늦게 들어온 화면은 그 단계일 때만)
                if (phase >= MonsterWarpRules.Phase.Rattle && gone.Add(key))
                {
                    if (c != null && phase < MonsterWarpRules.Phase.Opening) DepartFx(door != null ? door.Spot : c.gameObject.transform.position);
                    if (mine) Arrive((MonsterController)c, w, closet);
                }
                bool inside = MonsterWarpRules.BodyHidden(w, now, hatch);   // §92-5 뚜껑은 올라오기 시작할 때까지 숨김
                if (c != null) { SetHidden(w.Actor, c, inside); if (inside) keep.Add(w.Actor); }
                if (phase == MonsterWarpRules.Phase.Rattle && closet != null) Knock(key, w, now, closet);
                if (closet != null)
                {
                    float rattle = phase == MonsterWarpRules.Phase.Rattle ? MonsterWarpRules.KnockShake(w, now) : 0f;
                    closet.Pose(MonsterWarpRules.DoorOpen(w, now), rattle, (float)now);
                }
                if (mine)
                {
                    var m2 = (MonsterController)c;
                    if (now < MonsterWarpRules.EndAt(w))
                    {
                        // Request1206 Q12·Q13: 연출 끝(At + 3.8)부터 쿨타임 — 공용 시각을 이 화면의 Time.time으로 옮긴다
                        float cooldown = MonsterModifiers.Cooldown(MonsterWarpRules.Cooldown);
                        ReadyAt = Time.time + (float)(MonsterWarpRules.ReadyClock(w, cooldown) - now);
                        busyUntil = Time.time + (float)(MonsterWarpRules.EndAt(w) - now);
                    }
                    fade = Mathf.Max(fade, MonsterWarpRules.Fade01(w, now));
                    walking |= MonsterWarpRules.WalkingAt(w, now, hatch);
                    if (now < MonsterWarpRules.GoneAt(w)) WalkIn(m2, w, door, now, holding);
                    else if (closet != null)
                    {
                        if (hatch) Rise(m2, w, closet, now, holding);
                        else WalkOut(m2, w, closet, now, holding);
                    }
                }
            }
        ReleaseDepartDoors();
        LocalWalking = walking;
        // Request1206 Q10 본인 화면: 사라지는 순간 잠깐 어둡게(다른 연출의 덮개를 건드리지 않게 이 연출이 켠 동안만 쓴다)
        if (fade > 0f) { CutsceneFade.Set(fade); fading = true; }
        else if (fading) { CutsceneFade.Set(0f); fading = false; }
        // §92-5 연출로 붙잡아 둔 본인 술래: 순간이동이 사라졌거나 걷기가 끝났으면 놓아 준다
        MonsterController local = LocalMonster();
        if (local != null && local.WarpHeld && !holding.Contains(local)) local.WarpRelease();
        // 다 끝난 술래 몸 다시 보이기
        release.Clear();
        foreach (int actor in hidden.Keys) if (!keep.Contains(actor)) release.Add(actor);
        foreach (int actor in release) { foreach (Renderer r in hidden[actor]) if (r != null) r.enabled = true; hidden.Remove(actor); }
    }

    // ---------------- Request1206 출발 문 ----------------

    // 출발 문 하나를 그린다(모든 화면). 자리는 이 화면이 처음 본 술래 위치에서 정하고, 처음 DoorFollowSeconds는 술래를 따라간다.
    // 사라진 뒤에 처음 본 화면(늦게 들어옴)은 술래가 이미 도착 쪽에 있으므로 출발 문을 그리지 않는다.
    private DepartDoor UpdateDepartDoor((int, double) key, EscapeState.Warp w, IGameCharacter c, double now)
    {
        if (!MonsterWarpRules.DepartDoorVisible(w, now)) return null;
        departs.TryGetValue(key, out DepartDoor door);
        if (door == null)
        {
            if (c == null || now >= MonsterWarpRules.GoneAt(w)) return null;
            door = TakeDoor();
            if (door == null) return null;
            departs[key] = door;
            Anchor(door, c.gameObject.transform);
        }
        else if (c != null && now < w.At + MonsterWarpRules.DoorFollowSeconds) Anchor(door, c.gameObject.transform);
        doorLive.Add(key);
        float rise = MonsterWarpRules.DepartDoorRise01(w, now);
        door.Root.SetPositionAndRotation(door.Spot + Vector3.up * (-(1f - rise) * door.Height), door.Facing);
        door.Closet.Pose(MonsterWarpRules.DepartDoorOpen01(w, now), 0f, (float)now);
        return door;
    }

    private void Anchor(DepartDoor door, Transform body)
    {
        door.Start = body.position;
        door.Forward = MonsterWarpRules.Flat(body.forward);
        door.Spot = MonsterWarpRules.DepartDoorRoot(door.Start, door.Forward, Blocked(body, door.Start, door.Forward));
        door.Facing = MonsterWarpRules.DepartDoorFacing(door.Forward);
    }

    // 술래 앞이 벽 등으로 막혔는가(술래 몸·움직이는 몸(사람·물건)·트리거는 빼고).
    private bool Blocked(Transform body, Vector3 at, Vector3 forward)
    {
        int n = Physics.RaycastNonAlloc(at + Vector3.up, forward, probeHits, MonsterWarpRules.DoorProbeDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            Collider col = probeHits[i].collider;
            if (col == null || col.transform.IsChildOf(body)) continue;
            Rigidbody rb = col.attachedRigidbody;
            if (rb != null && !rb.isKinematic) continue;
            return true;
        }
        return false;
    }

    // 다 쓴 출발 문은 숨겨 돌려받는다.
    private void ReleaseDepartDoors()
    {
        if (departs.Count == 0) return;
        doorDone.Clear();
        foreach (var pair in departs) if (!doorLive.Contains(pair.Key)) doorDone.Add(pair.Key);
        foreach (var key in doorDone)
        {
            DepartDoor d = departs[key];
            departs.Remove(key);
            if (d.Root == null) continue;
            d.Closet.Pose(0f, 0f, 0f);
            d.Root.gameObject.SetActive(false);
            doorPool.Push(d);
        }
    }

    private DepartDoor TakeDoor()
    {
        while (doorPool.Count > 0)
        {
            DepartDoor d = doorPool.Pop();
            if (d.Root == null) continue;
            d.Root.gameObject.SetActive(true);
            return d;
        }
        MonsterCloset template = DoorTemplate();
        if (template == null) return null;
        GameObject go = Instantiate(template.gameObject);
        go.name = "MonsterWarpDepartDoor";
        if (!go.activeSelf) go.SetActive(true);
        foreach (Collider col in go.GetComponentsInChildren<Collider>(true)) col.enabled = false;   // 연출 전용(길을 막지 않는다)
        var door = new DepartDoor { Closet = go.GetComponent<MonsterCloset>(), Root = go.transform };
        go.transform.rotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;
        float height = RendererHeight(go);
        float scale = MonsterWarpRules.DepartDoorScale(height);   // Q5 크면 0.7배
        go.transform.localScale = Vector3.one * scale;
        door.Height = height * scale;
        return door;
    }

    // 복제할 벽장: 옆으로 미는 벽장(뚜껑 아님) 중 지금 순간이동 도착지가 아닌 것(문이 움직이는 중이면 처음 자세가 틀어진다).
    private MonsterCloset DoorTemplate()
    {
        IEscapeStateView s = manager != null ? manager.State : null;
        for (int i = 0; i < EscapeState.BuildingCount; i++)
        {
            MonsterCloset c = MonsterCloset.For(manager.BuildingTransform(i));
            if (c == null || c.Type != MonsterCloset.Kind.Closet || Arriving(s, i, Net.Clock.Time)) continue;
            return c;
        }
        return null;
    }

    private static bool Arriving(IEscapeStateView s, int building, double now)
    {
        if (s == null) return false;
        for (int i = 0; i < s.Warps.Count; i++) if (s.Warps[i].Building == building && MonsterWarpRules.ArrivingAt(s.Warps[i], now)) return true;
        return false;
    }

    private static float RendererHeight(GameObject go)
    {
        bool any = false;
        Bounds b = default;
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
        {
            if (!any) { b = r.bounds; any = true; }
            else b.Encapsulate(r.bounds);
        }
        return any ? b.size.y : MonsterWarpRules.DoorMaxHeight;
    }

    // 본인: 출발 문이 열린 뒤 문 안 자리로 걸어 들어간다.
    private static void WalkIn(MonsterController me, EscapeState.Warp w, DepartDoor door, double now, HashSet<MonsterController> held)
    {
        if (door == null || now < MonsterWarpRules.WalkInAt(w)) return;
        me.WarpHold(Vector3.Lerp(door.Start, door.Spot, MonsterWarpRules.WalkIn01(w, now)));
        me.transform.rotation = Quaternion.LookRotation(door.Forward, Vector3.up);
        held.Add(me);
    }

    // 본인: 도착 벽장 문이 열리는 동안 앞으로 걸어 나온다.
    private static void WalkOut(MonsterController me, EscapeState.Warp w, MonsterCloset closet, double now, HashSet<MonsterController> held)
    {
        if (now < MonsterWarpRules.OpenAt(w) + MonsterWarpRules.WalkOutDelay) return;
        Vector3 from = closet.StandPoint + Vector3.up * 0.1f;
        Vector3 dir = MonsterWarpRules.Flat(closet.ExitPoint - closet.StandPoint);
        if (now >= MonsterWarpRules.DoneAt(w))
        {
            if (me.WarpHeld) { me.WarpHold(from + dir * MonsterWarpRules.WalkOutDistance); me.WarpRelease(); }
            return;
        }
        me.WarpHold(from + dir * (MonsterWarpRules.WalkOutDistance * MonsterWarpRules.WalkOut01(w, now)));
        held.Add(me);
    }

    // Request1202 #25 벽장 안 노크: 낼 차례가 된 노크를 하나씩(늦게 들어온 화면은 남은 것만).
    private void Knock((int, double) key, EscapeState.Warp w, double now, MonsterCloset closet)
    {
        int due = MonsterWarpRules.KnocksDue(w, now);
        knocked.TryGetValue(key, out int done);
        if (due <= done) return;
        knocked[key] = due;
        GameAudio.PlayAt(SoundId.MonsterWarpKnock, closet.SoundPoint);
    }

    private void Arrive(MonsterController me, EscapeState.Warp w, MonsterCloset closet)
    {
        Vector3 to = closet != null ? closet.StandPoint : manager.BuildingRepairPoint(w.Building);
        me.WarpRelease();   // Request1206 걸어 들어가며 붙잡았던 몸을 놓고 옮긴다
        // me.TeleportTo(to + Vector3.up * 0.1f);
        if (closet != null && closet.Type == MonsterCloset.Kind.Hatch) me.WarpHold(to + Vector3.up * (0.1f - MonsterWarpRules.HatchDepth));   // §92-5 뚜껑 아래
        else me.TeleportTo(to + Vector3.up * 0.1f);
        if (closet != null) me.transform.rotation = closet.Facing;
        MonsterViewSwitcher.ShowActionLocal();
    }

    // §92-5 바닥 뚜껑: 아래에서 기다리다가 뚜껑이 열리면 솟아오른다(본인 화면에서 몸을 옮기면 다른 화면은 위치 동기화로 같이 본다).
    private static void Rise(MonsterController me, EscapeState.Warp w, MonsterCloset closet, double now, HashSet<MonsterController> held)
    {
        if (now >= MonsterWarpRules.RiseEndAt(w))
        {
            if (me.WarpHeld) { me.WarpHold(closet.StandPoint + Vector3.up * 0.1f); me.WarpRelease(); }
            return;
        }
        float k = MonsterWarpRules.Rise01(w, now);
        me.WarpHold(closet.StandPoint + Vector3.up * (0.1f - MonsterWarpRules.HatchDepth * (1f - k)));
        held.Add(me);
    }

    private void SetHidden(int actor, IGameCharacter c, bool hide)
    {
        if (hide && !hidden.ContainsKey(actor))
        {
            Renderer[] rs = c.gameObject.GetComponentsInChildren<Renderer>();
            var on = new List<Renderer>();
            foreach (Renderer r in rs) if (r.enabled) { r.enabled = false; on.Add(r); }
            hidden[actor] = on.ToArray();
        }
    }

    private static void DepartFx(Vector3 at)
    {
        var go = new GameObject("WarpSmoke");
        go.transform.position = at + Vector3.up * 1.5f;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var m = ps.main; m.loop = false; m.duration = 0.3f; m.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.4f);
        m.startSpeed = new ParticleSystem.MinMaxCurve(1f, 4f); m.startSize = new ParticleSystem.MinMaxCurve(1.5f, 3f);
        m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.25f, 0.15f, 0.3f, 0.8f), new Color(0.45f, 0.3f, 0.5f, 0.6f));
        m.stopAction = ParticleSystemStopAction.Destroy;
        var em = ps.emission; em.rateOverTime = 0f; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 30) });
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 1.5f;
        if (smokeMaterial == null) smokeMaterial = new Material(Shader.Find("Sprites/Default"));
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = smokeMaterial;
        ps.Play();
        GameAudio.PlayAt(SoundId.PortalOpen, at);
    }
}
