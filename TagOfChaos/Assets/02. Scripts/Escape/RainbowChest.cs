using UnityEngine;

// 무지개 상자(Request1009Plan.md §25.5 H). 마녀 타이머가 흐르기 시작하면 방장이 후보 자리(RainbowSpawn_nn) 중 하나에 놓는다.
// 쿠키·스파이는 E 2초로 열어 헬리콥터 모자를 얻고, 괴물은 E 3초로 부순다(다시 생기지 않음, §25.3 Q12).
// 모양은 사용자 3D가 오기 전까지 코드로 만든 빛나는 상자(무지개 띠) — 모델이 생기면 이 오브젝트 아래에 넣고 Lid 이름만 맞추면 된다.
// §110 W: Blender 모델(Resources/Escape/RainbowChestModel — 뚜껑 Lid, 금 Crack1_*·Crack2_*, 앞 자물쇠) + 술래 내려찍기 3번(ISlamTarget).
//   술래 E 3초 부수기는 없앴다. 1·2번째 = 금 단계(흔들림·소리), 3번째 = 조각 모델(Resources/Escape/Fractured/RainbowChest)이 무너짐.
// Request1202 P2 #19: 상자 2개(EscapeState.RainbowCount) — 씬의 상자 하나를 판 시작 때 복제해(Spawn) 칸 번호(box)마다 하나씩 보인다.
//   크기는 RainbowRules.SizeScale배(뿌리 크기 — 몸통 충돌·윗면·부유·빛이 함께 커진다), 여는 거리도 같은 비율.
public class RainbowChest : MonoBehaviour, IHoldInteractable, IInteractionLabel, ISlamTarget
{
    public const string ModelResource = "Escape/RainbowChestModel";
    public const string FractureResource = FracturedModelSO.ResourceFolder + "RainbowChest";
    public static readonly string[] CrackNames = { "Crack1_Body", "Crack1_Lid", "Crack2_Body", "Crack2_Lid" };
    private static readonly System.Collections.Generic.List<RainbowChest> active = new System.Collections.Generic.List<RainbowChest>();
    public static System.Collections.Generic.IReadOnlyList<RainbowChest> Active => active;

    [SerializeField, Min(0f)] private float openSeconds = 2f;
    [SerializeField, Min(0f)] private float breakSeconds = 3f;
    [SerializeField, Min(0.5f)] private float interactionRange = RainbowRules.BaseInteractionRange;   // 1배 크기 기준(실제 = × SizeScale)

    private static readonly Color[] Rainbow =
    {
        new Color(0.95f, 0.2f, 0.2f), new Color(1f, 0.6f, 0.15f), new Color(1f, 0.9f, 0.2f),
        new Color(0.3f, 0.85f, 0.35f), new Color(0.25f, 0.55f, 1f), new Color(0.6f, 0.3f, 0.9f),
    };

    private EscapeManager manager;
    private int box;
    private bool scaled;
    private bool registered;
    private Transform lid;
    private Light glow;
    private GameObject visual;
    private RainbowState shown = (RainbowState)255;
    private int shownHits = -1;
    private GameObject[] cracks = new GameObject[0];
    private float topHeight = 1.3f;
    private float wobbleUntil;
    private static readonly IRainbowHitStage Shatter3 = new ShatterStage();

    public Vector3 InteractionPoint => transform.position;
    // public float InteractionRange => interactionRange;
    public float InteractionRange => interactionRange * RainbowRules.SizeScale;
    public int Box => box;

    // 씬의 상자(template)를 count개로 늘린다 — 0번은 그대로, 나머지는 같은 부모 아래 복제(아직 Bind 전이라 모델 없이 복제된다).
    public static RainbowChest[] Spawn(RainbowChest template, int count)
    {
        if (template == null || count <= 0) return new RainbowChest[0];
        var all = new RainbowChest[count];
        all[0] = template;
        for (int i = 1; i < count; i++)
        {
            GameObject copy = Instantiate(template.gameObject, template.transform.parent, false);
            copy.name = template.gameObject.name + "_" + i;
            all[i] = copy.GetComponent<RainbowChest>();
        }
        return all;
    }

    // public void Bind(EscapeManager owner)
    public void Bind(EscapeManager owner, int boxIndex)
    {
        manager = owner;
        box = boxIndex;
        if (!scaled) { scaled = true; transform.localScale *= RainbowRules.SizeScale; }   // 모델을 만들기 전에 — 윗면 높이·충돌 크기가 커진 크기로 잰다
        if (transform.childCount == 0 && !BuildModel()) BuildPlaceholder();
        visual = transform.childCount > 0 ? transform.GetChild(0).gameObject : null;
        lid = EscapeCue.FindDeep(transform, "Lid");
        var list = new System.Collections.Generic.List<GameObject>();
        foreach (string n in CrackNames) { Transform c = EscapeCue.FindDeep(transform, n); if (c != null) list.Add(c.gameObject); }
        cracks = list.ToArray();
        SetCracks(0);
        glow = GetComponentInChildren<Light>(true);
        SetShown(false);
    }

    // §110 W Blender 모델(없으면 false → 예전 코드 상자)
    private bool BuildModel()
    {
        GameObject prefab = Resources.Load<GameObject>(ModelResource);
        if (prefab == null) return false;
        // 흔들림·떠오름은 감싸는 빈 물체(Visual)에 — 모델 뿌리의 회전(FBX 축 변환)은 그대로 둔다
        var wrap = new GameObject("Visual");
        wrap.transform.SetParent(transform, false);
        GameObject model = Instantiate(prefab, wrap.transform, false);
        model.name = "Model";
        Bounds b = new Bounds(transform.position, Vector3.zero); bool any = false;
        foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
        {
            if (r.name.StartsWith("Crack")) continue;
            if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
        }
        if (any)
        {
            topHeight = b.max.y - transform.position.y;
            var col = wrap.AddComponent<BoxCollider>();   // 사람이 부딪히고, 술래 조준이 맞는 몸통
            col.center = wrap.transform.InverseTransformPoint(b.center);
            Vector3 ls = wrap.transform.lossyScale;
            col.size = new Vector3(b.size.x / Mathf.Max(1e-4f, ls.x), b.size.y / Mathf.Max(1e-4f, ls.y), b.size.z / Mathf.Max(1e-4f, ls.z));
        }
        var lightGo = new GameObject("Glow");
        lightGo.transform.SetParent(wrap.transform, false);
        lightGo.transform.localPosition = Vector3.up * 1.8f;
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Point; light.range = 8f; light.intensity = 2.5f; light.color = new Color(1f, 0.85f, 0.6f);
        return true;
    }

    private void BuildPlaceholder()
    {
        var root = new GameObject("Visual").transform;
        root.SetParent(transform, false);
        var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
        body.name = "Body";
        body.transform.SetParent(root, false);
        body.transform.localScale = new Vector3(1.4f, 0.8f, 0.9f);
        body.transform.localPosition = new Vector3(0f, 0.4f, 0f);
        EscapeVisuals.Tint(body, new Color(0.95f, 0.95f, 1f), 0.6f);
        for (int i = 0; i < Rainbow.Length; i++)
        {
            var stripe = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(stripe.GetComponent<Collider>());
            stripe.name = "Stripe" + i;
            stripe.transform.SetParent(root, false);
            stripe.transform.localScale = new Vector3(1.42f / Rainbow.Length, 0.82f, 0.92f);
            stripe.transform.localPosition = new Vector3(-0.7f + (i + 0.5f) * 1.4f / Rainbow.Length, 0.4f, 0f);
            EscapeVisuals.Tint(stripe, Rainbow[i], 1.2f);
        }
        var lidT = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(lidT.GetComponent<Collider>());
        lidT.name = "Lid";
        lidT.transform.SetParent(root, false);
        lidT.transform.localScale = new Vector3(1.5f, 0.2f, 1f);
        lidT.transform.localPosition = new Vector3(0f, 0.9f, 0f);
        EscapeVisuals.Tint(lidT, new Color(1f, 0.85f, 0.4f), 1f);
        var lightGo = new GameObject("Glow");
        lightGo.transform.SetParent(root, false);
        lightGo.transform.localPosition = Vector3.up * 1.5f;
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Point;
        light.range = 8f;
        light.intensity = 2.5f;
        light.color = new Color(1f, 0.85f, 0.6f);
    }

    public void Refresh()
    {
        IEscapeStateView s = manager != null ? manager.State : null;
        // RainbowState state = s != null && s.RainbowAnchor >= 0 ? s.Rainbow : RainbowState.None;
        // if (state != RainbowState.None) transform.position = manager.RainbowPosition(s.RainbowAnchor);
        // int hits = s != null ? s.RainbowHits : 0;
        EscapeState.RainbowBox data = RainbowRules.ValidBox(s, box) ? s.Rainbows[box] : EscapeState.RainbowBox.Empty;
        RainbowState state = data.Placed ? data.State : RainbowState.None;
        if (state != RainbowState.None) transform.position = manager.RainbowPosition(data.Anchor);
        int hits = data.Placed ? data.Hits : 0;
        bool firstLook = shown == (RainbowState)255;
        if (hits != shownHits && state == RainbowState.Closed)
        {
            // §110 W 금 단계: 지켜보던 화면은 흔들림까지, 늦게 들어온 화면은 모습만
            if (!firstLook && hits > shownHits && hits > 0) new CrackStage(Mathf.Min(hits, 2)).Present(this);
            else SetCracks(hits);
        }
        else if (hits != shownHits) SetCracks(hits);
        shownHits = hits;
        if (state == shown) return;
        // §110 W 3번째: 닫힌 상자가 부서지는 것을 본 화면만 조각이 무너진다
        if (state == RainbowState.Broken && shown == RainbowState.Closed) Shatter3.Present(this);
        shown = state;
        SetShown(state == RainbowState.Closed || state == RainbowState.Opened);
        if (lid != null) lid.localRotation = state == RainbowState.Opened ? Quaternion.Euler(-100f, 0f, 0f) : Quaternion.identity;
        if (glow != null) glow.enabled = state == RainbowState.Closed;
        bool register = state == RainbowState.Closed;
        if (registered != register)
        {
            registered = register;
            if (register) InteractableRegistry.Register(this);
            else InteractableRegistry.Unregister(this);
        }
    }

    private void SetShown(bool value)
    {
        if (visual != null && visual.activeSelf != value) visual.SetActive(value);
    }

    private void Update()
    {
        if (shown == RainbowState.Closed && visual != null) visual.transform.localPosition = Vector3.up * (0.08f * Mathf.Sin(Time.time * 2f));
        if (visual != null)
        {
            float left = wobbleUntil - Time.time;
            visual.transform.localRotation = left > 0f
                ? Quaternion.Euler(Mathf.Sin(Time.time * 55f) * 6f * left / WobbleSeconds, 0f, Mathf.Sin(Time.time * 47f) * 6f * left / WobbleSeconds)
                : Quaternion.identity;
        }
    }

    // ---------------- §110 W 맞은 모습(IRainbowHitStage가 부른다) ----------------
    public const float WobbleSeconds = 0.35f;
    public void Wobble() => wobbleUntil = Time.time + WobbleSeconds;

    public int CrackLevel { get; private set; }
    public void SetCracks(int level)
    {
        CrackLevel = Mathf.Clamp(level, 0, 2);
        foreach (GameObject c in cracks)
        {
            if (c == null) continue;
            int need = c.name.StartsWith("Crack2") ? 2 : 1;
            c.SetActive(CrackLevel >= need);
        }
    }

    public void Shatter()
    {
        SetShown(false);
        FracturedModelSO set = Resources.Load<FracturedModelSO>(FractureResource);
        Transform at = visual != null ? visual.transform : transform;
        if (set != null) FracturePlayer.Play(set, at, Vector3.zero, 2.5f, false);
    }

    private void OnEnable() { if (!active.Contains(this)) active.Add(this); }

    // ---------------- §110 W ISlamTarget ----------------
    public Vector3 SlamPoint => transform.position + Vector3.up * topHeight;
    public bool CanSlam(MonsterController monster) =>
        monster != null && EscapeManager.ActionsAllowed && StateIs(RainbowState.Closed);
    public bool IsFinalBlow => manager != null && RainbowRules.ValidBox(manager.State, box) && manager.State.Rainbows[box].Hits >= EscapeAuthority.RainbowHitsToBreak - 1;
    public void RequestHit() { if (manager != null) manager.Request(EscapeOp.RainbowHit, box); }

    private bool StateIs(RainbowState want) => manager != null && RainbowRules.ValidBox(manager.State, box) && manager.State.Rainbows[box].State == want;

    private void OnDisable()
    {
        active.Remove(this);
        if (!registered) return;
        registered = false;
        InteractableRegistry.Unregister(this);
    }

    // §110 W 술래는 E로 부수지 않는다(좌클릭 내려찍기) — 쿠키·스파이만 E로 연다(금 간 상자도)
    public bool CanInteract(IGameCharacter character) =>
        character != null && character.Role != CharacterRole.Monster &&
        EscapeManager.ActionsAllowed && StateIs(RainbowState.Closed);

    public float HoldSecondsFor(IGameCharacter character) => character.Role == CharacterRole.Monster ? breakSeconds : openSeconds;

    public void Interact(IGameCharacter character) =>
        manager.Request(character.Role == CharacterRole.Monster ? EscapeOp.RainbowBreak : EscapeOp.RainbowOpen, box);

    public string GetLabel(IGameCharacter viewer) =>
        viewer != null && viewer.Role == CharacterRole.Monster ? EscapeTextsSO.Current.breakChest : EscapeTextsSO.Current.rainbowChest;
}

