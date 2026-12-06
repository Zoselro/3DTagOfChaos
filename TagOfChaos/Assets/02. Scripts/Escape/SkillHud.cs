// using Photon.Pun; // §115 S7
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TagOfChaos.Networking;

// 오른쪽 아래 스킬 칸(Request1009Plan.md §26 H9 — 임시 모양): 이름 · 키 · 쿨타임(어둡게 덮고 남은 초).
//   괴물: 돌진(15초) · 사이렌 함정(20초, 깔려 있으면 "설치됨", §68 GP5) · 수색 폭탄(25초, §68 GP5)   쿠키·스파이: 회피(3초) · 생존자 스킬("미정")
// 내 캐릭터가 없거나(관전 등) 탈출했으면 숨긴다. EscapeHud가 붙인다. 키 이름은 KeyBindings(설정에서 바꾸면 바로 바뀐다).
public class SkillHud : MonoBehaviour
{
    private const float SlotSize = 104f;
    private const float CoverInset = 9f; // 나무 틀 테두리 두께(HudWood.FramePpu 8 기준)
    private const float RefreshSeconds = 0.1f;
    private const int SurvivorSlots = 1;   // Request1127 11부: 쿠키·스파이는 회피 칸만("미정" 칸 숨김) — 생존자 스킬이 생기면 2로

    private struct Slot { public GameObject Root; public TMP_Text Name, Key, Time; public Image Cover; }

    private EscapeManager manager;
    private EscapeTextsSO texts;
    private RectTransform root;
    // private readonly Slot[] slots = new Slot[3];
    private readonly Slot[] slots = new Slot[5];   // §90 술래 5칸(돌진·사이렌·수색·순간이동·바주카포)
    private float nextRefresh;

    public void Init(EscapeManager owner, EscapeTextsSO t)
    {
        manager = owner;
        texts = t;
        root = EscapeHud.NewRect("Skills", transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-24f, 24f), new Vector2(SlotSize * 5f + 48f, SlotSize));
        root.pivot = new Vector2(1f, 0f);
        for (int i = 0; i < slots.Length; i++) slots[i] = BuildSlot(i);
    }

    private Slot BuildSlot(int i)
    {
        RectTransform rt = EscapeHud.NewRect("Skill" + i, root, Vector2.zero, Vector2.zero, new Vector2(i * (SlotSize + 12f), 0f), new Vector2(SlotSize, SlotSize));
        rt.pivot = Vector2.zero;
        Image bg = rt.gameObject.AddComponent<Image>();
        bg.sprite = EscapeHud.WhiteSprite(); bg.color = new Color(0.36f, 0.27f, 0.45f, 0.9f); bg.raycastTarget = false;
        HudWood.Frame(bg, 0.9f); // 14부 D2: 나무 칸, 스킨이 없으면 위 보라 단색 그대로
        var slot = new Slot { Root = rt.gameObject };
        slot.Name = Label(rt, "Name", 20f, TextAlignmentOptions.Center, new Vector2(0f, 0.55f), new Vector2(1f, 1f));
        slot.Key = Label(rt, "Key", 18f, TextAlignmentOptions.Center, new Vector2(0f, 0f), new Vector2(1f, 0.4f));
        HudWood.Text(slot.Name);
        if (HudWood.Available) // 14부 D2: 이름을 나무 틀 테두리 안쪽에, 길면 줄여서
        {
            slot.Name.rectTransform.offsetMin = new Vector2(CoverInset, 2f);
            slot.Name.rectTransform.offsetMax = new Vector2(-CoverInset, -CoverInset);
            slot.Name.enableAutoSizing = true; slot.Name.fontSizeMin = 14f; slot.Name.fontSizeMax = 20f;
        }
        slot.Key.color = new Color(1f, 0.85f, 0.4f);
        Image cover = EscapeHud.NewImage("Cover", rt, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(SlotSize, SlotSize));
        cover.color = new Color(0f, 0f, 0f, 0.7f);
        cover.type = Image.Type.Filled; cover.fillMethod = Image.FillMethod.Radial360; cover.fillOrigin = (int)Image.Origin360.Top; cover.fillClockwise = false;
        if (HudWood.Available) cover.rectTransform.sizeDelta = Vector2.one * (SlotSize - 2f * CoverInset); // 14부 D2: 덮개를 나무 틀 테두리 안쪽에
        slot.Cover = cover;
        slot.Time = Label(rt, "Time", 30f, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
        HudWood.Text(slot.Time);
        return slot;
    }

    private static TMP_Text Label(RectTransform parent, string name, float size, TextAlignmentOptions align, Vector2 min, Vector2 max)
    {
        TMP_Text t = EscapeHud.NewText(name, parent, size, align);
        t.rectTransform.anchorMin = min; t.rectTransform.anchorMax = max;
        t.rectTransform.offsetMin = new Vector2(4f, 2f); t.rectTransform.offsetMax = new Vector2(-4f, -2f);
        return t;
    }

    private void Update()
    {
        if (Time.unscaledTime < nextRefresh || root == null) return;
        nextRefresh = Time.unscaledTime + RefreshSeconds;
        IGameCharacter me = LocalCharacter();
        bool show = me != null && NetPlayer.Local != null && !EscapeManager.HasLeftMap(Net.Session.LocalSlot());
        if (root.gameObject.activeSelf != show) root.gameObject.SetActive(show);
        if (!show) return;
        if (me is MonsterController monster)
        {
            Set(slots[0], texts.skillDash, KeyAction.MonsterDash, monster.DashCooldownLeft, MonsterModifiers.Cooldown(GameSettings.Current.TentacleDashCooldown), null);
            BombState(out float left, out int charges);
            Set(slots[1], texts.skillBomb, KeyAction.MonsterSkill, left, EscapeAuthority.BombCooldownFor(manager != null ? manager.State : null), charges > 0 ? charges + "/" + EscapeAuthority.BombMaxCharges : null);
            // if (!slots[2].Root.activeSelf) { slots[2].Root.SetActive(true); Width(3); }
            // if (!slots[4].Root.activeSelf) { for (int i = 2; i < slots.Length; i++) slots[i].Root.SetActive(true); Width(5); }
            if (!slots[4].Root.activeSelf) { for (int i = SurvivorSlots; i < slots.Length; i++) slots[i].Root.SetActive(true); Width(5); } // 쿠키 → 술래로 바뀌어도 다시 켠다
            Set(slots[2], texts.skillSearch, KeyAction.MonsterSearch, NoiseBombPresenter.SearchReadyAt - Time.time, EscapeAuthority.SearchCooldown, null);
            // Request1206 Q13 연출 중에는 어둡게 "사용 중"(skillWarpBusy), 끝나면 쿨타임 카운트다운
            Set(slots[3], texts.skillWarp, KeyAction.MonsterWarp, MonsterWarpPresenter.Busy ? 0f : MonsterWarpPresenter.ReadyAt - Time.time, MonsterModifiers.Cooldown(MonsterWarpRules.Cooldown), MonsterWarpPresenter.Busy ? texts.skillWarpBusy : null);          // §90 T2
            Set(slots[4], texts.skillBazooka, KeyAction.MonsterAim, BazookaSkill.ReadyAt - Time.time, MonsterModifiers.Cooldown(BazookaRules.Cooldown), null);                 // §90 B3 우클릭 조준
        }
        else if (me is HideOrSeekPlayer cookie)
        {
            Set(slots[0], texts.skillDodge, KeyAction.Dodge, cookie.DodgeCooldownLeft, HideOrSeekPlayer.DodgeCooldown, null);
            // 스태미나가 회피 비용보다 적으면 칸을 어둡게 덮는다(쿨타임 숫자는 그대로, §46.3 ST3).
            if (cookie.DodgeCooldownLeft <= 0.05f && cookie.Stamina != null && !cookie.Stamina.CanDodge) slots[0].Cover.fillAmount = 1f;
            // Set(slots[1], texts.skillUnknown, null, 0f, 1f, null, disabled: true);
            // if (slots[2].Root.activeSelf) { slots[2].Root.SetActive(false); Width(2); } // 쿠키는 칸 2개
            // if (slots[2].Root.activeSelf) { for (int i = 2; i < slots.Length; i++) slots[i].Root.SetActive(false); Width(2); } // 쿠키는 칸 2개
            if (slots[SurvivorSlots].Root.activeSelf) { for (int i = SurvivorSlots; i < slots.Length; i++) slots[i].Root.SetActive(false); Width(SurvivorSlots); }
        }
    }

    // 소음폭탄: 깔아 둔 폭탄이 있으면 "설치됨", 치웠거나 터진 뒤에는 20초 쿨타임.
    // 사이렌 함정(§69 F5): 남은 개수(최대 BombMaxCharges). 다 썼으면 가장 먼저 돌아오는 칸의 쿨타임(놓아 둔 것만 있으면 0 — 치우거나 풀려야 돌아온다).
    private void BombState(out float left, out int charges)
    {
        left = 0f;
        charges = NoiseBombPresenter.LocalChargesLeft(manager);
        EscapeState s = manager != null ? manager.State : null;
        if (charges > 0 || s == null || NetPlayer.Local == null) return;
        int me = Net.Session.LocalSlot();
        double now = Net.Clock.Time;
        float soonest = float.MaxValue;
        foreach (EscapeState.Bomb b in s.Bombs)
            if (b.Owner == me && b.Spent) soonest = Mathf.Min(soonest, (float)(b.SpentAt + EscapeAuthority.BombCooldownFor(s) - now));
        if (soonest < float.MaxValue) left = Mathf.Max(0f, soonest);
    }

    public int VisibleSlots { get { int n = 0; foreach (Slot s in slots) if (s.Root != null && s.Root.activeSelf) n++; return n; } } // 시험·점검용

    // 오른쪽 끝에 붙인 채 칸 수만큼 폭을 맞춘다.
    private void Width(int count) => root.sizeDelta = new Vector2(SlotSize * count + 12f * (count - 1), SlotSize);

    private static void Set(Slot slot, string name, KeyAction? key, float left, float total, string overlay, bool disabled = false)
    {
        slot.Name.text = name;
        slot.Key.text = key.HasValue ? KeyBindings.DisplayName(KeyBindings.Get(key.Value)) : string.Empty;
        bool cooling = left > 0.05f;
        float fill = disabled || overlay != null ? 1f : cooling ? Mathf.Clamp01(left / Mathf.Max(0.01f, total)) : 0f;
        slot.Cover.fillAmount = fill;
        slot.Time.text = overlay ?? (cooling ? Mathf.CeilToInt(left).ToString() : string.Empty);
        slot.Time.fontSize = overlay != null ? 20f : 30f;
    }

    private static IGameCharacter LocalCharacter()
    {
        foreach (IGameCharacter c in CharacterRegistry.All)
            if (CharacterRegistry.IsAlive(c) && c.View != null && c.View.IsMine && !(c is HideOrSeekPlayer && RoomState.IsBroken(c.View.Owner))) return c;
        return null;
    }
}
