using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class PartyStatusUI : MonoBehaviour
{
    public GameObject statusPanel;
    public TextMeshProUGUI memberInfoText;
    public TextMeshProUGUI pageText;
    public Button prevButton;
    public Button nextButton;

    private bool isOpen;

    void Start()
    {
        if (pageText != null)
            pageText.gameObject.SetActive(false);

        if (prevButton != null)
            prevButton.gameObject.SetActive(false);

        if (nextButton != null)
            nextButton.gameObject.SetActive(false);

        if (!isOpen)
            ClosePanel();
    }

    public void ShowMember(CharacterInstance member)
    {
        if (member == null) return;

        float xpPercent = member.xpToNextLevel > 0
            ? (float)member.currentXP / member.xpToNextLevel * 100f
            : 0f;

        string affinities = member.baseData.affinities.Count > 0
            ? string.Join(", ", member.baseData.affinities)
            : "None";

        memberInfoText.text =
            $"{member.Name} | Lv. {member.level}\n\n" +
            $"HP: {member.currentHP} / {member.MaxHP}\n\n" +
            $"MP: {member.currentMana} / {member.MaxMana}\n\n" +
            $"ATK: {member.Attack}\n\n" +
            $"DEF: {member.Defense}\n\n" +
            $"SPD: {member.Speed}\n\n" +
            $"MAG: {member.Magic}\n\n" +
            $"Affinity: {affinities}\n\n" +
            $"XP: {member.currentXP} / {member.xpToNextLevel}" +
            $" ({xpPercent:F1}%)";

        isOpen = true;

        statusPanel.SetActive(true);
        memberInfoText.gameObject.SetActive(true);
        statusPanel.transform.SetAsLastSibling();
    }

    public void ClosePanel()
    {
        isOpen = false;
        statusPanel.SetActive(false);
    }

    public void TogglePanel()
    {
        if (isOpen)
        {
            ClosePanel();
            return;
        }

        if (PartyManager.Instance == null ||
            PartyManager.Instance.activeParty.Count == 0)
            return;

        ShowMember(PartyManager.Instance.activeParty[0]);
    }
}