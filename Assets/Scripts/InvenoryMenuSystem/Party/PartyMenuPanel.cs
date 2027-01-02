using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class PartyMenuPanel : MonoBehaviour
{
    public Transform activePartyParent;
    public Transform inactivePartyParent;
    public GameObject memberCardPrefab;
    public TextMeshProUGUI statusText;
    public PartyStatusUI partyStatusUI;

    readonly List<DraggableMemberCard> cards = new();
    // Panel-local positions only. Combat and saves keep the original activeParty order.
    public const int SlotCount = 4;
    readonly CharacterInstance[] slots = new CharacterInstance[SlotCount];
    CharacterInstance selected;
    PartyMenuView view;
    int activeCount;

    void Awake()
    {
        view = new PartyMenuView(this, CycleCharacter);
        partyStatusUI.ClosePanel();
    }

    void OnEnable() => Refresh();
    void OnRectTransformDimensionsChange() => view?.ResizeFooter(((RectTransform)transform).rect);
    void OnDisable() => partyStatusUI.ClosePanel();

    void Update()
    {
        var keys = Keyboard.current;
        if (keys == null || cards.Count == 0) return;
        if (partyStatusUI.statusPanel.activeSelf)
        {
            if (keys.leftArrowKey.wasPressedThisFrame) CycleCharacter(-1);
            else if (keys.rightArrowKey.wasPressedThisFrame) CycleCharacter(1);
            return;
        }
        if (cards.Exists(c => c.transform.parent != activePartyParent && c.transform.parent != inactivePartyParent))
            return;
        int index = cards.FindIndex(c => c.member == selected);
        if (keys.leftArrowKey.wasPressedThisFrame || keys.aKey.wasPressedThisFrame)
            Select((index + cards.Count - 1) % cards.Count);
        else if (keys.rightArrowKey.wasPressedThisFrame || keys.dKey.wasPressedThisFrame)
            Select((index + 1) % cards.Count);
        else if ((keys.downArrowKey.wasPressedThisFrame || keys.sKey.wasPressedThisFrame) &&
                 index < activeCount && activeCount < cards.Count)
            Select(Mathf.Min(index + activeCount, cards.Count - 1));
        else if ((keys.upArrowKey.wasPressedThisFrame || keys.wKey.wasPressedThisFrame) && index >= activeCount)
            Select(Mathf.Min(index - activeCount, activeCount - 1));

        if (keys.eKey.wasPressedThisFrame) Inspect(selected);
    }

    void Select(int index)
    {
        selected = cards[index].member;
        foreach (var card in cards)
            card.GetComponent<Outline>().enabled = card.member == selected;
    }

    void CycleCharacter(int direction)
    {
        if (cards.Count < 2) return;
        int current = cards.FindIndex(c => c.member == selected);
        Inspect(cards[(current + direction + cards.Count) % cards.Count].member);
    }

    void Inspect(CharacterInstance member)
    {
        Select(cards.FindIndex(c => c.member == member));
        partyStatusUI.ShowMember(member);
        view.ShowEquipment(member);
    }

    public void PositionMember(CharacterInstance member, int target)
    {
        int source = System.Array.IndexOf(slots, member);
        if (source < 0)
        {
            // A reserve member can enter on an occupied slot if another is free.
            source = System.Array.IndexOf(slots, null);
            if (source < 0) return;
        }
        slots[source] = slots[target];
        slots[target] = member;
    }

    void SyncSlots(List<CharacterInstance> active)
    {
        for (int i = 0; i < slots.Length; i++)
            if (!active.Contains(slots[i])) slots[i] = null;
        foreach (var member in active)
        {
            if (System.Array.IndexOf(slots, member) >= 0) continue;
            int free = System.Array.IndexOf(slots, null);
            if (free >= 0) slots[free] = member;
        }
    }

    public void Refresh()
    {
        foreach (var card in cards)
        {
            card.gameObject.SetActive(false);
            Destroy(card.gameObject);
        }
        cards.Clear();

        var party = PartyManager.Instance;
        if (party == null) System.Array.Clear(slots, 0, slots.Length);
        else SyncSlots(party.activeParty);
        foreach (var member in slots)
            if (member != null) CreateCard(member, true);
        activeCount = cards.Count;
        if (party != null)
        {
            foreach (var member in party.allMembers)
                if (!party.activeParty.Contains(member)) CreateCard(member, false);
        }

        view.Layout(cards, activeCount, slots);
        if (cards.Count == 0)
        {
            partyStatusUI.ClosePanel();
            return;
        }
        Select(Mathf.Max(0, cards.FindIndex(c => c.member == selected)));
        if (partyStatusUI.statusPanel.activeSelf) Inspect(selected);
    }

    void CreateCard(CharacterInstance member, bool active)
    {
        var parent = active ? activePartyParent : inactivePartyParent;
        var card = Instantiate(memberCardPrefab, parent).GetComponent<DraggableMemberCard>();
        card.Setup(member, active);
        cards.Add(card);
        card.GetComponent<Button>().onClick.AddListener(() => Inspect(member));
    }
}
