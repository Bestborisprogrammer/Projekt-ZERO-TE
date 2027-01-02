using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class DraggableMemberCard : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public CharacterInstance member;
    public bool isInActiveParty;

    private CanvasGroup canvasGroup;
    private RectTransform rectTransform;
    private Canvas rootCanvas;
    private Transform originalParent;
    private int originalIndex;
    private Vector2 originalPosition;

    void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
        rectTransform = GetComponent<RectTransform>();
    }

    public void Setup(CharacterInstance m, bool active)
    {
        member = m;
        isInActiveParty = active;
        rootCanvas = GetComponentInParent<Canvas>();
        while (rootCanvas != null && !rootCanvas.isRootCanvas)
            rootCanvas = rootCanvas.transform.parent?.GetComponentInParent<Canvas>();
        RefreshText();
    }

    public void RefreshText()
    {
        var tmp = GetComponentInChildren<TextMeshProUGUI>();
        if (tmp != null)
        {
            tmp.text = $"{member.Name}\nLv.{member.level}\nHP:{member.currentHP}/{member.MaxHP}";
        }

        // Show portrait on card
        var img = transform.Find("Portrait")?.GetComponent<Image>();
        if (img != null && member.baseData.portrait != null)
            img.sprite = member.baseData.portrait;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (rootCanvas == null)
            rootCanvas = GetComponentInParent<Canvas>();

        originalParent = transform.parent;
        originalIndex = transform.GetSiblingIndex();
        originalPosition = rectTransform.anchoredPosition;

        eventData.eligibleForClick = false;
        var size = rectTransform.rect.size;
        var position = rectTransform.position;
        transform.SetParent(rootCanvas.transform, true);
        rectTransform.anchorMin = rectTransform.anchorMax = new Vector2(.5f, .5f);
        rectTransform.sizeDelta = size;
        rectTransform.position = position;
        transform.SetAsLastSibling();

        canvasGroup.alpha = 0.7f;
        canvasGroup.blocksRaycasts = false;

        Debug.Log($"Dragging {member.Name} (active: {isInActiveParty})");
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (rootCanvas == null) return;
        rectTransform.anchoredPosition += eventData.delta / rootCanvas.scaleFactor;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        eventData.eligibleForClick = false;
        canvasGroup.alpha = 1f;
        canvasGroup.blocksRaycasts = true;

        // If not dropped on valid zone return to original
        if (transform.parent == rootCanvas.transform)
        {
            transform.SetParent(originalParent);
            transform.SetSiblingIndex(originalIndex);
            rectTransform.anchoredPosition = originalPosition;
            Debug.Log($"{member.Name} returned to original position");
        }

        Object.FindFirstObjectByType<PartyMenuPanel>()?.Refresh();
    }
}
