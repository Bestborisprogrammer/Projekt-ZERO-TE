using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PartyMenuPanel : MonoBehaviour
{
    [Header("Active Party Area")]
    public Transform activePartyParent;

    [Header("Inactive Members Area")]
    public Transform inactivePartyParent;

    [Header("Prefab")]
    public GameObject memberCardPrefab;

    [Header("Status Text")]
    public TextMeshProUGUI statusText;

    [Header("Character Details")]
    public PartyStatusUI partyStatusUI;

    void OnEnable()
    {
        Refresh();
    }

    void OnDisable()
    {
        if (partyStatusUI != null)
            partyStatusUI.ClosePanel();
    }

    public void Refresh()
    {
        if (PartyManager.Instance == null) return;

        foreach (Transform child in activePartyParent)
            Destroy(child.gameObject);

        foreach (Transform child in inactivePartyParent)
            Destroy(child.gameObject);

        var active = PartyManager.Instance.activeParty;
        var all = PartyManager.Instance.allMembers;

        foreach (var member in active)
        {
            CreateCard(member, activePartyParent, true);
        }

        foreach (var member in all)
        {
            if (active.Contains(member)) continue;

            CreateCard(member, inactivePartyParent, false);
        }

        if (statusText != null)
            statusText.text = $"Active Party: {active.Count}/4";
    }

    void CreateCard(CharacterInstance member,
        Transform parent, bool isActive)
    {
        GameObject card = Instantiate(memberCardPrefab, parent);

        var dc = card.GetComponent<DraggableMemberCard>();
        dc.Setup(member, isActive);

        Button button = card.GetComponent<Button>();

        if (button != null)
        {
            button.onClick.AddListener(() =>
            {
                if (partyStatusUI != null)
                    partyStatusUI.ShowMember(member);
            });
        }
    }
}