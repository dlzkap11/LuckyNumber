using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The jinx book: a tab per time slot, over whatever menu is open.</summary>
public partial class GameUI
{
    /// <summary>The jinx book's tabs (set by GameManager). The JINX BOOK buttons only appear when it has pages.</summary>
    public CodexPage[] CodexPages { get; set; }
    bool HasCodex => CodexPages != null && CodexPages.Length > 0;
    GameObject codexLayer;
    RectTransform codexEntries;   // the open tab's entries, swapped when the tab changes
    Button[] codexTabs;
    int codexPage = -1;

    /// <summary>
    /// Opens the jinx book on its first tab, over whatever screen is showing.
    /// The jinx book: a tab per time slot, every jinx it can show in two columns. Unmet ones are dark
    /// silhouettes marked "???". Lives on its own layer above the current menu, so CLOSE returns to it.
    /// Switching tabs keeps the layer and only swaps the entries, so the book does not blink.
    /// </summary>
    public void ShowCodex()
    {
        if (!HasCodex) return;
        if (codexLayer) Destroy(codexLayer);
        Sfx.UI("page", Sfx.Level.Feedback);

        bool framed = Art && Art.card;
        var dim = MakeImage(root, framed ? Dim : PanelColor);
        dim.raycastTarget = true; // block the menu underneath
        Stretch(dim.rectTransform);
        codexLayer = dim.gameObject;
        bookOpen = true;
        FloatingText.ClearAll(); // a snore already drifting up would cross the book
        var p = dim.rectTransform;
        if (framed)
        {
            var card = MakeFrame(p, Art.card, Color.white);
            Place(card.rectTransform, Centre, Vector2.zero, new Vector2(1840, 1040));
        }

        // Heading with the overall count.
        var all = CodexPage.AllEntries(CodexPages);
        var heading = MakeText(p, Loc.F("JINX BOOK   {0} / {1}", Codex.CountFound(all), all.Count), 78, TextAnchor.MiddleCenter, Mint);
        AddShadow(heading);
        Place(heading.rectTransform, Centre, new Vector2(0, 425), new Vector2(1600, 100));

        // One tab per time slot; the open one is gold.
        codexTabs = new Button[CodexPages.Length];
        for (int i = 0; i < CodexPages.Length; i++)
        {
            int index = i;
            var tab = MakeButton(p, $"{Loc.T(CodexPages[i].title)}  {Codex.CountFound(CodexPages[i].entries)}/{CodexPages[i].entries.Count}",
                () => ShowCodexPage(index));
            // The open tab is made non-interactable; keep it looking the same instead of greyed out.
            var colors = tab.colors;
            colors.disabledColor = colors.normalColor;
            tab.colors = colors;
            float x = (i - (CodexPages.Length - 1) / 2f) * 440f;
            Place((RectTransform)tab.transform, Centre, new Vector2(x, 320), new Vector2(420, 84));
            codexTabs[i] = tab;
        }

        var close = MakeButton(p, Loc.T("CLOSE"), () =>
        {
            Sfx.Play("page", Sfx.Level.Feedback, 0.8f, 0.05f, Sfx.Bus.UI);
            if (codexLayer) Destroy(codexLayer);
            codexLayer = null;
            bookOpen = false;
        });
        Place((RectTransform)close.transform, Centre, new Vector2(0, -440), new Vector2(360, 90));

        codexEntries = null;
        codexPage = -1;
        ShowCodexPage(0, false);

        var group = codexLayer.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.DOFade(1f, 0.2f).SetLink(codexLayer);
    }

    /// <summary>Opens a tab of the open book: recolours the tabs and swaps in that slot's entries.</summary>
    void ShowCodexPage(int pageIndex, bool animate = true)
    {
        if (!codexLayer || codexTabs == null) return;
        pageIndex = Mathf.Clamp(pageIndex, 0, CodexPages.Length - 1);
        if (pageIndex == codexPage) return;   // already on this tab
        codexPage = pageIndex;
        var page = CodexPages[pageIndex];

        for (int i = 0; i < codexTabs.Length; i++)
        {
            codexTabs[i].image.color = i == pageIndex ? Gold : SecondaryButton;
            codexTabs[i].interactable = i != pageIndex;
        }

        if (codexEntries) Destroy(codexEntries.gameObject);
        codexEntries = (RectTransform)new GameObject("Entries", typeof(RectTransform)).transform;
        codexEntries.SetParent(codexLayer.transform, false);
        Stretch(codexEntries);

        // Entries in two columns.
        int rows = Mathf.Max(1, Mathf.CeilToInt(page.entries.Count / 2f));
        float top = 235f, bottom = -360f;
        float rowHeight = Mathf.Min(115f, (top - bottom) / rows);
        for (int i = 0; i < page.entries.Count; i++)
        {
            int column = i < rows ? 0 : 1;
            int row = column == 0 ? i : i - rows;
            float left = column == 0 ? -870f : 25f;
            float y = top - rowHeight * (row + 0.5f);
            CodexEntry(codexEntries, page.entries[i], new Vector2(left, y), rowHeight);
        }

        if (!animate) return;
        Sfx.UI("page", Sfx.Level.Feedback);
        var group = codexEntries.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.DOFade(1f, 0.15f).SetLink(codexEntries.gameObject);
    }

    /// <summary>One line of the book: the jinx's picture, its name and where the superstition comes from.</summary>
    static void CodexEntry(RectTransform parent, JinxData jinx, Vector2 left, float height)
    {
        bool found = Codex.IsFound(jinx);
        float iconSize = Mathf.Min(84f, height - 12f);

        // An unmet jinx is a dark silhouette of its picture.
        var slot = MakeIconSlot(parent, IconSlot, new Vector2(left.x + iconSize / 2f, left.y), iconSize, jinx.sprite,
            found ? Color.white : new Color(0f, 0f, 0f, 0.75f), 14f);
        if (!jinx.sprite) SlotMark(slot, found ? "!" : "?", found ? Gold : Color.white);

        float textX = left.x + iconSize + 18f;
        const float TextWidth = 740f;
        // Hangul fills more of its line than Orange Kid: part the name and the line below it a little more.
        float split = Loc.Korean ? 4f : 0f;
        string name = found ? Loc.T(jinx.displayName) : "???";
        var nameColor = !found ? new Color(1f, 1f, 1f, 0.5f) : jinx.isLucky ? Gold : Color.white;
        var title = MakeText(parent, found && jinx.isLucky ? Loc.F("{0}  (LUCKY)", name) : name, 30, TextAnchor.LowerLeft, nameColor);
        Place(title.rectTransform, Centre, new Vector2(textX + TextWidth / 2f, left.y + height * 0.2f + split), new Vector2(TextWidth, height * 0.42f));

        var detail = MakeText(parent, found ? $"{Loc.T(jinx.origin)} - {Loc.T(jinx.codexLine)}" : Loc.T("Not met yet."), 26, TextAnchor.UpperLeft,
            new Color(0.88f, 0.88f, 0.94f, found ? 1f : 0.45f));
        Place(detail.rectTransform, Centre, new Vector2(textX + TextWidth / 2f, left.y - height * 0.22f - split), new Vector2(TextWidth, height * 0.5f));
        ShrinkToFit(detail);
    }
}
