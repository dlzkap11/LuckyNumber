using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

/// <summary>A night's lottery grade, worst to best.</summary>
public enum Grade { C, B, A, S }

/// <summary>Everything one night's lottery card shows (see <see cref="GameUI.ShowEnding"/>).</summary>
public class NightCard
{
    /// <summary>Ticket band, e.g. "MONDAY NIGHT'S DRAW" or "THIS WEEK'S BIG DRAW".</summary>
    public string heading;
    /// <summary>The three digits the ticket rolls to.</summary>
    public string numbers;
    public Grade grade;
    public string resultLine;
    public string stats;
    /// <summary>The jinxes and lucky signs met today (counted in the summary line).</summary>
    public IList<JinxData> met;
    /// <summary>Those of them that joined the jinx book today, in order: shown as tiles. May be null.</summary>
    public IList<JinxData> fresh;
    /// <summary>Jinx book progress at the end of the summary line, e.g. "Jinx book 21/33".</summary>
    public string bookLine;
    /// <summary>"ON TO WEDNESDAY", or "PLAY AGAIN" on the last night.</summary>
    public string buttonLabel;
    public Action onButton;
}

/// <summary>A night's lottery card: the ticket, the grade stamp and the day's new jinx book entries.</summary>
public partial class GameUI
{
    static readonly Color ListInk = new Color(0.9f, 0.9f, 0.95f);   // the summary line
    const int NewPerRow = 7;         // new jinx book entries per row (230 px each: the longest names fit on one line)
    const int NewMaxCards = 14;      // two rows; more than this shows "+N more"
    // Lottery ticket: 6 canvas units per ticket pixel, cells at ticket x 40.5 / 64.5 / 88.5.
    const float TicketY = 330f;
    const float TicketPixel = 6f;
    static readonly float[] TicketCells = { -141f, 3f, 147f };
    static readonly Color JackpotInk = new Color(0.15f, 0.6f, 0.3f);

    /// <summary>
    /// A night's lottery: the ticket rolls, the grade stamps, then the day's stats and jinxes appear.
    /// </summary>
    public void ShowEnding(NightCard card)
    {
        var p = OpenPanel(new Vector2(1840, 1040), 5);
        var grade = card.grade;
        var fresh = card.fresh;

        // With the ticket art the numbers are written into its three cells and the text below moves down;
        // without it, the old floating gold digits. Ticket positions mirror Tools/Aseprite/ui_art.lua.
        bool ticket = Art && Art.ticket;
        float lowerShift = ticket ? -75f : 0f;
        var digitInk = ticket ? Ink : Gold;
        if (ticket)
        {
            var paper = MakeImage(p, Color.white);
            paper.sprite = Art.ticket;
            Place(paper.rectTransform, Centre, new Vector2(0, TicketY), Art.ticket.rect.size * TicketPixel);
            var band = MakeText(p, card.heading, 39, TextAnchor.MiddleCenter, Color.white);
            Place(band.rectTransform, Centre, new Vector2(69, TicketY + 102), new Vector2(580, 54));
        }
        else
        {
            Place(MakeText(p, card.heading, 48, TextAnchor.MiddleCenter, Color.white).rectTransform,
                Centre, new Vector2(0, 470), new Vector2(1400, 70));
        }

        // One Text per digit so each can roll and land on its own.
        var digits = new Text[3];
        for (int i = 0; i < 3; i++)
        {
            digits[i] = MakeText(p, "?", ticket ? 117 : 150, TextAnchor.MiddleCenter, digitInk);
            if (!ticket) AddShadow(digits[i]);
            var at = ticket ? new Vector2(TicketCells[i], TicketY - 24) : new Vector2((i - 1) * 180, 345);
            Place(digits[i].rectTransform, Centre, at, ticket ? new Vector2(120, 150) : new Vector2(170, 180));
        }

        var result = MakeText(p, "", 52, TextAnchor.MiddleCenter, Mint);
        Place(result.rectTransform, Centre, new Vector2(0, 220 + lowerShift), new Vector2(1600, 70));
        var statsText = MakeText(p, "", 38, TextAnchor.MiddleCenter, Color.white);
        Place(statsText.rectTransform, Centre, new Vector2(0, 150 + lowerShift), new Vector2(1600, 60));

        // Only what joined the jinx book today, each with its picture and name. Everything met today is
        // summed up in one line; the full list and what each one means are in the book.
        int newCount = fresh != null ? fresh.Count : 0;
        var newHeading = MakeText(p, newCount > 0 ? Loc.F("NEW IN THE JINX BOOK  {0}", newCount) : Loc.T("Nothing new for the jinx book today."),
            39, TextAnchor.MiddleCenter, newCount > 0 ? Gold : new Color(1f, 1f, 1f, 0.6f));
        // Bottom kept clear of the stats and the summary line; the buttons sit higher than they used to, so the
        // card has as much room under them as above the ticket.
        float newTop = 110 + lowerShift, newBottom = -305f;
        const float HeadingH = 50f;
        Place(newHeading.rectTransform, Centre, new Vector2(0, (newTop + newBottom) / 2f), new Vector2(1600, 50));

        var newCards = new List<RectTransform>();   // shown one by one in Reveal
        if (newCount > 0)
        {
            // Up to two rows of seven; past that the last card says how many more are in the book.
            int shown = Mathf.Min(newCount, NewMaxCards);
            bool overflow = newCount > NewMaxCards;
            if (overflow) shown = NewMaxCards - 1;
            int cells = shown + (overflow ? 1 : 0);
            int rows = cells > NewPerRow ? 2 : 1;
            int perRow = Mathf.CeilToInt(cells / (float)rows);
            float cellW = Mathf.Min(230f, 1700f / perRow);
            float cellH = (newTop - HeadingH - newBottom) / rows;
            float icon = Mathf.Min(130f, cellH - 50f, cellW - 40f);
            cellH = Mathf.Min(cellH, icon + 60f);   // no taller than a tile needs

            // The heading and the tiles as one block, centred in the space between the stats and the buttons.
            float blockTop = (newTop + newBottom) / 2f + (HeadingH + rows * cellH) / 2f;
            newHeading.rectTransform.anchoredPosition = new Vector2(0, blockTop - HeadingH / 2f);
            for (int i = 0; i < cells; i++)
            {
                int row = i / perRow, col = i % perRow;
                int inRow = Mathf.Min(perRow, cells - row * perRow);   // the last row may be shorter: centre it
                var at = new Vector2((col - (inRow - 1) / 2f) * cellW, blockTop - HeadingH - cellH * (row + 0.5f));
                newCards.Add(i < shown
                    ? NewCard(p, fresh[i], at, new Vector2(cellW, cellH), icon)
                    : MoreCard(p, newCount - shown, at, new Vector2(cellW, cellH), icon));
            }
        }

        // Everything met today in one line, coloured like the cards, then the book's progress.
        int luckyMet = 0, jinxMet = 0;
        if (card.met != null)
            foreach (var j in card.met)
                if (j) { if (j.isLucky) luckyMet++; else jinxMet++; }
        string summary = $"{Loc.T("Today:")} <color=#FFE659>{Loc.F(luckyMet == 1 ? "{0} lucky sign" : "{0} lucky signs", luckyMet)}</color>, " +
                         $"<color=#FF8C80>{Loc.F(jinxMet == 1 ? "{0} jinx" : "{0} jinxes", jinxMet)}</color>";
        if (!string.IsNullOrEmpty(card.bookLine)) summary += $"   -   {card.bookLine}";
        var summaryText = MakeText(p, summary, 26, TextAnchor.MiddleCenter, ListInk);
        Place(summaryText.rectTransform, Centre, new Vector2(0, -338), new Vector2(1600, 40));
        newHeading.color = new Color(newHeading.color.r, newHeading.color.g, newHeading.color.b, 0f);
        summaryText.color = new Color(summaryText.color.r, summaryText.color.g, summaryText.color.b, 0f);

        // The next day (or PLAY AGAIN), with the jinx book beside it.
        bool pressed = false;
        var restart = MakeButton(p, card.buttonLabel, () =>
        {
            if (pressed) return;
            pressed = true;
            card.onButton();
        });
        float buttonX = HasCodex ? 230f : 0f;
        Place((RectTransform)restart.transform, Centre, new Vector2(buttonX, -412), new Vector2(420, 90));
        restart.gameObject.SetActive(false);
        Button book = null;
        if (HasCodex)
        {
            book = MakeButton(p, Loc.T("JINX BOOK"), ShowCodex);
            book.image.color = SecondaryButton;
            Place((RectTransform)book.transform, Centre, new Vector2(-buttonX, -412), new Vector2(420, 90));
            book.gameObject.SetActive(false);
        }

        StaggerIn(p);
        StartCoroutine(Reveal());

        IEnumerator Reveal()
        {
            yield return new WaitForSeconds(0.6f);
            for (int i = 0; i < 3; i++)
            {
                // Spin through random digits, slowing down, then land.
                float spin = 0.9f + i * 0.35f;
                for (float t = 0f; t < spin; )
                {
                    digits[i].text = Random.Range(0, 10).ToString();
                    Sfx.Play("tick", Sfx.Level.Faint, 1.5f, 0.1f);
                    float step = Mathf.Lerp(0.04f, 0.16f, t / spin);
                    t += step;
                    yield return new WaitForSeconds(step);
                }

                digits[i].text = card.numbers[i].ToString();
                var rt = digits[i].rectTransform;
                rt.localScale = Vector3.one * 1.6f;
                rt.DOScale(1f, 0.3f).SetEase(Ease.OutBounce).SetLink(rt.gameObject);
                if (grade == Grade.C) digits[i].DOColor(Danger, 0.2f).SetLink(rt.gameObject);
                Juice.Success(Vector3.zero);
                Sfx.Play("land", Sfx.Level.Feedback, grade == Grade.C ? 0.8f : 1f + 0.12f * i, 0f);
                yield return new WaitForSeconds(0.25f);
            }

            yield return new WaitForSeconds(0.4f);
            result.text = card.resultLine;
            Pop(result.rectTransform);
            if (ticket && Art.stamp) StampGrade(p, grade);

            switch (grade)
            {
                case Grade.S: Sfx.Duck(2f); Sfx.Play("jackpot", Sfx.Level.Big, 1f, 0f); break;
                case Grade.A: Sfx.Play("lucky", Sfx.Level.Event, 1f, 0f); break;
                case Grade.B: Sfx.Play("oops", Sfx.Level.Feedback, 1.1f, 0f); break;
                default: Sfx.Duck(2.5f); Sfx.Play("sad", Sfx.Level.Event, 1f, 0f); break;
            }

            if (grade == Grade.S)
            {
                Juice.Big();
                foreach (var d in digits)
                    d.DOColor(ticket ? JackpotInk : Mint, 0.15f).SetLoops(-1, LoopType.Yoyo).SetLink(d.gameObject);
                for (int i = 0; i < 6; i++)
                {
                    Juice.Burst(new Vector3(Random.Range(-7f, 7f), Random.Range(-1f, 4f)),
                        i % 2 == 0 ? Gold : Mint, 16, 2.2f, 0.3f, 200);
                    yield return new WaitForSeconds(0.15f);
                }
            }
            else if (grade == Grade.C)
            {
                Juice.Big();
            }

            yield return new WaitForSeconds(0.3f);
            statsText.text = card.stats;
            Pop(statsText.rectTransform);
            yield return new WaitForSeconds(0.3f);

            foreach (var t in new[] { newHeading, summaryText })
            {
                var c = t.color;
                t.color = new Color(c.r, c.g, c.b, 0f);
                t.DOFade(1f, 0.4f).SetLink(t.gameObject);
            }

            // Today's new entries pop in one after another, a little faster when there are many.
            if (newCards.Count > 0) Sfx.Play("discover", Sfx.Level.Event, 1f, 0.05f);
            float gap = Mathf.Clamp(0.9f / newCards.Count, 0.03f, 0.1f);
            foreach (var card in newCards)
            {
                card.gameObject.SetActive(true);
                Pop(card);
                yield return new WaitForSeconds(gap);
            }
            yield return new WaitForSeconds(0.3f);

            restart.gameObject.SetActive(true);
            Pop((RectTransform)restart.transform);
            if (book)
            {
                book.gameObject.SetActive(true);
                Pop((RectTransform)book.transform);
            }
        }
    }

    /// <summary>A red grade stamp slams into the dashed circle at the right end of the lottery ticket.</summary>
    void StampGrade(RectTransform panelRoot, Grade grade)
    {
        var stamp = MakeImage(panelRoot, Color.white);
        stamp.sprite = Art.stamp;
        // Lands in the dashed circle at the ticket's right end (ticket px 113, 28).
        Place(stamp.rectTransform, Centre, new Vector2(294, TicketY - 24), Art.stamp.rect.size * 4f);
        var letter = MakeText(stamp.transform, grade.ToString(), 78, TextAnchor.MiddleCenter, new Color(0.85f, 0.2f, 0.25f));
        Stretch(letter.rectTransform);
        var rt = stamp.rectTransform;
        rt.localScale = Vector3.one * 2.4f;
        rt.localRotation = Quaternion.Euler(0, 0, -14f);
        rt.DOScale(1f, 0.22f).SetEase(Ease.InQuad).SetLink(stamp.gameObject)
            .OnComplete(() => { Juice.Success(Vector3.zero); Sfx.Play("land", Sfx.Level.Feedback, 0.7f, 0f); });
    }

    /// <summary>
    /// The night card's tile for a jinx new to the book: its picture over its name, gold for a lucky sign and
    /// red for a jinx. Starts hidden; Reveal shows it.
    /// </summary>
    static RectTransform NewCard(RectTransform parent, JinxData jinx, Vector2 at, Vector2 cell, float icon)
    {
        var tile = CardTile(parent, at, cell);
        var plate = jinx.isLucky ? new Color(0.24f, 0.34f, 0.26f) : new Color(0.36f, 0.22f, 0.26f);
        var slot = MakeIconSlot(tile, plate, TileIconSpot(cell, icon), icon, jinx.sprite, Color.white, 16f);
        if (!jinx.sprite) SlotMark(slot, "!", Gold);
        CardName(tile, Loc.T(jinx.displayName), jinx.isLucky ? Gold : new Color(1f, 0.55f, 0.5f), cell, icon);
        return tile;
    }

    /// <summary>The last night-card tile when there are more new entries than fit: "+N more" in the book.</summary>
    static RectTransform MoreCard(RectTransform parent, int more, Vector2 at, Vector2 cell, float icon)
    {
        var tile = CardTile(parent, at, cell);
        SlotMark(MakeIconSlot(tile, IconSlot, TileIconSpot(cell, icon), icon, null, Color.white, 0f), $"+{more}", Gold);
        CardName(tile, Loc.T("more in the JINX BOOK"), ListInk, cell, icon);
        return tile;
    }

    /// <summary>Centre of a tile's picture: at the top of its cell, 4 units in.</summary>
    static Vector2 TileIconSpot(Vector2 cell, float icon) => new Vector2(0, cell.y / 2f - 4f - icon / 2f);

    static RectTransform CardTile(RectTransform parent, Vector2 at, Vector2 cell)
    {
        var tile = (RectTransform)new GameObject("NewCard", typeof(RectTransform)).transform;
        tile.SetParent(parent, false);
        Place(tile, Centre, at, cell);
        tile.gameObject.SetActive(false);
        return tile;
    }

    /// <summary>A tile's name under its picture: one line, shrinking only if a long name would wrap.</summary>
    static void CardName(RectTransform tile, string name, Color color, Vector2 cell, float icon)
    {
        var label = MakeText(tile, name, 26, TextAnchor.UpperCenter, color);
        Place(label.rectTransform, Centre, new Vector2(0, cell.y / 2f - 4f - icon - 8f - 18f), new Vector2(cell.x - 10f, 36f));
        ShrinkToFit(label);
    }
}
