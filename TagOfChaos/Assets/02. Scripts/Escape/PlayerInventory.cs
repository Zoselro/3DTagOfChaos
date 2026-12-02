// using ExitGames.Client.Photon; // §115 S7
// using Photon.Pun; // §115 S7
using UnityEngine;
using UnityEngine.EventSystems;
using TagOfChaos.Networking;
using System.Collections.Generic;

// 쿠키·스파이 공용 4칸 인벤토리(EscapePlan.md §1.9, D26·D30~D32). 아이템이 어디 있는지는 방장의 EscapeState가 정하고,
// 이 컴포넌트는 내 칸을 읽어 고른 칸(SelectedSlot, 본인만 쓰는 Player Prop)을 관리한다.
// - 숫자키 1~4·마우스 휠로 칸을 고른다. 두 손 아이템을 든 동안에는 바꿀 수 없다.
// - G키: 손에 든 아이템을 떨어뜨린다. 손에 든 것이 없어지면 다음 번호 칸부터 찾아 바로 든다.
// - 마우스 왼쪽: 손에 든 도구를 쓴다(ToolUser).
// 쿠키 캐릭터(HideOrSeekPlayer, 본인)가 탈출 모드 맵에서 붙인다.
public class PlayerInventory : MonoBehaviour, IToolKeyContext
{
    public const int SlotCount = EscapeAuthority.InventorySlots;

    public static PlayerInventory Local { get; private set; }

    private HideOrSeekPlayer owner;
    private EscapeManager manager;
    private ToolUser toolUser;
    private readonly int[] heldItems = { -1, -1, -1, -1 };
    private int publishedSlot = -1;

    public int Selected { get; private set; }
    public ItemSO HeldItem => ItemAt(Selected);
    public bool HandsLocked => HeldItem != null && HeldItem.LocksSlotSwitch;
    public event System.Action Changed;

    public void Init(HideOrSeekPlayer cookie, EscapeManager escape)
    {
        owner = cookie;
        manager = escape;
        Local = this;
        toolUser = gameObject.AddComponent<ToolUser>();
        toolUser.Init(this, escape);
        manager.StateChanged += OnStateChanged;
        OnStateChanged();
        Publish();
    }

    private void OnDestroy()
    {
        if (manager != null) manager.StateChanged -= OnStateChanged;
        if (Local == this) Local = null;
    }

    public int HeldItemIndexAt(int slot) => slot >= 0 && slot < SlotCount ? heldItems[slot] : -1;

    public ItemSO ItemAt(int slot) => slot >= 0 && slot < SlotCount && heldItems[slot] >= 0 ? manager.ItemDef(heldItems[slot]) : null;

    // 두 손 아이템을 든 동안에는 줍지 못하고, 칸이 가득 차면 줍지 못한다(§1.9). 방장도 같은 규칙으로 다시 확인한다.
    public bool CanPickUp(ItemSO item)
    {
        if (item == null || HandsLocked) return false;
        for (int i = 0; i < SlotCount; i++) if (heldItems[i] < 0) return true;
        return false;
    }

    private void OnStateChanged()
    {
        if (manager.State == null || NetPlayer.Local == null) return;
        int actor = Net.Session.LocalSlot();
        int previousSelected = heldItems[Selected];
        int newTwoHandedSlot = -1;
        for (int i = 0; i < SlotCount; i++)
        {
            int before = heldItems[i];
            heldItems[i] = manager.State.HeldItemAt(actor, i);
            ItemSO def = ItemAt(i);
            if (heldItems[i] >= 0 && heldItems[i] != before && def != null && def.LocksSlotSwitch) newTwoHandedSlot = i;
        }

        if (newTwoHandedSlot >= 0) Selected = newTwoHandedSlot; // 두 손 아이템은 들고 가는 모습이 보여야 하므로 바로 든다
        else if (previousSelected >= 0 && heldItems[Selected] < 0) AutoEquipNext(); // D32

        Publish();
        Changed?.Invoke();
    }

    // 손에 든 것이 없어지면 다음 번호 칸부터 차례로 찾아 처음 나오는 아이템을 든다(끝 칸 다음은 1번부터).
    // 예: 1·3·4번에 아이템, 2번이 빔 → 1번을 떨어뜨리면 3번을 든다. 모두 비면 빈손.
    public static int NextOccupied(int[] slots, int from)
    {
        for (int step = 1; step <= slots.Length; step++)
        {
            int next = (from + step) % slots.Length;
            if (slots[next] >= 0) return next;
        }
        return from;
    }

    private void AutoEquipNext() => Selected = NextOccupied(heldItems, Selected);

    private void Update()
    {
        if (owner == null || !owner.IsMine || manager.State == null) return;
        if (owner.IsMovementLocked) return; // 잡힘·들림·기절 중에는 조작하지 않는다

        int wanted = PlayerInput.SlotKeyPressed;
        if (wanted < 0)
        {
            float wheel = PlayerInput.SlotWheelDelta;
            if (wheel > 0.01f) wanted = (Selected + SlotCount - 1) % SlotCount;
            else if (wheel < -0.01f) wanted = (Selected + 1) % SlotCount;
        }
        if (wanted >= 0) TrySelect(wanted);

        if (PlayerInput.DropPressed && heldItems[Selected] >= 0)
            manager.Request(EscapeOp.Drop, Selected, 0, owner.transform.position + owner.transform.forward * 0.8f);

        // 헬리콥터 모자(§82 H1)·패러글라이더(§90 P5)·클릭 도구 — 무엇을 할지는 도구별 PressUseKey(Escape/Tools/)
        if (PlayerInput.UseToolPressed && EscapeManager.ActionsAllowed && !IsPointerOverUi() && HeldItem != null && HeldItem.IsTool)
            HeldItem.Tool.Behavior.PressUseKey(this);
    }

    // 클릭 도구(IToolBehavior.PressUseKey 기본)
    void IToolKeyContext.UseHeldTool() => toolUser.Use(Selected, HeldItem);

    // 헬리콥터 모자도 아이템 사용 키로 쓴다(Request1009Plan.md §82 H1 — 예전에는 E). 판정은 방장(HatFly 요청)
    void IToolKeyContext.RequestHatFly()
    {
        // §110 H 다른 사람을 든 채로는 쓸 수 없다 — 본인 화면에서 먼저 막고 안내(방장도 같은 규칙으로 거절)
        if (HatFlyRules.Allow(owner, out _)) manager.Request(EscapeOp.HatFly, Selected);
        else { ScreenToast.Show(EscapeTextsSO.Current.hatWhileCarrying, 2f); UiSoundCues.Error(); }
    }

    // §90 P5 패러글라이더: 공중(발밑 1.5 m 안에 땅이 없음)에서만 편다. 땅에서 누르면 안내만.
    public const float GliderMinAir = 1.5f;
    void IToolKeyContext.OpenGlider()
    {
        bool air = !Physics.Raycast(owner.transform.position + Vector3.up * 0.2f, Vector3.down, GliderMinAir + 0.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        if (!air) { EscapeHud.Toast(EscapeTextsSO.Current.gliderNeedsAir); UiSoundCues.Error(); return; }
        manager.Request(EscapeOp.GlideOpen, Selected);
    }

    public bool TrySelect(int slot)
    {
        if (slot < 0 || slot >= SlotCount || slot == Selected || HandsLocked) return false; // 두 손 아이템을 든 동안 바꿀 수 없다
        Selected = slot;
        Publish();
        Changed?.Invoke();
        return true;
    }

    public void RequestDropHeld()
    {
        if (heldItems[Selected] >= 0) manager.Request(EscapeOp.Drop, Selected, 0, owner.transform.position);
    }

    private void Publish()
    {
        if (publishedSlot == Selected || NetPlayer.Local == null) return;
        publishedSlot = Selected;
        Net.State.SetPlayer(Net.Session.Local, new NetProps { { NetKeys.SelectedSlot, Selected } });
    }

    private static bool IsPointerOverUi() => EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
}
