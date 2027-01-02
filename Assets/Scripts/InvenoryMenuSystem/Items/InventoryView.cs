using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using Entry = InventoryMenuPanel.Entry;

internal sealed class InventoryView
{
    internal const int PageSize = 6;
    static readonly Color32 Midnight = new(17, 24, 39, 255);
    static readonly Color32 Slate = new(37, 48, 68, 255);
    static readonly Color32 Gold = new(255, 211, 112, 255);
    static readonly Color32 Surface = new(23, 34, 53, 255);
    static readonly Color32 Muted = new(158, 177, 202, 255);
    static readonly string[] Filters = { "All", "Weapons", "Items", "Gear" };

    readonly TMP_FontAsset font;
    readonly InventoryMenuPanel panel;
    readonly Transform main, target, popup, detail, pages;
    readonly Button[] tabs = new Button[4], rows = new Button[PageSize];
    readonly TMP_Text[] rowNames = new TMP_Text[PageSize], quantities = new TMP_Text[PageSize];
    readonly Image[] rowIcons = new Image[PageSize];
    readonly List<Button> cards = new();
    readonly Button use, discard, previous, next, yes, no;
    readonly TMP_Text empty, page, title, kind, description, effects, note, question, hint;
    readonly Image icon;
    int first;

    static void Place(Transform t, float l, float b, float r, float top)
    {
        var rt = (RectTransform)t;
        rt.localScale = Vector3.one;
        rt.anchorMin = new Vector2(l,b);
        rt.anchorMax = new Vector2(r,top);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static T Add<T>(Transform parent, string name, float l, float b, float r, float top) where T : Graphic
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        Place(go.transform, l,b,r,top);
        var graphic = go.AddComponent<T>();
        graphic.raycastTarget = false;
        return graphic;
    }

    static Image Box(Transform parent, string name, Color color, float l=0, float b=0, float r=1, float top=1)
    {
        var image = Add<Image>(parent,name,l,b,r,top);
        image.color = color;
        return image;
    }

    void Style(TMP_Text t, float size, Color color, TextAlignmentOptions align)
    {
        t.font = font;
        t.fontStyle = FontStyles.Normal;
        t.color = color;
        t.alignment = align;
        t.margin = Vector4.zero;
        t.enableAutoSizing = true;
        t.fontSizeMin = 9;
        t.fontSizeMax = size;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        t.richText = false;
    }

    TMP_Text Text(Transform parent, string value, float size, Color color,
        float l, float b, float r, float top, TextAlignmentOptions align=TextAlignmentOptions.Left)
    {
        var t = Add<TextMeshProUGUI>(parent,value,l,b,r,top);
        Style(t,size,color,align);
        t.text = value;
        return t;
    }

    Button ButtonAt(Transform parent, string name, string caption, UnityAction click,
        float l,float b,float r,float top, bool transparent=false)
    {
        var image = Box(parent,name,transparent ? Color.clear : Slate,l,b,r,top);
        image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(click);
        var frame = image.gameObject.AddComponent<Outline>();
        frame.effectColor = Gold;
        frame.effectDistance = new Vector2(5,-5);
        frame.enabled = false;
        if (caption != null)
            Text(image.transform,caption,24,Color.white,.04f,.05f,.96f,.95f,TextAlignmentOptions.Center);
        return button;
    }

    static void Focus(Button button, bool selected) => button.GetComponent<Outline>().enabled = selected;

    static void Enabled(Button button, bool enabled)
    {
        button.interactable = enabled;
        button.GetComponentInChildren<TMP_Text>(true).color = enabled ? Color.white : Muted;
        button.image.color = enabled ? Slate : Surface;
    }

    TMP_Text Footer(Transform parent, string action)
    {
        ButtonAt(parent,"Back","< Back",panel.Back,.045f,.035f,.19f,.115f,true);
        Text(parent,"Press ESC to go back",24,Color.white,.5f,.035f,.955f,.115f,TextAlignmentOptions.Right);
        return Text(parent,action,24,Color.white,.5f,.07f,.955f,.15f,TextAlignmentOptions.Right);
    }

    internal InventoryView(InventoryMenuPanel controller)
    {
        panel = controller;
        font = Resources.Load<TMP_FontAsset>("Fonts & Materials/PressStart2P SDF");
        var root = panel.transform;
        // Keep the serialized scene and prefabs intact. Replace the old rows and Select buttons.
        foreach (Transform child in root) child.gameObject.SetActive(false);
        var background = root.GetComponent<Image>();
        background.sprite = null;
        background.color = Midnight;
        main = Box(root,"Inventory",Midnight).transform;
        Text(main,"Inventory",34,Color.white,.045f,.90f,.5f,.975f);
        var counter = panel.inventoryCountText;
        counter.transform.SetParent(main,false);
        counter.gameObject.SetActive(true);
        Style(counter,26,Color.white,TextAlignmentOptions.Right);
        Place(counter.transform,.60f,.90f,.955f,.975f);
        for (int i=0;i<tabs.Length;i++)
        {
            int id=i;
            float left=.045f+i*.231f;
            tabs[i]=ButtonAt(main,Filters[i],Filters[i],()=>panel.FilterBy(id),left,.79f,left+.217f,.868f);
        }

        var list = Box(main,"Item list",Surface,.045f,.15f,.535f,.755f).transform;
        empty = Text(list,"No items",24,Muted,.04f,.3f,.96f,.7f,TextAlignmentOptions.Center);
        for (int i=0;i<PageSize;i++)
        {
            int id=i;
            float top=.967f-i*.142f;
            var row=ButtonAt(list,"Row "+i,null,()=>panel.SelectRow(first+id),.022f,top-.116f,.978f,top);
            rows[i]=row;
            rowIcons[i]=Box(row.transform,"Icon",Color.white,.02f,.1f,.10f,.9f);
            rowIcons[i].preserveAspect=true;
            rowNames[i]=Text(row.transform,"Name",23,Color.white,.12f,.05f,.81f,.95f);
            quantities[i]=Text(row.transform,"Quantity",21,Muted,.82f,.05f,.97f,.95f,TextAlignmentOptions.Right);
        }
        pages=Box(list,"Pages",Surface,.22f,.01f,.78f,.116f).transform;
        previous=ButtonAt(pages,"Previous","<",()=>panel.Page(-1),0,0,.24f,1,true);
        next=ButtonAt(pages,"Next",">",()=>panel.Page(1),.76f,0,1,1,true);
        page=Text(pages,"Page",20,Color.white,.24f,0,.76f,1,TextAlignmentOptions.Center);

        detail=Box(main,"Description",Surface,.555f,.15f,.955f,.755f).transform;
        kind=Text(detail,"Category",19,Gold,.055f,.865f,.945f,.95f);
        title=Text(detail,"Name",30,Color.white,.055f,.72f,.945f,.855f);
        icon=Box(detail,"Icon",Color.white,.80f,.715f,.95f,.95f);
        icon.preserveAspect=true;
        Box(detail,"Divider",Slate,.055f,.69f,.945f,.697f);
        description=Text(detail,"Description",22,Color.white,.055f,.435f,.945f,.64f,TextAlignmentOptions.TopLeft);
        description.textWrappingMode=TextWrappingModes.Normal;
        description.lineSpacing=32;
        effects=Text(detail,"Effect",20,Gold,.055f,.29f,.945f,.43f);
        effects.textWrappingMode=TextWrappingModes.Normal;
        effects.lineSpacing=20;
        note=Text(detail,"Restrictions",17,Muted,.055f,.21f,.945f,.29f);
        use=ButtonAt(detail,"Use","Use",panel.Use,.055f,.055f,.477f,.185f);
        discard=ButtonAt(detail,"Discard","Discard",panel.AskDiscard,.523f,.055f,.945f,.185f);
        hint=Footer(main,"Press E to use");

        target=panel.targetPanel.transform;
        target.SetAsLastSibling();
        foreach (Transform child in target) child.gameObject.SetActive(false);
        target.gameObject.SetActive(true);
        Place(target,0,0,1,1);
        var bg=target.GetComponent<Image>() ?? target.gameObject.AddComponent<Image>();
        bg.enabled=true;
        bg.sprite=null;
        bg.color=Midnight;
        bg.raycastTarget=true;
        var heading=panel.targetTitleText;
        heading.transform.SetParent(target,false);
        heading.gameObject.SetActive(true);
        Style(heading,32,Color.white,TextAlignmentOptions.Center);
        Place(heading.transform,.045f,.755f,.955f,.915f);
        Footer(target,"Press E to use");

        var shade=Box(root,"Discard confirmation",new Color(0,0,0,.74f));
        shade.raycastTarget=true;
        popup=shade.transform;
        var dialog=Box(popup,"Confirm",Midnight,.22f,.30f,.78f,.70f).transform;
        Text(dialog,"Discard one?",30,Color.white,.05f,.65f,.95f,.88f,TextAlignmentOptions.Center);
        question=Text(dialog,"Item",27,Gold,.06f,.405f,.94f,.65f,TextAlignmentOptions.Center);
        yes=ButtonAt(dialog,"Yes","Yes",()=>panel.Confirm(true),.105f,.13f,.47f,.34f);
        no=ButtonAt(dialog,"No","No",()=>panel.Confirm(false),.53f,.13f,.895f,.34f);
    }

    static string Effect(Entry entry)
    {
        if (entry.Gear)
        {
            var g=entry.Gear;
            var bonuses=new List<string>();
            void AddBonus(string stat,int amount)
            {
                if (amount!=0) bonuses.Add($"{stat} {amount:+0;-0}");
            }
            AddBonus("HP",g.bonusHP);
            AddBonus("MP",g.bonusMP);
            AddBonus("ATK",g.bonusATK);
            AddBonus("DEF",g.bonusDEF);
            AddBonus("SPD",g.bonusSPD);
            AddBonus("MAG",g.bonusMAG);
            return string.Join("   ",bonuses);
        }
        var item=entry.Item;
        switch(item.itemType)
        {
            case ItemType.Heal:
                return $"+{item.flatHeal} HP" + (item.percentHeal>0 ? $" + {item.percentHeal:P0} max HP" : "");
            case ItemType.ManaRestore: return $"+{item.flatHeal} MP";
            case ItemType.Buff: return Buff(item);
            default:
                return $"-{Mathf.Abs(item.statModifier)} {item.statType} ({item.modifierDuration} turns)" +
                    (item.statusEffect==StatusEffectType.None ? "" : $"  {item.statusEffect} {item.statusChance:P0}");
        }
    }

    static string Buff(ItemSO item) => $"{item.statModifier:+0;-0;0} {item.statType} ({item.modifierDuration} turns)";

    internal void List(List<Entry> entries,int index,InventoryMenuPanel.Filter filter,bool actions,bool drop)
    {
        popup.gameObject.SetActive(false);
        target.gameObject.SetActive(false);
        main.gameObject.SetActive(true);
        var inventory=InventoryManager.Instance;
        panel.inventoryCountText.text=$"Items: {(inventory ? inventory.items.Count : 0)}/{InventoryManager.MaxSlots}";
        for(int i=0;i<tabs.Length;i++)
        {
            bool active=i==(int)filter;
            tabs[i].image.color=active ? Slate : Surface;
            tabs[i].GetComponentInChildren<TMP_Text>().color=active ? Gold : Color.white;
        }
        empty.gameObject.SetActive(entries.Count==0);
        first=index/PageSize*PageSize;
        for(int i=0;i<PageSize;i++)
        {
            bool visible=first+i<entries.Count;
            rows[i].gameObject.SetActive(visible);
            if (!visible) continue;
            var row=entries[first+i];
            rowIcons[i].sprite=row.Icon;
            rowIcons[i].enabled=row.Icon!=null;
            Place(rowNames[i].transform,row.Icon ? .12f : .035f,.05f,.81f,.95f);
            rowNames[i].text=row.Name;
            quantities[i].text="x"+row.Count;
            Focus(rows[i],first+i==index && !actions);
            rowNames[i].color=first+i==index && actions ? Gold : Color.white;
        }
        pages.gameObject.SetActive(entries.Count>PageSize);
        previous.gameObject.SetActive(first>0);
        next.gameObject.SetActive(first+PageSize<entries.Count);
        page.text=$"{first/PageSize+1} / {(entries.Count+PageSize-1)/PageSize}";
        detail.gameObject.SetActive(entries.Count>0);
        hint.gameObject.SetActive(entries.Count>0);
        if(entries.Count==0) return;
        var current=entries[index];
        kind.text=current.Gear ? current.Gear.slot.ToString() : current.Item.itemTarget==ItemTarget.Enemy ? "Enemy" : "Ally";
        title.text=current.Name;
        icon.sprite=current.Icon;
        icon.enabled=current.Icon!=null;
        Place(title.transform,.055f,.72f,current.Icon ? .78f : .945f,.855f);
        description.text=current.Description;
        effects.text=Effect(current);
        note.text=current.Gear ? "Equip in the Gear menu" : !current.Usable ? "Combat only" : "";
        Enabled(use,current.Usable);
        Focus(use,actions && !drop);
        Focus(discard,actions && drop);
        hint.text=actions && drop ? "Press E to discard" : "Press E to use";
        hint.gameObject.SetActive(current.Usable || actions);
    }

    internal void Targets(ItemSO item,List<CharacterInstance> members,int selected)
    {
        main.gameObject.SetActive(false);
        target.gameObject.SetActive(true);
        panel.targetTitleText.text=$"Use {item.itemName} on whom?";
        while(cards.Count<members.Count)
        {
            int id=cards.Count;
            var card=ButtonAt(target,"Member "+id,null,()=>panel.Apply(id),0,0,1,1);
            Box(card.transform,"Portrait",Color.white,.1f,.48f,.9f,.94f).preserveAspect=true;
            var stats=Text(card.transform,"Stats",24,Color.white,.04f,.16f,.96f,.45f,TextAlignmentOptions.Center);
            stats.lineSpacing=18;
            Text(card.transform,"Preview",20,Gold,.035f,.035f,.965f,.155f,TextAlignmentOptions.Center);
            cards.Add(card);
        }
        float step=.91f/Mathf.Max(4,members.Count);
        for(int i=0;i<cards.Count;i++)
        {
            var card=cards[i];
            card.gameObject.SetActive(i<members.Count);
            if(i>=members.Count) continue;
            var member=members[i];
            float center=.5f+(i-(members.Count-1)*.5f)*step;
            Place(card.transform,center-.46f*step,.285f,center+.46f*step,.705f);
            var portrait=card.transform.Find("Portrait").GetComponent<Image>();
            portrait.sprite=panel.Portrait(member.baseData);
            portrait.enabled=portrait.sprite!=null;
            bool mana=item.itemType==ItemType.ManaRestore;
            bool buff=item.itemType==ItemType.Buff;
            string stat=mana ? $"MP: {member.currentMana}/{member.MaxMana}" : $"HP: {member.currentHP}/{member.MaxHP}";
            card.transform.Find("Stats").GetComponent<TMP_Text>().text=$"{member.Name}\nLv.{member.level}\n{stat}";
            int recovery=buff ? 0 : InventoryMenuPanel.Recovery(item,member);
            var preview=card.transform.Find("Preview").GetComponent<TMP_Text>();
            preview.text=buff ? Buff(item) : $"+{recovery} {(mana ? "MP" : "HP")}" + (recovery==0 ? " (Full)" : "");
            card.interactable=buff || recovery>0;
            preview.color=card.interactable ? Gold : Muted;
            Focus(card,i==selected);
        }
    }

    internal void Confirm(string name,bool accept)
    {
        popup.gameObject.SetActive(true);
        question.text=name;
        Focus(yes,accept);
        Focus(no,!accept);
    }
}
