using UnityEngine;
using UnityEngine.EventSystems;

public class ActivePartyDropZone : MonoBehaviour, IDropHandler
{
    public void OnDrop(PointerEventData eventData)
    {
        var card = eventData.pointerDrag?.GetComponent<DraggableMemberCard>();
        if (card == null) return;

        var active = PartyManager.Instance.activeParty;

        var area = (RectTransform)transform;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                area, eventData.position, eventData.enterEventCamera, out var point)) return;
        float fraction = Mathf.InverseLerp(area.rect.xMin, area.rect.xMax, point.x);
        int target = Mathf.Min((int)(fraction * PartyMenuPanel.SlotCount), PartyMenuPanel.SlotCount - 1);
        if (!active.Contains(card.member))
        {
            if (active.Count >= PartyMenuPanel.SlotCount) return;
            active.Add(card.member);
        }

        GetComponentInParent<PartyMenuPanel>().PositionMember(card.member, target);
        card.isInActiveParty = true;
        card.transform.SetParent(transform);
        card.transform.localPosition = Vector3.zero;

    }
}
