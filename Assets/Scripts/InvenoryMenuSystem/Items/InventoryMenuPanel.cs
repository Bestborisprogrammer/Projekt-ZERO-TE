using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class InventoryMenuPanel : MonoBehaviour
{
    public Transform itemListParent;
    public GameObject itemEntryPrefab;
    public TextMeshProUGUI inventoryCountText;
    public GameObject targetPanel;
    public Transform targetParent;
    public GameObject targetMemberPrefab;
    public TextMeshProUGUI targetTitleText;

    [System.Serializable]
    struct CardSprite
    {
        public CharacterStatsSO character;
        public Sprite sprite;
    }

    [SerializeField] CardSprite[] cardSprites = new CardSprite[0];

    internal Sprite Portrait(CharacterStatsSO character)
    {
        foreach (var card in cardSprites)
            if (card.character == character && card.sprite) return card.sprite;
        return character.portrait;
    }

    internal enum Filter { All, Weapons, Items, Gear }
    enum Mode { List, Target, Discard }
    internal sealed class Entry
    {
        public InventoryItem stack;
        public GearStack equipment;
        public ItemSO Item => stack?.itemData;
        public GearSO Gear => equipment?.gear;
        public int Count => stack?.quantity ?? equipment.quantity;
        public string Name => Item != null ? Item.itemName : Gear.gearName;
        public Sprite Icon => Item != null ? Item.icon : Gear.icon;
        public string Description => Item != null ? Item.description : Gear.description;
        public bool Usable => Item != null && Item.itemTarget == ItemTarget.Ally &&
            (Item.itemType == ItemType.Heal || Item.itemType == ItemType.ManaRestore || Item.itemType == ItemType.Buff);
    }

    readonly List<Entry> entries = new();
    readonly List<CharacterInstance> targets = new();
    InventoryView view;
    Mode mode;
    Filter filter;
    int index, targetIndex;
    bool yes, actions, discard;
    float blockedUntil;
    int dialogFrame;
    Entry Current => entries.Count > 0 ? entries[index] : null;
    bool Ready => Time.unscaledTime >= blockedUntil;
    public bool HasDialog => mode != Mode.List;

    void Awake()
    {
        view = new InventoryView(this);
    }

    void OnEnable()
    {
        index = 0;
        filter = Filter.All;
        Refresh();
    }

    public void Refresh()
    {
        mode = Mode.List;
        actions = false;
        targets.Clear();
        entries.Clear();
        var inventory = InventoryManager.Instance;
        if (inventory && (filter == Filter.All || filter == Filter.Items))
            foreach (var stack in inventory.items)
                if (stack.itemData && stack.quantity > 0) entries.Add(new Entry { stack = stack });

        var manager = GearManager.Instance;
        if (manager && filter != Filter.Items)
            foreach (var stack in manager.gearInventory)
            {
                if (!stack.gear || stack.quantity <= 0) continue;
                bool weapon = stack.gear.slot == GearSlot.Weapon;
                if (filter == Filter.All || (filter == Filter.Weapons) == weapon)
                    entries.Add(new Entry { equipment = stack });
            }
        index = Mathf.Clamp(index, 0, Mathf.Max(0, entries.Count - 1));
        Draw();
    }

    void Draw()
    {
        switch (mode)
        {
            case Mode.List:
                view.List(entries, index, filter, actions, discard);
                break;
            case Mode.Target:
                view.Targets(Current.Item, targets, targetIndex);
                break;
            case Mode.Discard:
                view.Confirm(Current.Name, yes);
                break;
        }
    }

    internal void FilterBy(int value)
    {
        if (HasDialog) return;
        filter = (Filter)((value + 4) % 4);
        index = 0;
        Refresh();
    }

    internal void SelectRow(int value)
    {
        if (HasDialog || entries.Count == 0) return;
        index = Mathf.Clamp(value, 0, entries.Count - 1);
        actions = false;
        Draw();
    }

    internal void Page(int step) => SelectRow(index + step * InventoryView.PageSize);

    internal void Back()
    {
        if (HasDialog) CloseTargetPanel();
        else FindFirstObjectByType<MenuManager>().ShowButtonPanel();
    }

    public void CloseTargetPanel()
    {
        if (HasDialog) Refresh();
    }

    internal void Use()
    {
        if (Current?.Usable == true) OpenTargetPanel(Current.Item);
    }

    public void OpenTargetPanel(ItemSO item)
    {
        if (!Ready || HasDialog || !item || !PartyManager.Instance) return;
        int row = entries.FindIndex(e => e.Item == item);
        if (row < 0 || !entries[row].Usable || !InventoryManager.Instance.HasItem(item)) return;
        targets.Clear();
        foreach (var member in PartyManager.Instance.activeParty)
            if (member != null) targets.Add(member);
        if (targets.Count == 0) return;
        index = row;
        targetIndex = item.itemType == ItemType.Buff ? 0 :
            Mathf.Max(0, targets.FindIndex(member => Recovery(item, member) > 0));
        dialogFrame = Time.frameCount;
        mode = Mode.Target;
        Draw();
    }

    internal static int Recovery(ItemSO item, CharacterInstance member)
    {
        bool hp = item.itemType == ItemType.Heal;
        int max = hp ? member.MaxHP : member.MaxMana;
        int missing = max - (hp ? member.currentHP : member.currentMana);
        int amount = item.flatHeal + (hp ? Mathf.RoundToInt(max * item.percentHeal) : 0);
        return Mathf.Clamp(amount, 0, Mathf.Max(0, missing));
    }

    internal void Apply(int choice)
    {
        if (!Ready || mode != Mode.Target || Time.frameCount == dialogFrame ||
            choice < 0 || choice >= targets.Count) return;
        var member = targets[choice];
        if (!PartyManager.Instance.activeParty.Contains(member) || !Current.Usable) { Refresh(); return; }
        var item = Current.Item;
        int amount = item.itemType == ItemType.Buff ? 0 : Recovery(item, member);
        if (amount == 0 && item.itemType != ItemType.Buff) return;

        // Lock before changing the stack so pointer and key events cannot both commit.
        mode = Mode.List;
        blockedUntil = Time.unscaledTime + .3f;
        if (InventoryManager.Instance.RemoveItem(item))
        {
            switch (item.itemType)
            {
                case ItemType.Heal: member.currentHP += amount; break;
                case ItemType.ManaRestore: member.currentMana += amount; break;
                case ItemType.Buff:
                    member.statModifiers.Add(new StatModifier(item.statType, item.statModifier, item.modifierDuration));
                    break;
            }
        }
        Refresh();
    }

    internal void AskDiscard(InventoryItem stack)
    {
        int row = entries.FindIndex(e => e.stack == stack);
        if (row < 0 || HasDialog) return;
        SelectRow(row);
        AskDiscard();
    }

    internal void AskDiscard()
    {
        if (!Ready || HasDialog || Current == null) return;
        yes = false;
        dialogFrame = Time.frameCount;
        mode = Mode.Discard;
        Draw();
    }

    internal void Confirm(bool accept)
    {
        if (mode != Mode.Discard || Time.frameCount == dialogFrame) return;
        if (accept && Ready)
        {
            mode = Mode.List;
            blockedUntil = Time.unscaledTime + .3f;
            if (Current.Item) InventoryManager.Instance.RemoveItem(Current.Item);
            else if (GearManager.Instance.GetGearQuantity(Current.Gear) > 0)
                GearManager.Instance.RemoveGearFromInventory(Current.Gear);
        }
        Refresh();
    }

    void Update()
    {
        var k = Keyboard.current;
        if (k == null || k.escapeKey.wasPressedThisFrame || k.backspaceKey.wasPressedThisFrame ||
            k.tabKey.wasPressedThisFrame) return;

        int x = k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame ? -1 :
            k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame ? 1 : 0;
        int y = k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame ? -1 :
            k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame ? 1 : 0;
        bool enter = k.eKey.wasPressedThisFrame;
        int step = x != 0 ? x : y;

        if (mode == Mode.Discard)
        {
            if (step != 0) { yes = !yes; Draw(); }
            else if (enter) Confirm(yes);
        }
        else if (mode == Mode.Target)
        {
            if (step != 0)
            {
                targetIndex = (targetIndex + targets.Count + step) % targets.Count;
                Draw();
            }
            else if (enter) Apply(targetIndex);
        }
        else if (k.deleteKey.wasPressedThisFrame) AskDiscard();
        else if (actions)
        {
            if (y != 0) SelectRow(y < 0 ? index : 0);
            else if (x != 0 && Current.Usable) { discard = !discard; Draw(); }
            else if (enter) { if (discard) AskDiscard(); else Use(); }
        }
        else if (x != 0) FilterBy((int)filter + x);
        else if (y != 0 && Current != null)
        {
            if (index + y >= entries.Count)
            {
                actions = true;
                discard = !Current.Usable;
                Draw();
            }
            else SelectRow((index + y + entries.Count) % entries.Count);
        }
        else if (enter) Use();
    }
}
