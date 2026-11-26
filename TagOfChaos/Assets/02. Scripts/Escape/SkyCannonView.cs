using System.Collections.Generic;
// using Photon.Pun; // §115 S7
using UnityEngine;
using TagOfChaos.Networking;

// Heaven Of Bakery 하늘 대포 한 대(Request1009Plan.md §89.24·§89.25) — 맵 씬에 박혀 있다(HeavenOfBakeryMapBuilder.BuildSkyCannons가 붙인다).
// 생기거나 사라지지 않고, 탑승 기록(EscapeState.Cannons 중 Sky = Index + 1)이 있으면 그 시각표로 해치·포신·발사·착지를 모든 화면이 같게 그린다.
// 쿠키(술래 아님)가 뒤 계단 앞에서 E → SkyCannonBoard. 탄 사람 화면만 자기 캐릭터를 계단 → 병 안 → 포물선 → 착지로 옮긴다.
// AI는 방장의 DecoyBrain이 같은 기록을 만들고, 몸은 DecoyRoute(Fly)가 옮긴다.
public class SkyCannonView : MonoBehaviour, IHoldInteractable, IInteractionLabel
{
    public const string TurretName = "SkyCannon_Turret";
    public const string BarrelName = "SkyCannon_Barrel";
    public const string HatchName = "SkyCannon_Hatch";

    [SerializeField] private int index;
    [SerializeField] private Transform landing;

    private static readonly List<SkyCannonView> all = new List<SkyCannonView>();
    public static IReadOnlyList<SkyCannonView> All => all;

    public int Index => index;
    public Vector3 Pos => transform.position;
    public float Yaw => transform.eulerAngles.y;
    public Vector3 Landing => landing != null ? landing.position : transform.position;
    public Vector3 StepsPoint => SkyCannonRules.StepsPoint(Pos, Yaw);

    private Transform barrel, hatch;
    private Quaternion barrelRest, hatchRest;
    private bool registered, fired, landed, closeSound, bodyHidden, ownerSetup, boardSound;
    private int rideId;
    private float requestedAt = -10f;
    private Vector3 enterFrom;
    private Collider[] colliders;
    private Renderer[] riderRenderers;
    private string targetKey;

    public static SkyCannonView Find(int i)
    {
        foreach (SkyCannonView v in all) if (v != null && v.index == i) return v;
        return null;
    }

#if UNITY_EDITOR
    public void EditorBind(int cannonIndex, Transform landingPoint) { index = cannonIndex; landing = landingPoint; }
#endif

    private void Awake()
    {
        // barrel = EscapeCue.FindDeep(transform, BarrelName);
        // hatch = EscapeCue.FindDeep(transform, HatchName);
        // if (barrel != null) barrelRest = barrel.localRotation;
        // if (hatch != null) hatchRest = hatch.localRotation;
        RebindParts();
        colliders = GetComponentsInChildren<Collider>(true);
    }

    // 포신·해치를 다시 찾는다 — §91 SkyCannonSkin이 판마다 테마 쌍에 맞는 모델로 바꾼 뒤 부른다.
    public void RebindParts()
    {
        barrel = EscapeCue.FindDeep(transform, BarrelName);
        hatch = EscapeCue.FindDeep(transform, HatchName);
        if (barrel != null) barrelRest = barrel.localRotation;
        if (hatch != null) hatchRest = hatch.localRotation;
        hinge = barrel != null && hatch != null ? SideHinge(barrel, hatch, out hingeSign) : null;
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true)) if (r.name == HoleName) FitHoleMaterials(r);
    }

    // §104 입구(SkyCannon_HatchHoleMesh)가 원판 하나(부분 메시 1개)인 모델(버터 계열 6종)에 재질이 [검은 입구, 금빛 문] 2개라,
    // Unity가 남는 금빛 재질을 같은 원판에 한 번 더 그려 뒷문을 열어도 금빛 원판이 보였다 — 재질 수를 부분 메시 수에 맞춘다.
    public const string HoleName = "SkyCannon_HatchHoleMesh";
    public static void FitHoleMaterials(Renderer r)
    {
        var mf = r.GetComponent<MeshFilter>();
        if (mf == null || mf.sharedMesh == null) return;
        Material[] mats = r.sharedMaterials;
        int subs = mf.sharedMesh.subMeshCount;
        if (subs <= 0 || mats.Length <= subs) return;
        var fit = new Material[subs];
        System.Array.Copy(mats, fit, subs);
        r.sharedMaterials = fit;
    }

    // §104 뒷문 여닫이(사용자 보고: 12대 모두 열고 닫을 때 뒷문이 포신을 뚫어 찢어진 듯 보였다).
    // 예전: 위 경첩(뒷문 위 끝)에서 포신 쪽으로 115° 젖힘 — 포신 윗면이 경첩보다 0.5 m 높고 문 두께 일부가 포신 뒷면 안에 있어 몸통을 뚫었다.
    // 지금: 문 바깥면 한쪽 옆 끝(포신 로컬 x 최소)에 세로 경첩을 두고 바깥쪽으로 HatchSwingDegrees 연다 — 포신도, 뒤에서 들어가는 쿠키 길도 피한다.
    // 경첩 자리는 대포 모델마다 뒷문 메시 경계에서 잰다(12종 모두 같은 방법).
    public const string HingeName = "SkyCannon_HatchHinge";
    public const float HatchSwingDegrees = 105f;
    private Transform hinge;
    private float hingeSign = 1f;

    public static Transform SideHinge(Transform barrel, Transform hatch, out float sign)
    {
        sign = 1f;
        Transform hinge = hatch.parent != null && hatch.parent.name == HingeName ? hatch.parent : null;
        if (hinge == null)
        {
            bool any = false; Bounds b = new Bounds();
            foreach (Renderer r in hatch.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name.Contains("Hole")) continue;   // 문 아래 입구 테두리는 포신에 남는다
                foreach (Vector3 c in Corners(r.bounds)) { Vector3 l = barrel.InverseTransformPoint(c); if (!any) { b = new Bounds(l, Vector3.zero); any = true; } else b.Encapsulate(l); }
            }
            if (!any) return null;
            hinge = new GameObject(HingeName).transform;
            hinge.SetParent(barrel, false);
            hinge.localPosition = new Vector3(b.min.x, b.center.y, b.min.z);   // 바깥면(뒤 = 로컬 −z) 한쪽 옆 끝
            hinge.localRotation = Quaternion.identity;
            hatch.SetParent(hinge, true);
        }
        // 열리는 쪽: 문 가운데가 포신 바깥(로컬 −z)으로 나가는 방향
        Vector3 center = hinge.InverseTransformPoint(hatch.position);
        foreach (Renderer r in hatch.GetComponentsInChildren<Renderer>(true)) if (!r.name.Contains("Hole")) { center = hinge.InverseTransformPoint(r.bounds.center); break; }
        Vector3 turned = Quaternion.AngleAxis(90f, Vector3.up) * center;
        sign = turned.z < center.z ? 1f : -1f;
        return hinge;
    }

    private static System.Collections.Generic.IEnumerable<Vector3> Corners(Bounds b)
    {
        for (int i = 0; i < 8; i++) yield return new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
    }

    private void OnEnable()
    {
        if (!all.Contains(this)) all.Add(this);
        InteractableRegistry.Register(this);
        registered = true;
    }

    private void OnDisable()
    {
        all.Remove(this);
        ShowRider(true);
        if (registered) InteractableRegistry.Unregister(this);
        registered = false;
    }

    private void Update()
    {
        EscapeManager manager = EscapeManager.Instance;
        double now = Net.Clock.Time;
        EscapeState.Cannon ride = default;
        if (manager == null || !SkyCannonRules.TryActive(manager.State, index, now, out ride)) { Rest(); return; }
        if (ride.Id != rideId) Begin(ride);

        float t = (float)(now - ride.BoardAt);
        float pitch = SkyCannonRules.PitchAt(ride.BoardAt, now);
        float kick = fired && t < ColaCannonRules.FireAt + 0.3f ? Mathf.Sin(Mathf.Clamp01((t - ColaCannonRules.FireAt) / 0.3f) * Mathf.PI) * 6f : 0f;
        Pose(pitch, kick, ColaCannonRules.HatchAngle(ride.BoardAt, now));

        HideOrSeekPlayer mine = ride.Owner == LocalActor ? LocalCookie() : null;
        if (!boardSound) { boardSound = true; GameAudio.PlayAt(SoundId.DoorOpen, SkyCannonRules.Breech(Pos, Yaw, SkyCannonRules.RestPitch)); }
        if (!closeSound && t >= ColaCannonRules.EnterEnd) { closeSound = true; GameAudio.PlayAt(SoundId.DoorClose, SkyCannonRules.Breech(Pos, Yaw, pitch)); }
        ShowRider(ride.Owner, !(t >= ColaCannonRules.EnterEnd && t < ColaCannonRules.FireAt)); // 병 안에 있는 동안 진짜 쿠키 몸을 숨긴다(AI는 DecoyView가 경로로 숨긴다)
        if (!fired && t >= ColaCannonRules.FireAt) Fire();
        if (mine != null && !landed) RideLocal(mine, ride, t, pitch);
        if (!landed && t >= ColaCannonRules.LandAt(ride.Flight)) Land(mine, ride);
    }

    private void Begin(EscapeState.Cannon ride)
    {
        ShowRider(true);
        rideId = ride.Id;
        fired = landed = closeSound = ownerSetup = boardSound = false;
        // 이미 진행 중인 탑승을 늦게 본 화면(늦게 들어옴): 지난 소리·거품은 건너뛴다
        float t = (float)(Net.Clock.Time - ride.BoardAt);
        if (t > 0.5f) boardSound = true;
        if (t > ColaCannonRules.EnterEnd + 0.5f) closeSound = true;
        if (t > ColaCannonRules.FireAt + 0.5f) fired = true;
        if (t > ColaCannonRules.LandAt(ride.Flight) + 0.5f) landed = true;
    }

    private void Rest()
    {
        if (rideId != 0) { ShowRider(true); rideId = 0; RestoreCollisions(); }
        Pose(SkyCannonRules.RestPitch, 0f, 0f);
    }

    private void Pose(float pitch, float kick, float hatchAngle)
    {
        Vector3 right = transform.right;
        if (barrel != null) VehicleSpot.RotateAround(barrel, barrelRest, -pitch + kick, right);
        // if (hatch != null) VehicleSpot.RotateAround(hatch, hatchRest, hatchAngle, right);
        // if (hatch != null) VehicleSpot.RotateAround(hatch, hatchRest, -hatchAngle, right);   // §93-7 위 경첩에서 포신 쪽으로 젖힘 — 포신을 뚫었다
        if (hinge != null) hinge.localRotation = Quaternion.AngleAxis(hingeSign * HatchSwingDegrees * (hatchAngle / ColaCannonRules.HatchOpenDegrees), Vector3.up);   // §104 옆 경첩 여닫이
        else if (hatch != null) VehicleSpot.RotateAround(hatch, hatchRest, -hatchAngle, right);
    }

    // 탄 사람 화면: 계단 앞 → 해치 → 병 안(겨누는 동안 포신을 따라) → 발사 뒤 포물선.
    private void RideLocal(HideOrSeekPlayer me, EscapeState.Cannon ride, float t, float pitch)
    {
        if (!ownerSetup)
        {
            ownerSetup = true;
            enterFrom = me.transform.position;
            SetCollisions(me, true);
        }
        Vector3 target;
        if (t < ColaCannonRules.FireAt)
        {
            Vector3 breech = SkyCannonRules.Breech(Pos, Yaw, SkyCannonRules.RestPitch) + Vector3.down * 0.9f;
            Vector3 inside = SkyCannonRules.Inside(Pos, Yaw, pitch);
            float k = ColaCannonRules.EnterProgress(ride.BoardAt, Net.Clock.Time);
            target = k < 1f ? (k < 0.5f ? Vector3.Lerp(enterFrom, breech, k / 0.5f) : Vector3.Lerp(breech, inside, (k - 0.5f) / 0.5f)) : inside;
            me.transform.rotation = SkyCannonRules.Rotation(Yaw);
        }
        // else target = ColaCannonRules.FlightPoint(SkyCannonRules.LaunchPoint(Pos, Yaw), ride.Dest, t - ColaCannonRules.FireAt, ride.Flight);
        else
        {
            target = ColaCannonRules.FlightPoint(SkyCannonRules.LaunchPoint(Pos, Yaw), ride.Dest, t - ColaCannonRules.FireAt, ride.Flight);
            me.PlayAirborne();   // §90 J9 나는 동안 점프 동작
        }
        me.TeleportTo(target);
    }

    private HideOrSeekPlayer ignoring;
    private void SetCollisions(HideOrSeekPlayer me, bool ignore)
    {
        ignoring = ignore ? me : null;
        if (me == null) return;
        foreach (Collider mineCol in me.GetComponentsInChildren<Collider>())
            foreach (Collider c in colliders)
                if (c != null && mineCol != null) Physics.IgnoreCollision(mineCol, c, ignore);
    }

    private void RestoreCollisions() { if (ignoring != null) SetCollisions(ignoring, false); }

    private void Fire()
    {
        fired = true;
        Vector3 dir = ColaCannonRules.BarrelDirection(Yaw, SkyCannonRules.FirePitch);
        Vector3 mouth = SkyCannonRules.Mouth(Pos, Yaw, SkyCannonRules.FirePitch);
        ColaCannonPresenter.Fizz(mouth, dir);
        GameAudio.PlayAt(SoundId.SkyCannonFire, mouth);   // 발사(예전: 섬광탄 '펑' + 물풍선 소리)
    }

    private void Land(HideOrSeekPlayer mine, EscapeState.Cannon ride)
    {
        landed = true;
        VehicleSpot.Smoke(ride.Dest, 0.6f, new Color(0.6f, 0.35f, 0.2f));
        GameAudio.PlayAt(SoundId.CookieLand, ride.Dest);
        if (mine != null) mine.TeleportTo(ride.Dest);
        RestoreCollisions();
    }

    // 진짜 쿠키 몸 그리기 끄기·켜기(forceRenderingOff — ColaCannonView와 같은 이유, §69 B5). AI(음수 번호)는 여기서 다루지 않는다.
    private void ShowRider(int owner, bool show)
    {
        if (owner <= 0) { ShowRider(true); return; }
        if (bodyHidden == !show) return;
        if (!show)
        {
            IGameCharacter rider = FindCharacter(owner);
            if (rider == null) return;
            riderRenderers = rider.gameObject.GetComponentsInChildren<Renderer>();
        }
        bodyHidden = !show;
        if (riderRenderers == null) return;
        foreach (Renderer r in riderRenderers) if (r != null) r.forceRenderingOff = !show;
        if (show) riderRenderers = null;
    }

    private void ShowRider(bool show)
    {
        if (!show || !bodyHidden) return;
        bodyHidden = false;
        if (riderRenderers != null) foreach (Renderer r in riderRenderers) if (r != null) r.forceRenderingOff = false;
        riderRenderers = null;
    }

    private static int LocalActor => NetPlayer.Local != null ? Net.Session.LocalSlot() : -1;

    private static HideOrSeekPlayer LocalCookie()
    {
        foreach (IGameCharacter c in CharacterRegistry.All)
            if (c is HideOrSeekPlayer cookie && cookie.IsMine && CharacterRegistry.IsAlive(c)) return cookie;
        return null;
    }

    private static IGameCharacter FindCharacter(int actor)
    {
        foreach (IGameCharacter c in CharacterRegistry.All)
            if (CharacterRegistry.IsAlive(c) && c.View != null && c.View.Owner != null && c.View.Owner.ActorNumber == actor) return c;
        return null;
    }

    // ---------------- E 상호작용(쿠키만) ----------------

    public Vector3 InteractionPoint => StepsPoint;
    public float InteractionRange => SkyCannonRules.BoardReach;

    public bool CanInteract(IGameCharacter character)
    {
        if (!EscapeManager.ActionsAllowed || Time.time - requestedAt < 1f) return false;
        if (!(character is HideOrSeekPlayer) || character.View == null || !character.View.IsMine) return false;
        if (RoomState.IsMonster(LocalActor) || EscapeManager.IsRidingVehicle(LocalActor)) return false; // 술래는 타지 않는다(§89.25 Q1)
        EscapeManager manager = EscapeManager.Instance;
        return manager != null && !SkyCannonRules.Busy(manager.State, index, Net.Clock.Time);
    }

    public float HoldSecondsFor(IGameCharacter character) => 0f;

    public void Interact(IGameCharacter character)
    {
        requestedAt = Time.time;
        EscapeManager.Instance.Request(EscapeOp.SkyCannonBoard, index, 0);
    }

    public string GetLabel(IGameCharacter viewer)
    {
        EscapeTextsSO texts = EscapeTextsSO.Current;
        string island = TargetName(texts);
        return string.IsNullOrEmpty(island) ? texts.cannonBoard : string.Format(texts.skyCannonBoard, island);
    }

    // 착지 자리 섬에 지금 놓인 서브 맵(판마다 섬 내용이 바뀐다 — MapLayoutRandomizer)의 이름.
    private string TargetName(EscapeTextsSO texts)
    {
        if (targetKey == null)
        {
            targetKey = string.Empty;
            float best = float.MaxValue;
            foreach (Transform t in FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (!t.name.StartsWith("SubMap_")) continue;
                float d = (t.position - Landing).sqrMagnitude;
                if (d < best) { best = d; targetKey = t.name; }
            }
        }
        switch (targetKey)
        {
            case "SubMap_Almond": return texts.skyIslandAlmond;
            case "SubMap_Chocolate": return texts.skyIslandChocolate;
            case "SubMap_Flour": return texts.skyIslandFlour;
            default: return null;
        }
    }
}
