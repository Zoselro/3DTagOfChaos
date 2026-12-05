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
// 모든 화면(State.Warps 시각): At에 출발 자리 문 여는 소리(DoorOpen) → GoneAt에 연기·술래 몸 숨김 → 벽장 안 2초 노크(MonsterWarpKnock, 방 안에서 들림)
// → 0.5초에 열리고 술래가 보임 → 3초 뒤 닫힘(Request1202 #25).
// 본인: At부터 움직이지 못하고, GoneAt에 벽장 안(Stand)으로 옮겨 문이 열릴 때까지 기다린다.
public class MonsterWarpPresenter : MonoBehaviour
{
    public static float ReadyAt { get; private set; }
    public static bool MapOpen { get; private set; }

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

    public void Init(EscapeManager owner) { manager = owner; }

    private void OnDestroy()
    {
        SetMap(false);
        PlayerInput.WarpMapOpen = false;
        if (view != null) view.Destroy();
    }

    private void Update()
    {
        UpdateInput();
        UpdateWarps();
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
            if (!CanUse(m) || Time.time < ReadyAt) { UiSoundCues.Error(); if (Time.time < ReadyAt) EscapeHud.Toast(string.Format(EscapeTextsSO.Current.warpCooldown, Mathf.CeilToInt(ReadyAt - Time.time))); return; }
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
        if (!MonsterWarpRules.CanPick(manager.State, building)) { UiSoundCues.Error(); return false; }
        ReadyAt = Time.time + MonsterModifiers.Cooldown(MonsterWarpRules.Cooldown);   // §99.5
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
        if (s != null)
            for (int wIndex = 0; wIndex < s.Warps.Count; wIndex++)
            {
                EscapeState.Warp w = s.Warps[wIndex];
                MonsterCloset closet = MonsterCloset.For(manager.BuildingTransform(w.Building));
                MonsterWarpRules.Phase phase = MonsterWarpRules.PhaseAt(w, now);
                if (phase == MonsterWarpRules.Phase.Before) continue;
                var key = (w.Actor, w.At);
                IGameCharacter c = CharacterRegistry.FindByOwner(w.Actor);
                if (started.Add(key) && c != null && phase == MonsterWarpRules.Phase.Depart) GameAudio.PlayAt(SoundId.DoorOpen, c.gameObject.transform.position);   // Request1202 #25
                if (phase >= MonsterWarpRules.Phase.Rattle && gone.Add(key))
                {
                    if (c != null && phase < MonsterWarpRules.Phase.Opening) DepartFx(c.gameObject.transform.position);
                    if (c is MonsterController mine && c.View != null && c.View.IsMine) Arrive(mine, w, closet);
                }
                // bool inside = phase == MonsterWarpRules.Phase.Rattle;
                bool hatch = closet != null && closet.Type == MonsterCloset.Kind.Hatch;
                bool inside = MonsterWarpRules.BodyHidden(w, now, hatch);   // §92-5 뚜껑은 올라오기 시작할 때까지 숨김
                if (c != null) { SetHidden(w.Actor, c, inside); if (inside) keep.Add(w.Actor); }
                if (phase == MonsterWarpRules.Phase.Rattle && closet != null) Knock(key, w, now, closet);
                if (closet != null)
                {
                    float rattle = phase == MonsterWarpRules.Phase.Rattle ? MonsterWarpRules.KnockShake(w, now) : 0f;
                    closet.Pose(MonsterWarpRules.DoorOpen(w, now), rattle, (float)now);
                }
                // if (c is MonsterController m2 && c.View != null && c.View.IsMine) m2.WarpLockedUntil = MonsterWarpRules.DoneAt(w);
                if (c is MonsterController m2 && c.View != null && c.View.IsMine)
                {
                    m2.WarpLockedUntil = MonsterWarpRules.LockUntil(w, hatch);
                    if (hatch && closet != null) Rise(m2, w, closet, now, holding);
                }
            }
        // §92-5 뚜껑 아래에서 붙잡아 둔 본인 술래: 순간이동이 사라졌으면(방장 정리 등) 놓아 준다
        MonsterController local = LocalMonster();
        if (local != null && local.WarpHeld && !holding.Contains(local)) local.WarpRelease();
        // 다 끝난 술래 몸 다시 보이기
        release.Clear();
        foreach (int actor in hidden.Keys) if (!keep.Contains(actor)) release.Add(actor);
        foreach (int actor in release) { foreach (Renderer r in hidden[actor]) if (r != null) r.enabled = true; hidden.Remove(actor); }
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
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = new Material(Shader.Find("Sprites/Default"));
        ps.Play();
        GameAudio.PlayAt(SoundId.PortalOpen, at);
    }
}
