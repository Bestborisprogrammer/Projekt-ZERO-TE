using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Only composed inside MenuScene. The overworld uses the original PartyStatusUI.
internal sealed class PartyMenuView
{
    static readonly Color32 Midnight = new(17, 24, 39, 255);
    static readonly Color32 Slate = new(37, 48, 68, 255);
    static readonly Color32 Gold = new(255, 211, 112, 255);
    readonly GameObject[] placeholders = new GameObject[PartyMenuPanel.SlotCount];
    static readonly GearSlot[] Slots = { GearSlot.Weapon, GearSlot.Helmet, GearSlot.Torso,
        GearSlot.Legs, GearSlot.Feet, GearSlot.Ring, GearSlot.Ring };

    readonly TMP_FontAsset font;
    readonly TMP_Text counter, reserve, empty;
    readonly Image sprite;
    readonly Button previous, next;
    readonly TMP_Text[] names = new TMP_Text[Slots.Length];
    readonly Image[] icons = new Image[Slots.Length];

    // Normalized bounds, measured from the lower left of the parent.
    static void Place(Transform t, float left, float bottom, float right, float top)
    {
        var rect = (RectTransform)t;
        rect.localScale = Vector3.one;
        rect.anchorMin = new Vector2(left, bottom);
        rect.anchorMax = new Vector2(right, top);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    static T Add<T>(Transform parent, string name) where T : Graphic
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        var graphic = go.AddComponent<T>();
        graphic.raycastTarget = false;
        return graphic;
    }

    static void Fill(Transform t, Color color)
    {
        var image = t.GetComponent<Image>() ?? t.gameObject.AddComponent<Image>();
        image.enabled = true;
        image.sprite = null;
        image.color = color;
        image.raycastTarget = true;
    }

    void Style(TMP_Text text, float size, Color color, TextAlignmentOptions align)
    {
        text.enabled = true;
        text.font = font;
        text.fontStyle = FontStyles.Normal;
        text.margin = Vector4.zero;
        text.alignment = align;
        text.color = color;
        text.enableAutoSizing = true;
        text.fontSizeMin = 8;
        text.fontSizeMax = size;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
    }

    TMP_Text Label(Transform parent, string title, float size, Color color,
        TextAlignmentOptions align = TextAlignmentOptions.Left)
    {
        var text = Add<TextMeshProUGUI>(parent, title);
        Style(text, size, color, align);
        text.text = title;
        return text;
    }

    readonly List<TMP_Text> footerLabels = new();
    RectTransform infoHint;
    const float FooterSize = 24f;

    public void ResizeFooter(Rect size)
    {
        // Scale the entire row together, including the shorter Back label.
        float scale = Mathf.Min(1f, size.width / 1800f, size.height / 500f);
        foreach (var text in footerLabels) text.fontSize = FooterSize * scale;
        infoHint.anchoredPosition = Vector2.up * (FooterSize * scale * 1.4f);
    }

    void Footer(Transform parent, bool showInfo)
    {
        const float bottom = .035f, top = .115f;
        var back = parent.Find("BackButton");
        Place(back, .045f, bottom, .19f, top);
        Fill(back, Color.clear);
        var label = back.GetComponentInChildren<TMP_Text>(true);
        Style(label, FooterSize, Color.white, TextAlignmentOptions.Center);
        label.text = "< Back";
        Place(label.transform, 0, 0, 1, 1);
        footerLabels.Add(label);
        if (showInfo)
        {
            var hint = Label(parent, "Press E to show more info", FooterSize, Color.white, TextAlignmentOptions.Right);
            Place(hint.transform, .575f, bottom, .955f, top);
            infoHint = hint.rectTransform;
            footerLabels.Add(hint);
        }
        var escape = Label(parent, "Press ESC / BACKSPACE to go back", FooterSize, Color.white, TextAlignmentOptions.Right);
        Place(escape.transform, .50f, bottom, .955f, top);
        footerLabels.Add(escape);
        foreach (var text in footerLabels) text.enableAutoSizing = false;
    }

    Button Arrow(Transform parent, string glyph, float left, float right, UnityEngine.Events.UnityAction click)
    {
        var text = Label(parent, glyph, 34, Color.white, TextAlignmentOptions.Center);
        Place(text.transform, left, .86f, right, .97f);
        text.raycastTarget = true;
        var button = text.gameObject.AddComponent<Button>();
        button.targetGraphic = text;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(click);
        return button;
    }

    public PartyMenuView(PartyMenuPanel panel, System.Action<int> cycle)
    {
        font = panel.memberCardPrefab.GetComponentInChildren<TMP_Text>(true).font;
        var root = panel.transform;
        Place(root, 0, 0, 1, 1);
        Fill(root, Midnight);
        foreach (var area in new[] { panel.activePartyParent, panel.inactivePartyParent })
        {
            area.GetComponent<HorizontalLayoutGroup>().enabled = false;
            Fill(area, new Color32(23, 34, 53, 255));
        }
        Place(panel.activePartyParent, .045f, .535f, .955f, .885f);
        Place(panel.inactivePartyParent, .045f, .15f, .955f, .45f);
        counter = panel.statusText;
        Style(counter, 34, Color.white, TextAlignmentOptions.Left);
        Place(counter.transform, .045f, .9f, .95f, .975f);
        reserve = Label(root, "Reserve", 25, Color.white);
        Place(reserve.transform, .045f, .455f, .955f, .53f);
        empty = Label(root, "Drag a member here", 21, new Color32(158, 177, 202, 255), TextAlignmentOptions.Center);
        Place(empty.transform, .1f, .25f, .9f, .35f);
        Footer(root, true);
        for (int i = 0; i < placeholders.Length; i++)
        {
            var slot = Add<Image>(panel.activePartyParent, $"Empty Slot {i + 1}");
            slot.color = Slate;
            placeholders[i] = slot.gameObject;
            PlaceCard(slot.transform, i, placeholders.Length);
            var plus = Label(slot.transform, "+", 64, Color.white, TextAlignmentOptions.Center);
            Place(plus.transform, .1f, .44f, .9f, .81f);
            var add = Label(slot.transform, "Add Party Member", 21, Color.white, TextAlignmentOptions.Center);
            Place(add.transform, .04f, .22f, .96f, .43f);
        }

        var detail = panel.partyStatusUI.statusPanel.transform;
        // TMP initializes default sizing in Awake, before applying our styles.
        detail.gameObject.SetActive(true);
        Fill(detail, Midnight);
        Place(detail, 0, 0, 1, 1);
        Footer(detail, false);
        ResizeFooter(((RectTransform)root).rect);
        // Center the headers on their respective screen halves.
        var title = Label(detail, "Character", 32, Color.white, TextAlignmentOptions.Center);
        Place(title.transform, .16f, .86f, .34f, .97f);
        previous = Arrow(detail, "<", .12f, .16f, () => cycle(-1));
        next = Arrow(detail, ">", .34f, .38f, () => cycle(1));
        var equipment = Label(detail, "Equipment", 32, Color.white, TextAlignmentOptions.Center);
        Place(equipment.transform, .545f, .86f, .955f, .97f);
        var stats = panel.partyStatusUI.memberInfoText;
        Style(stats, 24, Color.white, TextAlignmentOptions.Left);
        Place(stats.transform, .22f, .15f, .49f, .85f);
        sprite = Add<Image>(detail, "Character Sprite");
        sprite.preserveAspect = true;
        Place(sprite.transform, .045f, .25f, .22f, .75f);

        for (int i = 0; i < Slots.Length; i++)
        {
            string slot = Slots[i] == GearSlot.Ring ? "Ring " + (i - 4) : Slots[i].ToString();
            var row = Add<Image>(detail, slot);
            row.color = Slate;
            float top = .85f - i * .1f;
            Place(row.transform, .545f, top - .088f, .955f, top);
            Place(Label(row.transform, slot, 19, Gold).transform, .03f, .1f, .26f, .9f);
            icons[i] = Add<Image>(row.transform, "Icon");
            icons[i].preserveAspect = true;
            Place(icons[i].transform, .27f, .12f, .36f, .88f);
            names[i] = Label(row.transform, "Item", 22, Color.white);
            Place(names[i].transform, .38f, .1f, .97f, .9f);
        }
    }

    public void ShowEquipment(CharacterInstance member)
    {
        sprite.sprite = member.baseData.portrait;
        sprite.enabled = sprite.sprite != null;
        var gear = GearManager.Instance?.allCharacterGear.Find(g => g.characterName == member.Name);
        for (int i = 0; i < Slots.Length; i++)
        {
            var item = gear?.GetSlot(Slots[i], i == Slots.Length - 1);
            icons[i].sprite = item == null ? null : item.icon;
            icons[i].enabled = icons[i].sprite != null;
            names[i].text = item == null ? "-" : item.gearName;
        }
    }

    static void PlaceCard(Transform card, int column, int count)
    {
        float step = 1f / Mathf.Max(PartyMenuPanel.SlotCount, count);
        float center = .5f + (column - (count - 1) * .5f) * step;
        Place(card, center - step * .46f, .05f, center + step * .46f, .95f);
    }

    public void Layout(List<DraggableMemberCard> cards, int active, CharacterInstance[] slots)
    {
        for (int i = 0; i < slots.Length; i++)
            placeholders[i].SetActive(slots[i] == null);
        previous.gameObject.SetActive(cards.Count > 1);
        next.gameObject.SetActive(cards.Count > 1);
        counter.text = $"Active Party   {active}/{slots.Length}";
        reserve.text = $"Inactive Members   {cards.Count - active}";
        empty.gameObject.SetActive(cards.Count == active);
        for (int i = 0; i < cards.Count; i++)
        {
            var card = cards[i].transform;
            if (i < active) PlaceCard(card, System.Array.IndexOf(slots, cards[i].member), slots.Length);
            else PlaceCard(card, i - active, cards.Count - active);
            Fill(card, Slate);
            var button = card.GetComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            var border = card.gameObject.AddComponent<Outline>();
            border.effectColor = Gold;
            border.effectDistance = new Vector2(5, -5);
            var portrait = card.Find("Portrait");
            Place(portrait, .1f, .41f, .9f, .94f);
            portrait.GetComponent<Image>().preserveAspect = true;
            var text = card.GetComponentInChildren<TMP_Text>();
            Style(text, 24, Color.white, TextAlignmentOptions.Center);
            text.lineSpacing = 12;
            Place(text.transform, .04f, .04f, .96f, .39f);
        }
    }
}
