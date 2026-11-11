using System;
using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>All UI, built in code: HUD, title, fairy's rest (shop) and the lottery ending.</summary>
public class GameUI : MonoBehaviour
{
    static readonly Color Ink = new Color(0.12f, 0.12f, 0.18f);
    static readonly Color PanelColor = new Color(0.1f, 0.1f, 0.16f, 0.93f);
    static readonly Color Gold = new Color(1f, 0.9f, 0.35f);
    static readonly Color Mint = new Color(0.8f, 1f, 0.6f);
    static readonly Color Danger = new Color(0.85f, 0.25f, 0.2f);
    static readonly Color ChipColor = new Color(1f, 0.97f, 0.88f);
    static readonly Color ButtonColor = new Color(0.85f, 0.95f, 0.7f);
    static readonly Color Dim = new Color(0.07f, 0.06f, 0.1f, 0.72f);

    // One art pixel of a 16 PPU frame on the 1080p reference canvas (100 canvas units per sprite unit).
    const float ArtPixel = 100f / 16f;

    RectTransform root;
    Text cloverText, luckText, slotText, messageText;
    Image luckFill, cloverIcon, cloverChip, slotChip, messageChip, slotIcon;
    // Small HUD icons are drawn at 4 canvas units per art pixel (an exact 4 screen px at 1080p).
    const float IconPixel = 4f;
    const float SlotIconShift = 32f;   // (left 104 - right 40) / 2
    // UI_Button has a 1 px outline on top but outline + 2 px shade at the bottom: content is centred on the
    // face above the shade, which sits ButtonShade / 2 above the frame's centre.
    const float ButtonShade = 2f * ArtPixel;

    // Lottery ticket on the ending: 6 canvas units per ticket pixel, cells at ticket x 40.5 / 64.5 / 88.5.
    const float TicketY = 330f;
    const float TicketPixel = 6f;
    static readonly float[] TicketCells = { -141f, 3f, 147f };
    static readonly Color JackpotInk = new Color(0.15f, 0.6f, 0.3f);
    CanvasGroup messageGroup;
    GameObject panel, hudGroup;

    /// <summary>True while a menu card (title, shop, ending) covers the screen; the fairy dims its halo then.</summary>
    public static bool MenuOpen { get; private set; }
    Coroutine messageRoutine;
    int shownClover;
    Tween cloverCount, luckTween;
    bool timerWarned;
    int lastTickSecond = -1;

    public void Build(Camera cam, Sprite cloverSprite)
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        canvas.planeDistance = 5f;
        canvas.sortingOrder = 100;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();
        root = (RectTransform)transform;

        // HUD lives in its own group so it can be hidden while a full-screen panel is open.
        var hud = (RectTransform)new GameObject("Hud", typeof(RectTransform)).transform;
        hud.SetParent(root, false);
        Stretch(hud);
        hudGroup = hud.gameObject;

        // Each HUD readout sits on a cream chip so it reads over any room.
        cloverChip = MakeFrame(hud, Art ? Art.chip : null, ChipColor);
        Place(cloverChip.rectTransform, new Vector2(0, 1), new Vector2(24, -20), new Vector2(240, 84));
        cloverText = MakeText(hud, "", 44, TextAnchor.MiddleLeft, Ink);
        Place(cloverText.rectTransform, new Vector2(0, 1), new Vector2(48, -32), new Vector2(400, 60));
        if (cloverSprite)
        {
            // Clover icon + number instead of the word "CLOVER".
            cloverIcon = MakeImage(hud, Color.white);
            cloverIcon.sprite = cloverSprite;
            cloverIcon.preserveAspect = true;
            var icon = cloverIcon.rectTransform;
            icon.anchorMin = icon.anchorMax = new Vector2(0, 1);
            icon.pivot = new Vector2(0.5f, 0.5f); // centred, so the landing bump scales around the middle
            icon.anchoredPosition = new Vector2(76, -62);
            icon.sizeDelta = new Vector2(72, 72);
            Place(cloverText.rectTransform, new Vector2(0, 1), new Vector2(122, -32), new Vector2(400, 60));
        }

        slotChip = MakeFrame(hud, Art ? Art.chip : null, ChipColor);
        Place(slotChip.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(600, 84));
        slotText = MakeText(hud, "", 40, TextAnchor.MiddleCenter, Ink);
        Place(slotText.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -32), new Vector2(1100, 60));
        if (Art && Art.iconMorning)
        {
            // Time-of-day icon at the chip's left; the text shifts right to make room (see SetSlot).
            slotIcon = MakeImage(slotChip.transform, Color.white);
            Place(slotIcon.rectTransform, new Vector2(0, 0.5f), new Vector2(24, 0), new Vector2(16 * IconPixel, 16 * IconPixel));
            slotText.rectTransform.anchoredPosition += new Vector2(SlotIconShift, 0);
        }

        var luckChip = MakeFrame(hud, Art ? Art.chip : null, ChipColor);
        Place(luckChip.rectTransform, new Vector2(1, 1), new Vector2(-24, -20), new Vector2(424, 140));
        if (Art && Art.iconLuck)
        {
            var luckIcon = MakeImage(luckChip.transform, Color.white);
            luckIcon.sprite = Art.iconLuck;
            Place(luckIcon.rectTransform, new Vector2(0, 1), new Vector2(28, -14), new Vector2(16 * IconPixel, 16 * IconPixel));
        }
        luckText = MakeText(hud, "", 44, TextAnchor.MiddleRight, Ink);
        Place(luckText.rectTransform, new Vector2(1, 1), new Vector2(-56, -30), new Vector2(360, 60));

        // Meter: dark groove with the fill laid inside it, two art pixels in from the edge.
        var barBack = MakeFrame(hud, Art ? Art.bar : null, new Color(0, 0, 0, 0.3f));
        if (Art && Art.bar) barBack.color = Color.white;
        Place(barBack.rectTransform, new Vector2(1, 1), new Vector2(-56, -94), new Vector2(360, 8 * ArtPixel));
        var inner = (RectTransform)new GameObject("Inner", typeof(RectTransform)).transform;
        inner.SetParent(barBack.transform, false);
        Stretch(inner);
        if (Art && Art.bar) inner.offsetMin = new Vector2(2 * ArtPixel, 2 * ArtPixel);
        if (Art && Art.bar) inner.offsetMax = -inner.offsetMin;
        luckFill = Art && Art.barFill
            ? MakeFrame(inner, Art.barFill, new Color(0.95f, 0.75f, 0.2f))   // pixel fill with a bright lip, tinted
            : MakeImage(inner, new Color(0.95f, 0.75f, 0.2f));
        luckFill.rectTransform.anchorMin = Vector2.zero;
        luckFill.rectTransform.anchorMax = new Vector2(0.5f, 1);
        luckFill.rectTransform.offsetMin = luckFill.rectTransform.offsetMax = Vector2.zero;

        // Centre-screen message on its own chip; the group fades both together.
        var message = (RectTransform)new GameObject("Message", typeof(RectTransform), typeof(CanvasGroup)).transform;
        message.SetParent(hud, false);
        Place(message, new Vector2(0.5f, 1), new Vector2(0, -180), new Vector2(1500, 90));
        message.pivot = new Vector2(0.5f, 0.5f);
        messageGroup = message.GetComponent<CanvasGroup>();
        messageGroup.alpha = 0f;
        messageChip = MakeFrame(message, Art ? Art.chip : null, ChipColor);
        messageChip.rectTransform.anchorMin = messageChip.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        messageText = MakeText(message, "", 52, TextAnchor.MiddleCenter, Ink);
        Stretch(messageText.rectTransform);
    }

    static UiArt Art => UiArt.Current;

    /// <summary>Sizes a centre- or left-anchored chip to its text plus padding.</summary>
    static void FitWidth(Image chip, Text text, float extra)
    {
        var rt = chip.rectTransform;
        rt.sizeDelta = new Vector2(Mathf.Min(text.preferredWidth, text.rectTransform.rect.width) + extra, rt.sizeDelta.y);
    }

    // ---------- HUD ----------

    public void SetClover(int value)
    {
        if (value == shownClover && cloverText.text != "") return;
        bool gained = value > shownClover;
        cloverCount?.Kill();
        cloverCount = DOTween.To(() => shownClover, v => { shownClover = v; SetCloverText(v); }, value, 0.35f)
            .SetLink(gameObject);
        if (cloverText.text == "") SetCloverText(value);

        var rt = cloverText.rectTransform;
        rt.DOKill(true);
        if (gained) rt.DOPunchScale(Vector3.one * 0.18f, 0.25f, 6, 0.6f).SetLink(gameObject);
    }

    string CloverLabel(int value) => cloverIcon ? value.ToString() : $"CLOVER  {value}";

    void SetCloverText(int value)
    {
        cloverText.text = CloverLabel(value);
        // The chip starts 24 px in; it reaches past the text by the same padding it has on the left.
        float textLeft = cloverText.rectTransform.anchoredPosition.x;
        var rt = cloverChip.rectTransform;
        rt.sizeDelta = new Vector2(textLeft - 24f + cloverText.preferredWidth + 36f, rt.sizeDelta.y);
    }

    /// <summary>World position of the clover counter, where flying clovers land.</summary>
    public Vector3 CloverIconPosition
    {
        get
        {
            var rt = cloverIcon ? cloverIcon.rectTransform : cloverText.rectTransform;
            var p = rt.position;
            p.z = 0f;
            return p;
        }
    }

    /// <summary>Small bump when a flying clover lands on the counter.</summary>
    public void BumpCloverIcon()
    {
        if (!cloverIcon) return;
        var rt = cloverIcon.rectTransform;
        rt.DOKill(true);
        rt.DOPunchScale(Vector3.one * 0.3f, 0.2f, 6, 0.6f).SetLink(gameObject);
    }

    public void SetLuck(float percent)
    {
        luckText.text = $"LUCK  {percent:0}%";
        var target = Mathf.Clamp01(percent / 100f);
        var color = percent >= 70 ? new Color(0.3f, 0.8f, 0.35f) : percent >= 40 ? new Color(0.95f, 0.75f, 0.2f) : Danger;

        luckTween?.Kill();
        var rt = luckFill.rectTransform;
        luckTween = DOTween.Sequence()
            .Append(DOTween.To(() => rt.anchorMax.x, x => rt.anchorMax = new Vector2(x, 1), target, 0.4f).SetEase(Ease.OutCubic))
            .Join(luckFill.DOColor(color, 0.4f))
            .SetLink(gameObject);
        luckText.rectTransform.DOKill(true);
        luckText.rectTransform.DOPunchScale(Vector3.one * 0.12f, 0.25f, 6, 0.6f).SetLink(gameObject);
    }

    public void SetSlot(string slotName, string place, float secondsLeft)
    {
        int s = Mathf.Max(0, Mathf.CeilToInt(secondsLeft));
        slotText.text = $"{slotName} - {place}   {s / 60}:{s % 60:00}";
        if (slotIcon)
        {
            slotIcon.sprite = Art.SlotIcon(slotName);
            slotIcon.enabled = slotIcon.sprite;
        }
        // With an icon: 24 pad + 64 icon + 16 gap on the left, 40 on the right (text shifted by SlotIconShift).
        FitWidth(slotChip, slotText, slotIcon && slotIcon.enabled ? 144f : 80f);

        // Last ten seconds: the timer turns red and throbs.
        bool warn = s <= 10 && s > 0;
        if (warn && s != lastTickSecond) Sfx.Play("tick", 0.35f, 1f, 0f);
        lastTickSecond = s;
        if (warn != timerWarned)
        {
            timerWarned = warn;
            slotText.rectTransform.DOKill(true);
            slotText.DOKill();
            slotText.color = warn ? Danger : Ink;
            if (warn)
                slotText.rectTransform.DOScale(1.08f, 0.5f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetLink(gameObject);
            else
                slotText.rectTransform.localScale = Vector3.one;
        }
    }

    public void ShowMessage(string text, float seconds)
    {
        if (messageRoutine != null) StopCoroutine(messageRoutine);
        messageRoutine = StartCoroutine(MessageRoutine(text, seconds));
    }

    IEnumerator MessageRoutine(string text, float seconds)
    {
        var rt = (RectTransform)messageGroup.transform;
        rt.DOKill();
        messageGroup.DOKill();
        messageText.text = text;
        float width = Mathf.Min(messageText.preferredWidth, rt.rect.width);
        messageChip.rectTransform.sizeDelta = new Vector2(width + 80f, Mathf.Max(rt.rect.height, messageText.preferredHeight + 30f));
        messageGroup.alpha = 0f;
        rt.localScale = Vector3.one * 0.6f;
        rt.DOScale(1f, 0.35f).SetEase(Ease.OutBack).SetLink(gameObject);
        messageGroup.DOFade(1f, 0.2f).SetLink(gameObject);

        yield return new WaitForSeconds(seconds);

        messageGroup.DOFade(0f, 0.25f).SetLink(gameObject);
        yield return new WaitForSeconds(0.25f);
        messageText.text = "";
        messageRoutine = null;
    }

    // ---------- Panels ----------

    public void ShowTitle(Action onStart)
    {
        var p = OpenPanel(new Vector2(1760, 900), -20);
        var title = MakeText(p, "JINX FAIRY", 120, TextAnchor.MiddleCenter, Mint);
        AddShadow(title);
        Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 300), new Vector2(1400, 160));
        title.rectTransform.DOScale(1.04f, 1.4f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(title.gameObject);
        title.rectTransform.localRotation = Quaternion.Euler(0, 0, -2f);
        title.rectTransform.DORotate(new Vector3(0, 0, 2f), 2.1f)
            .SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(title.gameObject);
        // The fairy and her oblivious human flank the title, bobbing out of step.
        if (Art && Art.titleFairy) TitleCharacter(p, Art.titleFairy, new Vector2(-640, 290), 8f, 0f);
        if (Art && Art.titleHero) TitleCharacter(p, Art.titleHero, new Vector2(640, 240), 6f, 0.45f);

        Place(MakeText(p, "Lucky Number jam prototype", 36, TextAnchor.MiddleCenter, Color.white).rectTransform,
            new Vector2(0.5f, 0.5f), new Vector2(0, 200), new Vector2(1400, 50));

        const string how =
            "You are the luck fairy (the cursor). Your human has no idea you exist.\n\n" +
            "A dotted line shows where they are about to look.\n" +
            "Block the JINX before the line reaches it:  CLICK  /  HOLD  /  DRAG  /  MASH\n\n" +
            "Do NOT block lucky signs (7:07, heads-up coin, $7.77) - let them be seen.\n" +
            "Click sparkles for clover, spend it at the Fairy's Rest between time slots.\n" +
            "Tonight's lottery ticket depends on your luck.";
        Place(MakeText(p, how, 34, TextAnchor.MiddleCenter, Color.white).rectTransform,
            new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(1600, 420));

        var start = MakeButton(p, "START THE DAY", () => { Sfx.UI("start"); ClosePanel(); onStart(); });
        Place((RectTransform)start.transform, new Vector2(0.5f, 0.5f), new Vector2(0, -380), new Vector2(460, 100));
        start.transform.DOScale(1.05f, 0.7f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(start.gameObject);

        StaggerIn(p);
    }

    /// <summary>
    /// A character on a panel at a whole number of canvas units per art pixel. The image bobs inside a
    /// holder, so the panel's stagger-in (which moves the holder) and the bob never fight.
    /// </summary>
    static void TitleCharacter(RectTransform panelRoot, Sprite sprite, Vector2 position, float unitsPerPixel, float phase)
    {
        var holder = (RectTransform)new GameObject("Character", typeof(RectTransform)).transform;
        holder.SetParent(panelRoot, false);
        var size = sprite.rect.size * unitsPerPixel;
        Place(holder, new Vector2(0.5f, 0.5f), position, size);
        var img = MakeImage(holder, Color.white);
        img.sprite = sprite;
        Stretch(img.rectTransform);
        img.rectTransform.DOAnchorPosY(14f, 0.9f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo)
            .SetDelay(phase).SetLink(img.gameObject);
    }

    /// <summary>A red grade stamp slams into the dashed circle at the right end of the lottery ticket.</summary>
    void StampGrade(RectTransform panelRoot, string grade)
    {
        var stamp = MakeImage(panelRoot, Color.white);
        stamp.sprite = Art.stamp;
        // Lands in the dashed circle at the ticket's right end (ticket px 113, 28).
        Place(stamp.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(294, TicketY - 24), Art.stamp.rect.size * 4f);
        var letter = MakeText(stamp.transform, grade, 78, TextAnchor.MiddleCenter, new Color(0.85f, 0.2f, 0.25f));
        Stretch(letter.rectTransform);
        var rt = stamp.rectTransform;
        rt.localScale = Vector3.one * 2.4f;
        rt.localRotation = Quaternion.Euler(0, 0, -14f);
        rt.DOScale(1f, 0.22f).SetEase(Ease.InQuad).SetLink(stamp.gameObject)
            .OnComplete(() => { Juice.Success(Vector3.zero); Sfx.Play("land", 0.9f, 0.7f, 0f); });
    }

    public void ShowShop(GameManager gm, Action onContinue)
    {
        var p = OpenPanel(new Vector2(1300, 980), 0);
        var heading = MakeText(p, "FAIRY'S REST", 84, TextAnchor.MiddleCenter, Mint);
        AddShadow(heading);
        Place(heading.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 400), new Vector2(1200, 110));
        var wallet = MakeText(p, "", 44, TextAnchor.MiddleCenter, Color.white);
        Place(wallet.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 310), new Vector2(1400, 60));

        var buttons = new Button[gm.Upgrades.Count];
        Action refresh = () =>
        {
            wallet.text = $"Clover: {gm.Clover}";
            for (int i = 0; i < buttons.Length; i++)
            {
                var u = gm.Upgrades[i];
                buttons[i].interactable = !u.owned && gm.Clover >= u.cost;
                buttons[i].GetComponentInChildren<Text>().text =
                    u.owned ? $"{u.name}  -  OWNED" : $"{u.name}  ({u.cost})  -  {u.description}";
            }
        };

        for (int i = 0; i < buttons.Length; i++)
        {
            var u = gm.Upgrades[i];
            int index = i;
            buttons[i] = MakeButton(p, "", () =>
            {
                if (!gm.TryBuy(u)) return;
                Sfx.UI("buy");
                refresh();
                var rt = (RectTransform)buttons[index].transform;
                rt.DOKill(true);
                rt.DOPunchScale(Vector3.one * 0.12f, 0.3f, 6, 0.6f).SetLink(rt.gameObject);
                buttons[index].image.DOColor(Gold, 0.1f).SetLoops(2, LoopType.Yoyo).SetLink(rt.gameObject);
                wallet.rectTransform.DOKill(true);
                wallet.rectTransform.DOPunchScale(Vector3.one * 0.2f, 0.25f, 6, 0.6f).SetLink(wallet.gameObject);
            });
            Place((RectTransform)buttons[i].transform, new Vector2(0.5f, 0.5f),
                new Vector2(0, 190 - i * 115), new Vector2(1100, 100));
            var upgradeIcon = Art ? Art.UpgradeIcon(u.id) : null;
            if (upgradeIcon)
            {
                // A dark icon slot at the button's left, centred on the face (clear of the bottom shade);
                // the label moves right of it.
                var label = buttons[i].GetComponentInChildren<Text>().rectTransform;
                var slot = MakeFrame(buttons[i].transform, Art.chip, new Color(0.24f, 0.22f, 0.32f));
                Place(slot.rectTransform, new Vector2(0, 0.5f), new Vector2(16, ButtonShade / 2f), new Vector2(64, 64));
                var icon = MakeImage(slot.transform, Color.white);
                icon.sprite = upgradeIcon;
                Place(icon.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, upgradeIcon.rect.size * 3f);
                label.offsetMin = new Vector2(96, label.offsetMin.y);
            }
        }
        refresh();

        Place((RectTransform)MakeButton(p, "CONTINUE", () => { ClosePanel(); onContinue(); }).transform,
            new Vector2(0.5f, 0.5f), new Vector2(0, -400), new Vector2(400, 100));

        StaggerIn(p);
    }

    public void ShowEnding(string numbers, string resultLine, string stats, string codex, string grade, Action onRestart)
    {
        var p = OpenPanel(new Vector2(1840, 1040), 5);

        // With the ticket art the numbers are written into its three cells and the text below moves down;
        // without it, the old floating gold digits. Ticket positions mirror Tools/Aseprite/ui_art.lua.
        bool ticket = Art && Art.ticket;
        float lowerShift = ticket ? -75f : 0f;
        var digitInk = ticket ? Ink : Gold;
        if (ticket)
        {
            var paper = MakeImage(p, Color.white);
            paper.sprite = Art.ticket;
            Place(paper.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, TicketY), Art.ticket.rect.size * TicketPixel);
            var band = MakeText(p, "TONIGHT'S LUCKY NUMBERS", 39, TextAnchor.MiddleCenter, Color.white);
            Place(band.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(69, TicketY + 102), new Vector2(580, 54));
        }
        else
        {
            Place(MakeText(p, "TONIGHT'S LOTTERY TICKET", 48, TextAnchor.MiddleCenter, Color.white).rectTransform,
                new Vector2(0.5f, 0.5f), new Vector2(0, 470), new Vector2(1400, 70));
        }

        // One Text per digit so each can roll and land on its own.
        var digits = new Text[3];
        for (int i = 0; i < 3; i++)
        {
            digits[i] = MakeText(p, "?", ticket ? 117 : 150, TextAnchor.MiddleCenter, digitInk);
            if (!ticket) AddShadow(digits[i]);
            var at = ticket ? new Vector2(TicketCells[i], TicketY - 24) : new Vector2((i - 1) * 180, 345);
            Place(digits[i].rectTransform, new Vector2(0.5f, 0.5f), at, ticket ? new Vector2(120, 150) : new Vector2(170, 180));
        }

        var result = MakeText(p, "", 52, TextAnchor.MiddleCenter, Mint);
        Place(result.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 220 + lowerShift), new Vector2(1600, 70));
        var statsText = MakeText(p, "", 38, TextAnchor.MiddleCenter, Color.white);
        Place(statsText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 150 + lowerShift), new Vector2(1600, 60));

        var codexColor = new Color(0.9f, 0.9f, 0.95f);
        var codexTitle = MakeText(p, "", 26, TextAnchor.UpperLeft, Gold);
        Place(codexTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-850, 90 + lowerShift), new Vector2(1700, 40));
        // A full day can list 30+ jinxes: two columns that shrink to fit inside the card.
        var codexColumns = new Text[2];
        for (int i = 0; i < 2; i++)
        {
            var column = MakeText(p, "", 26, TextAnchor.UpperLeft, codexColor);
            Place(column.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-850 + i * 870, 45 + lowerShift), new Vector2(830, 430 + lowerShift));
            column.rectTransform.pivot = new Vector2(0, 1);
            column.resizeTextForBestFit = true;
            column.resizeTextMaxSize = column.fontSize;
            column.resizeTextMinSize = Placeholder.PixelFont ? Placeholder.FontPixel : 14;
            column.verticalOverflow = VerticalWrapMode.Truncate;
            codexColumns[i] = column;
        }
        codexTitle.rectTransform.pivot = new Vector2(0, 1);

        var restart = MakeButton(p, "PLAY AGAIN", () => onRestart());
        Place((RectTransform)restart.transform, new Vector2(0.5f, 0.5f), new Vector2(0, -450), new Vector2(400, 90));
        restart.gameObject.SetActive(false);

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
                    digits[i].text = UnityEngine.Random.Range(0, 10).ToString();
                    Sfx.Play("tick", 0.3f, 1.5f, 0.1f);
                    float step = Mathf.Lerp(0.04f, 0.16f, t / spin);
                    t += step;
                    yield return new WaitForSeconds(step);
                }

                digits[i].text = numbers[i].ToString();
                var rt = digits[i].rectTransform;
                rt.localScale = Vector3.one * 1.6f;
                rt.DOScale(1f, 0.3f).SetEase(Ease.OutBounce).SetLink(rt.gameObject);
                if (grade == "C") digits[i].DOColor(Danger, 0.2f).SetLink(rt.gameObject);
                Juice.Success(Vector3.zero);
                Sfx.Play("land", 0.8f, grade == "C" ? 0.8f : 1f + 0.12f * i, 0f);
                yield return new WaitForSeconds(0.25f);
            }

            yield return new WaitForSeconds(0.4f);
            result.text = resultLine;
            Pop(result.rectTransform);
            if (ticket && Art.stamp) StampGrade(p, grade);

            switch (grade)
            {
                case "S": Sfx.Duck(2f); Sfx.Play("jackpot", 1f, 1f, 0f); break;
                case "A": Sfx.Play("lucky", 0.9f, 1f, 0f); break;
                case "B": Sfx.Play("oops", 0.6f, 1.1f, 0f); break;
                default: Sfx.Duck(2.5f); Sfx.Play("sad", 0.9f, 1f, 0f); break;
            }

            if (grade == "S")
            {
                Juice.Big();
                foreach (var d in digits)
                    d.DOColor(ticket ? JackpotInk : Mint, 0.15f).SetLoops(-1, LoopType.Yoyo).SetLink(d.gameObject);
                for (int i = 0; i < 6; i++)
                {
                    Juice.Burst(new Vector3(UnityEngine.Random.Range(-7f, 7f), UnityEngine.Random.Range(-1f, 4f)),
                        i % 2 == 0 ? Gold : Mint, 16, 2.2f, 0.3f, 200);
                    yield return new WaitForSeconds(0.15f);
                }
            }
            else if (grade == "C")
            {
                Juice.Big();
            }

            yield return new WaitForSeconds(0.3f);
            statsText.text = stats;
            Pop(statsText.rectTransform);
            yield return new WaitForSeconds(0.3f);

            var entries = codex.Replace("\r", "").TrimEnd().Split('\n');
            int half = (entries.Length + 1) / 2;
            codexTitle.text = "TODAY'S JINXES";
            codexColumns[0].text = string.Join("\n", entries, 0, half);
            codexColumns[1].text = string.Join("\n", entries, half, entries.Length - half);
            foreach (var t in new[] { codexTitle, codexColumns[0], codexColumns[1] })
            {
                var c = t.color;
                t.color = new Color(c.r, c.g, c.b, 0f);
                t.DOFade(1f, 0.6f).SetLink(t.gameObject);
            }
            yield return new WaitForSeconds(0.4f);

            restart.gameObject.SetActive(true);
            Pop((RectTransform)restart.transform);
        }
    }

    /// <summary>
    /// Dims the world and lays a framed card of <paramref name="cardSize"/> in the middle.
    /// Content is placed on the returned full-screen root, relative to the screen centre.
    /// </summary>
    RectTransform OpenPanel(Vector2 cardSize, float cardY)
    {
        ClosePanel();
        hudGroup.SetActive(false);
        bool framed = Art && Art.card;
        var img = MakeImage(root, framed ? Dim : PanelColor);
        img.raycastTarget = true; // swallow clicks so the world behind is not interactable
        Stretch(img.rectTransform);
        panel = img.gameObject;
        MenuOpen = true;

        if (framed)
        {
            var card = MakeFrame(img.transform, Art.card, Color.white);
            Place(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, cardY), cardSize);
        }

        var group = panel.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.DOFade(1f, 0.3f).SetLink(panel);
        return img.rectTransform;
    }

    void ClosePanel()
    {
        if (panel)
        {
            DOTween.Kill(panel);
            Destroy(panel);
        }
        panel = null;
        MenuOpen = false;
        hudGroup.SetActive(true);
    }

    void OnDestroy() => MenuOpen = false;

    /// <summary>Children of a freshly opened panel drop in one after another.</summary>
    static void StaggerIn(RectTransform panelRoot)
    {
        int i = 0;
        foreach (RectTransform child in panelRoot)
        {
            if (!child.gameObject.activeSelf) continue;
            var end = child.anchoredPosition;
            child.anchoredPosition = end + new Vector2(0, 40);
            child.DOAnchorPos(end, 0.4f).SetEase(Ease.OutBack).SetDelay(0.04f * i).SetLink(child.gameObject);
            i++;
        }
    }

    static void Pop(RectTransform rt)
    {
        rt.localScale = Vector3.one * 0.5f;
        rt.DOScale(1f, 0.35f).SetEase(Ease.OutBack).SetLink(rt.gameObject);
    }

    // ---------- Builders ----------

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static void Place(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
    }

    static Text MakeText(Transform parent, string content, int size, TextAnchor anchor, Color color)
    {
        var go = new GameObject("Text", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<Text>();
        t.font = Placeholder.Font;
        t.fontSize = Placeholder.SnapFontSize(size);
        t.alignment = anchor;
        t.color = color;
        t.text = content;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    static Image MakeImage(Transform parent, Color color)
    {
        var go = new GameObject("Image", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    /// <summary>A 9-slice frame drawn at the art's pixel size, or a flat box when there is no sprite.</summary>
    static Image MakeFrame(Transform parent, Sprite sprite, Color color)
    {
        var img = MakeImage(parent, color);
        if (sprite)
        {
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1f;
        }
        return img;
    }

    /// <summary>Hard drop shadow one font pixel down-right, for headings on the card.</summary>
    static void AddShadow(Text text)
    {
        var shadow = text.gameObject.AddComponent<Shadow>();
        float px = Placeholder.PixelFont ? text.fontSize / (float)Placeholder.FontPixel : 4f;
        shadow.effectDistance = new Vector2(px, -px);
        shadow.effectColor = new Color(0.1f, 0.08f, 0.14f, 1f);
    }

    static Button MakeButton(Transform parent, string label, Action onClick)
    {
        var img = MakeFrame(parent, Art ? Art.button : null, ButtonColor);
        img.raycastTarget = true;
        img.gameObject.name = "Button";
        var b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        b.onClick.AddListener(() => { Sfx.UI("ui_click", 0.7f); onClick(); });
        img.gameObject.AddComponent<ButtonJuice>();
        var t = MakeText(img.transform, label, 34, TextAnchor.MiddleCenter, Ink);
        Stretch(t.rectTransform);
        // Centre the label on the raised face, not on the face plus its bottom shade.
        if (Art && Art.button) t.rectTransform.offsetMin = new Vector2(0, ButtonShade);
        return b;
    }
}

/// <summary>Hover grows the button, press squashes it.</summary>
public class ButtonJuice : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    Button button;
    Transform art;

    void Awake() => button = GetComponent<Button>();

    // The label is created after this component, so look it up on Start.
    // Scaling the label only keeps the button's own scale tweens (idle pulse, purchase punch) independent.
    void Start() => art = transform.childCount > 0 ? transform.GetChild(0) : transform;

    bool Usable => button && button.interactable;

    public void OnPointerEnter(PointerEventData e)
    {
        if (!Usable) return;
        To(1.08f, 0.12f);
        Sfx.UI("ui_hover", 0.5f);
    }
    public void OnPointerExit(PointerEventData e) => To(1f, 0.12f);
    public void OnPointerDown(PointerEventData e) { if (Usable) To(0.92f, 0.06f); }
    public void OnPointerUp(PointerEventData e) => To(1f, 0.12f);

    void To(float scale, float time)
    {
        art.DOKill();
        art.DOScale(scale, time).SetEase(Ease.OutQuad).SetLink(gameObject);
    }
}
