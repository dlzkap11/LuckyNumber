using System;
using System.Collections;
using System.Collections.Generic;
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
    static readonly Color ListInk = new Color(0.9f, 0.9f, 0.95f);   // the night card's summary line
    const int NewPerRow = 7;         // night card: new jinx book entries per row (230 px each: the longest names fit on one line)
    const int NewMaxCards = 14;      // night card: two rows; more than this shows "+N more"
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

    /// <summary>
    /// True while a framed card (how-to, shop, ending) or the jinx book hides the world; world text should hold
    /// off (it draws above the UI so snores can drift over the title screen).
    /// </summary>
    public static bool CardOpen { get => cardOpen || bookOpen; private set => cardOpen = value; }
    static bool cardOpen;
    static bool bookOpen;   // the jinx book is its own layer, over the title or a night card

    /// <summary>The jinx book's tabs (set by GameManager). The JINX BOOK buttons only appear when it has pages.</summary>
    public CodexPage[] CodexPages { get; set; }
    bool HasCodex => CodexPages != null && CodexPages.Length > 0;
    GameObject codexLayer;
    RectTransform codexEntries;   // the open tab's entries, swapped when the tab changes
    Button[] codexTabs;
    int codexPage = -1;
    Coroutine messageRoutine;
    int shownClover;
    Tween cloverCount, luckTween;
    bool timerWarned;
    // What the slot chip currently shows (SetSlot is called every frame).
    int shownSecond = -1;
    string shownSlot, shownPlace;

    public void Build(Camera cam, Sprite cloverSprite)
    {
        cloverArt = cloverSprite;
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
            slotIcon.enabled = false; // until SetSlot gives it a sprite: an empty Image draws a white square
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

        BuildFever(hud);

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

    /// <param name="label">Shown on the chip, e.g. "MON MORNING".</param>
    /// <param name="slotName">The time slot's own name (e.g. "MORNING"), which picks the time-of-day icon.</param>
    public void SetSlot(string label, string slotName, string place, float secondsLeft)
    {
        int s = Mathf.Max(0, Mathf.CeilToInt(secondsLeft));
        // Called every frame: only rebuild the text and refit the chip when what it shows changes.
        if (s == shownSecond && label == shownSlot && place == shownPlace) return;
        bool newSecond = s != shownSecond;
        shownSecond = s;
        shownSlot = label;
        shownPlace = place;

        slotText.text = $"{label} - {place}   {s / 60}:{s % 60:00}";
        if (slotIcon)
        {
            slotIcon.sprite = Art.SlotIcon(slotName);
            slotIcon.enabled = slotIcon.sprite;
        }
        // With an icon: 24 pad + 64 icon + 16 gap on the left, 40 on the right (text shifted by SlotIconShift).
        FitWidth(slotChip, slotText, slotIcon && slotIcon.enabled ? 144f : 80f);

        // Last ten seconds: the timer turns red and throbs.
        bool warn = s <= 10 && s > 0;
        if (warn && newSecond) Sfx.Play("tick", Sfx.Level.Soft, 1f, 0f);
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

    // ---------- Fever Time ----------

    static readonly Color FeverInk = new Color(0.95f, 0.45f, 0.05f);
    static readonly Color FeverGlow = new Color(1f, 0.82f, 0.25f, 0.55f);
    GameObject feverLayer;
    CanvasGroup feverGlow;
    Image feverFill;

    /// <summary>A golden glow around the screen edges and a time bar under the clock, hidden until a fever.</summary>
    void BuildFever(RectTransform hud)
    {
        var layer = (RectTransform)new GameObject("Fever", typeof(RectTransform)).transform;
        layer.SetParent(hud, false);
        layer.SetAsFirstSibling(); // behind the HUD chips
        Stretch(layer);
        feverLayer = layer.gameObject;

        var glow = (RectTransform)new GameObject("Glow", typeof(RectTransform), typeof(CanvasGroup)).transform;
        glow.SetParent(layer, false);
        Stretch(glow);
        feverGlow = glow.GetComponent<CanvasGroup>();
        feverGlow.blocksRaycasts = false;
        // Two bands per edge: a wide faint one and a narrow bright one, for a soft glow without a gradient sprite.
        foreach (var (thickness, alpha) in new[] { (56f, 0.35f), (20f, 1f) })
        {
            var c = FeverGlow;
            c.a *= alpha;
            Edge(glow, c, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -thickness), Vector2.zero);
            Edge(glow, c, new Vector2(0, 0), new Vector2(1, 0), Vector2.zero, new Vector2(0, thickness));
            Edge(glow, c, new Vector2(0, 0), new Vector2(0, 1), Vector2.zero, new Vector2(thickness, 0));
            Edge(glow, c, new Vector2(1, 0), new Vector2(1, 1), new Vector2(-thickness, 0), Vector2.zero);
        }

        // Time bar just under the clock chip.
        var back = MakeFrame(layer, Art ? Art.bar : null, new Color(0, 0, 0, 0.45f));
        if (Art && Art.bar) back.color = Color.white;
        Place(back.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -106), new Vector2(440, 6 * ArtPixel));
        var inner = (RectTransform)new GameObject("Inner", typeof(RectTransform)).transform;
        inner.SetParent(back.transform, false);
        Stretch(inner);
        if (Art && Art.bar) inner.offsetMin = new Vector2(2 * ArtPixel, 2 * ArtPixel);
        if (Art && Art.bar) inner.offsetMax = -inner.offsetMin;
        feverFill = Art && Art.barFill ? MakeFrame(inner, Art.barFill, FeverInk) : MakeImage(inner, FeverInk);
        feverFill.rectTransform.anchorMin = Vector2.zero;
        feverFill.rectTransform.anchorMax = Vector2.one;
        feverFill.rectTransform.offsetMin = feverFill.rectTransform.offsetMax = Vector2.zero;

        feverLayer.SetActive(false);
    }

    static void Edge(Transform parent, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        var rt = MakeImage(parent, color).rectTransform;
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;
    }

    /// <summary>Fever Time begins: the screen edges glow and the clock chip turns into the fever timer.</summary>
    public void ShowFever()
    {
        feverLayer.SetActive(true);
        feverGlow.DOKill();
        feverGlow.alpha = 0f;
        feverGlow.DOFade(1f, 0.25f).SetLink(gameObject)
            .OnComplete(() => feverGlow.DOFade(0.45f, 0.35f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(gameObject));

        var rt = slotText.rectTransform;
        rt.DOKill(true);
        slotText.DOKill();
        rt.localScale = Vector3.one;
        slotText.color = FeverInk;
        rt.DOScale(1.08f, 0.3f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetLink(gameObject);
        slotChip.rectTransform.DOKill(true);
        slotChip.rectTransform.DOPunchScale(Vector3.one * 0.15f, 0.35f, 6, 0.6f).SetLink(gameObject);
    }

    /// <summary>Called every frame during Fever Time.</summary>
    public void SetFever(float secondsLeft, float total)
    {
        slotText.text = $"FEVER TIME!   {secondsLeft:0.0}";
        FitWidth(slotChip, slotText, slotIcon && slotIcon.enabled ? 144f : 80f);
        feverFill.rectTransform.anchorMax = new Vector2(total > 0f ? Mathf.Clamp01(secondsLeft / total) : 0f, 1f);
    }

    /// <summary>Fever Time is over: back to the slot clock (SetSlot redraws it on the next frame).</summary>
    public void HideFever()
    {
        feverGlow.DOKill();
        feverLayer.SetActive(false);
        var rt = slotText.rectTransform;
        rt.DOKill(true);
        rt.localScale = Vector3.one;
        slotText.color = Ink;
        timerWarned = false;
        shownSecond = -1;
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

    // Title layout: the sleeping human and their bed fill the left of the bedroom, so the logo and the
    // menu stack in a column on the right.
    const float TitleColumnX = 470f;
    const float LogoPixel = 7f;   // canvas units per logo pixel
    static readonly Color TitleTint = new Color(0.12f, 0.1f, 0.25f, 0.38f);   // pre-dawn blue over the bedroom
    static readonly Color SecondaryButton = new Color(1f, 0.93f, 0.78f);
    Sprite cloverArt;

    /// <summary>
    /// Title screen over the live bedroom (staged by GameManager with the human still asleep): logo, tagline,
    /// START THE DAY and HOW TO PLAY, with clovers drifting up in the background.
    /// </summary>
    public void ShowTitle(Action onStart)
    {
        var p = OpenScreen(TitleTint);

        // Clovers float up behind everything else on the screen.
        var drift = (RectTransform)new GameObject("Drift", typeof(RectTransform)).transform;
        drift.SetParent(p, false);
        Stretch(drift);

        var logo = TitleLogo(p);
        if (Art && Art.titleFairy) TitleCharacter(p, Art.titleFairy, new Vector2(TitleColumnX - 330, 380), 6f, 0f);

        var tagline = MakeText(p, "Keep your human lucky, all day long.", 40, TextAnchor.MiddleCenter, Color.white);
        AddShadow(tagline);
        Place(tagline.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(TitleColumnX, 20), new Vector2(900, 60));

        bool started = false;
        Button start = null, howTo = null, book = null;
        start = MakeButton(p, "START THE DAY", () =>
        {
            if (started) return;
            started = true;
            start.interactable = howTo.interactable = false;
            if (book) book.interactable = false;
            Sfx.UI("start", Sfx.Level.Event);
            // Fade the title away over the bedroom, then the human wakes up in it.
            var group = panel.GetComponent<CanvasGroup>();
            group.DOKill();
            group.DOFade(0f, 0.35f).SetLink(panel).OnComplete(() => { ClosePanel(); onStart(); });
        });
        Place((RectTransform)start.transform, new Vector2(0.5f, 0.5f), new Vector2(TitleColumnX, -110), new Vector2(560, 116));
        start.GetComponentInChildren<Text>().fontSize = Placeholder.SnapFontSize(48);
        start.transform.DOScale(1.04f, 0.8f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(start.gameObject);

        howTo = MakeButton(p, "HOW TO PLAY", () => ShowHowTo(onStart));
        howTo.image.color = SecondaryButton;
        Place((RectTransform)howTo.transform, new Vector2(0.5f, 0.5f), new Vector2(TitleColumnX, -240), new Vector2(420, 96));

        if (HasCodex)
        {
            book = MakeButton(p, "JINX BOOK", ShowCodex);
            book.image.color = SecondaryButton;
            Place((RectTransform)book.transform, new Vector2(0.5f, 0.5f), new Vector2(TitleColumnX, -352), new Vector2(420, 96));
        }

        StaggerIn(p);
        logo.DOScale(1.025f, 1.5f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(logo.gameObject);
        StartCoroutine(DriftClovers(drift));
    }

    /// <summary>The pixel logo (or a text fallback), gently tilting inside a holder the stagger-in can move.</summary>
    RectTransform TitleLogo(RectTransform panelRoot)
    {
        var holder = (RectTransform)new GameObject("Logo", typeof(RectTransform)).transform;
        holder.SetParent(panelRoot, false);
        RectTransform inner;
        if (Art && Art.logo)
        {
            Place(holder, new Vector2(0.5f, 0.5f), new Vector2(TitleColumnX, 250), Art.logo.rect.size * LogoPixel);
            var img = MakeImage(holder, Color.white);
            img.sprite = Art.logo;
            inner = img.rectTransform;
        }
        else
        {
            Place(holder, new Vector2(0.5f, 0.5f), new Vector2(TitleColumnX, 250), new Vector2(900, 300));
            var text = MakeText(holder, "JINX\nFAIRY", 140, TextAnchor.MiddleCenter, Mint);
            AddShadow(text);
            inner = text.rectTransform;
        }
        Stretch(inner);
        inner.localRotation = Quaternion.Euler(0, 0, -1.5f);
        inner.DORotate(new Vector3(0, 0, 1.5f), 2.4f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo)
            .SetLink(inner.gameObject);
        return inner;
    }

    /// <summary>Clover leaves rise and sway across the title until it closes.</summary>
    IEnumerator DriftClovers(RectTransform layer)
    {
        if (!cloverArt) yield break;
        while (layer)
        {
            var img = MakeImage(layer, new Color(1f, 1f, 1f, 0f));
            img.sprite = cloverArt;
            var rt = img.rectTransform;
            float size = cloverArt.rect.width * UnityEngine.Random.Range(2, 4);   // 2-3 canvas units per pixel
            float x = UnityEngine.Random.Range(-900f, 900f);
            Place(rt, new Vector2(0.5f, 0.5f), new Vector2(x, -600f), new Vector2(size, size));
            float time = UnityEngine.Random.Range(7f, 11f);
            DOTween.Sequence().SetLink(img.gameObject)
                .Append(rt.DOAnchorPosY(600f, time).SetEase(Ease.Linear))
                .Join(rt.DOAnchorPosX(x + UnityEngine.Random.Range(-140f, 140f), time).SetEase(Ease.InOutSine))
                .Join(rt.DORotate(new Vector3(0, 0, UnityEngine.Random.Range(-200f, 200f)), time, RotateMode.FastBeyond360))
                .Join(img.DOFade(0.55f, 1.5f))
                .Insert(time - 1.5f, img.DOFade(0f, 1.5f))
                .OnComplete(() => Destroy(img.gameObject));
            yield return new WaitForSeconds(UnityEngine.Random.Range(0.6f, 1.2f));
        }
    }

    /// <summary>The rules, as a card with an illustrated row per idea. GOT IT goes back to the title.</summary>
    void ShowHowTo(Action onStart)
    {
        var p = OpenPanel(new Vector2(1500, 940), 0);
        var heading = MakeText(p, "HOW TO PLAY", 78, TextAnchor.MiddleCenter, Mint);
        AddShadow(heading);
        Place(heading.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 375), new Vector2(1200, 100));

        HowToRow(p, 240, Art ? Art.titleFairy : null,
            "You are the luck fairy: the cursor. Your human has no idea you exist.");
        var gazeRow = HowToRow(p, 100, Art ? Art.titleHero : null,
            "A dotted line shows where they are about to look.\nBlock the JINX before the line gets there:");
        VerbChips(p, new Vector2(gazeRow.x, 8));
        HowToRow(p, -125, cloverArt,
            "Let LUCKY signs be seen - never block them.\nClick sparkles for clover and spend it at the Fairy's Rest.");
        HowToRow(p, -262, Art ? Art.iconLuck : null,
            "The luckier their day, the better tonight's lottery ticket.");

        var back = MakeButton(p, "GOT IT", () => ShowTitle(onStart));
        Place((RectTransform)back.transform, new Vector2(0.5f, 0.5f), new Vector2(0, -385), new Vector2(360, 100));
        // The rules card has ~20 pieces: a quicker cascade so the last row lands in about half a second.
        StaggerIn(p, 0.25f, 0.015f);
    }

    /// <summary>One rule: an icon on the left and the text beside it. Returns the text's left edge.</summary>
    static Vector2 HowToRow(RectTransform panelRoot, float y, Sprite icon, string text)
    {
        const float IconX = -560f, TextX = -460f;
        if (icon)
        {
            var img = MakeImage(panelRoot, Color.white);
            img.sprite = icon;
            img.preserveAspect = true;
            // Whole canvas units per art pixel, sized so the icon fits a 100-unit slot.
            float scale = Mathf.Max(1f, Mathf.Floor(100f / Mathf.Max(icon.rect.width, icon.rect.height)));
            Place(img.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(IconX, y), icon.rect.size * scale);
        }
        var t = MakeText(panelRoot, text, 36, TextAnchor.MiddleLeft, Color.white);
        Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(TextX + 550f, y), new Vector2(1100, 110));
        return new Vector2(TextX, y);
    }

    /// <summary>CLICK / HOLD / DRAG / MASH on chips, coloured like the hints over the jinxes.</summary>
    static void VerbChips(RectTransform panelRoot, Vector2 left)
    {
        var verbs = new[] { "CLICK", "HOLD", "DRAG", "MASH" };
        var colors = new[]
        {
            new Color(0.16f, 0.42f, 0.55f), new Color(0.7f, 0.2f, 0.27f),
            new Color(0.5f, 0.3f, 0.14f), new Color(0.33f, 0.27f, 0.62f),
        };
        for (int i = 0; i < verbs.Length; i++)
        {
            var chip = MakeFrame(panelRoot, Art ? Art.chip : null, ChipColor);
            var rt = chip.rectTransform;
            Place(rt, new Vector2(0.5f, 0.5f), new Vector2(left.x + 90f + i * 200f, left.y), new Vector2(180, 64));
            var t = MakeText(chip.transform, verbs[i], 39, TextAnchor.MiddleCenter, colors[i]);
            Stretch(t.rectTransform);
        }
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
            .OnComplete(() => { Juice.Success(Vector3.zero); Sfx.Play("land", Sfx.Level.Feedback, 0.7f, 0f); });
    }

    /// <summary>
    /// The Fairy's Rest between time slots: the items on offer this visit (picked by GameManager), each bought with
    /// clover, at most once per visit. A bought item stays in its row as OWNED / BOUGHT / UPGRADED until the shop closes.
    /// </summary>
    public void ShowShop(GameManager gm, IList<Upgrade> offers, Action onContinue)
    {
        var p = OpenPanel(new Vector2(1300, 980), 0);
        var heading = MakeText(p, "FAIRY'S REST", 84, TextAnchor.MiddleCenter, Mint);
        AddShadow(heading);
        Place(heading.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 400), new Vector2(1200, 110));
        var wallet = MakeText(p, "", 44, TextAnchor.MiddleCenter, Color.white);
        Place(wallet.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 310), new Vector2(1400, 60));

        if (offers.Count == 0)
        {
            var empty = MakeText(p, "Nothing for sale right now.\nEvery upgrade is yours and your items are still working.",
                34, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.7f));
            Place(empty.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(1100, 160));
        }

        var buttons = new Button[offers.Count];
        // One purchase per item per visit: a leveled upgrade bought here waits for the next rest to level again.
        var boughtHere = new HashSet<Upgrade>();
        Action refresh = () =>
        {
            wallet.text = $"Clover: {gm.Clover}";
            for (int i = 0; i < buttons.Length; i++)
            {
                var u = offers[i];
                bool bought = u.owned || (u.consumable && gm.IsActive(u)) || boughtHere.Contains(u);
                buttons[i].interactable = !bought && gm.Clover >= u.Price;
                string label;
                if (!bought)
                    label = $"{(u.Leveled ? $"{u.name} Lv{u.level + 1}" : u.name)}  ({u.Price})  -  {u.description}";
                else if (u.Leveled)
                    label = $"{u.name} Lv{u.level}  -  {(u.owned ? "MAX" : "UPGRADED")}";
                else
                    label = $"{u.name}  -  {(u.consumable ? "BOUGHT" : "OWNED")}";
                buttons[i].GetComponentInChildren<Text>().text = label;
            }
        };

        for (int i = 0; i < buttons.Length; i++)
        {
            var u = offers[i];
            int index = i;
            buttons[i] = MakeButton(p, "", () =>
            {
                if (boughtHere.Contains(u) || !gm.TryBuy(u)) return;
                boughtHere.Add(u);
                Sfx.UI("buy", Sfx.Level.Event);
                refresh();
                var rt = (RectTransform)buttons[index].transform;
                rt.DOKill(true);
                rt.DOPunchScale(Vector3.one * 0.12f, 0.3f, 6, 0.6f).SetLink(rt.gameObject);
                buttons[index].image.DOColor(Gold, 0.1f).SetLoops(2, LoopType.Yoyo).SetLink(rt.gameObject);
                wallet.rectTransform.DOKill(true);
                wallet.rectTransform.DOPunchScale(Vector3.one * 0.2f, 0.25f, 6, 0.6f).SetLink(wallet.gameObject);
            });
            // Up to three rows, centred between the wallet and CONTINUE.
            Place((RectTransform)buttons[i].transform, new Vector2(0.5f, 0.5f),
                new Vector2(0, -20 + (buttons.Length - 1) * 65f - i * 130), new Vector2(1100, 110));
            var upgradeIcon = u.icon ? u.icon : Art ? Art.UpgradeIcon(u.id) : null;
            if (upgradeIcon && Art)
            {
                // A dark icon slot at the button's left, centred on the face (clear of the bottom shade);
                // the label moves right of it. Pictures larger than the UI icons are scaled down to fit.
                var label = buttons[i].GetComponentInChildren<Text>().rectTransform;
                var slot = MakeFrame(buttons[i].transform, Art.chip, new Color(0.24f, 0.22f, 0.32f));
                Place(slot.rectTransform, new Vector2(0, 0.5f), new Vector2(16, ButtonShade / 2f), new Vector2(64, 64));
                var icon = MakeImage(slot.transform, Color.white);
                icon.sprite = upgradeIcon;
                icon.preserveAspect = true;
                float scale = Mathf.Min(3f, 52f / Mathf.Max(upgradeIcon.rect.width, upgradeIcon.rect.height));
                Place(icon.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, upgradeIcon.rect.size * scale);
                label.offsetMin = new Vector2(96, label.offsetMin.y);
            }
        }
        refresh();

        Place((RectTransform)MakeButton(p, "CONTINUE", () => { ClosePanel(); onContinue(); }).transform,
            new Vector2(0.5f, 0.5f), new Vector2(0, -400), new Vector2(400, 100));

        StaggerIn(p);
    }

    /// <summary>
    /// A night's lottery: the ticket rolls, the grade stamps, then the day's stats and jinxes appear.
    /// </summary>
    /// <param name="heading">Ticket band, e.g. "MONDAY NIGHT'S DRAW" or "THIS WEEK'S BIG DRAW".</param>
    /// <param name="met">The jinxes and lucky signs met today (counted in the summary line).</param>
    /// <param name="fresh">Those of them that joined the jinx book today, in order: shown as cards. May be null.</param>
    /// <param name="bookLine">Jinx book progress at the end of the summary line, e.g. "Jinx book 21/33".</param>
    /// <param name="buttonLabel">"ON TO WEDNESDAY", or "PLAY AGAIN" on the last night.</param>
    public void ShowEnding(string numbers, string resultLine, string stats, IList<JinxData> met,
        IList<JinxData> fresh, string grade, string heading, string bookLine, string buttonLabel, Action onButton)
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
            var band = MakeText(p, heading, 39, TextAnchor.MiddleCenter, Color.white);
            Place(band.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(69, TicketY + 102), new Vector2(580, 54));
        }
        else
        {
            Place(MakeText(p, heading, 48, TextAnchor.MiddleCenter, Color.white).rectTransform,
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

        // Only what joined the jinx book today, each with its picture and name. Everything met today is
        // summed up in one line; the full list and what each one means are in the book.
        int newCount = fresh != null ? fresh.Count : 0;
        var newHeading = MakeText(p, newCount > 0 ? $"NEW IN THE JINX BOOK  {newCount}" : "Nothing new for the jinx book today.",
            39, TextAnchor.MiddleCenter, newCount > 0 ? Gold : new Color(1f, 1f, 1f, 0.6f));
        // Bottom kept clear of the stats and the summary line; the buttons sit higher than they used to, so the
        // card has as much room under them as above the ticket.
        float newTop = 110 + lowerShift, newBottom = -305f;
        const float HeadingH = 50f;
        Place(newHeading.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, (newTop + newBottom) / 2f), new Vector2(1600, 50));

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
        foreach (var j in met) if (j) { if (j.isLucky) luckyMet++; else jinxMet++; }
        string summary = $"Today: <color=#FFE659>{luckyMet} lucky sign{(luckyMet == 1 ? "" : "s")}</color>, " +
                         $"<color=#FF8C80>{jinxMet} jinx{(jinxMet == 1 ? "" : "es")}</color>";
        if (!string.IsNullOrEmpty(bookLine)) summary += $"   -   {bookLine}";
        var summaryText = MakeText(p, summary, 26, TextAnchor.MiddleCenter, ListInk);
        Place(summaryText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -338), new Vector2(1600, 40));
        newHeading.color = new Color(newHeading.color.r, newHeading.color.g, newHeading.color.b, 0f);
        summaryText.color = new Color(summaryText.color.r, summaryText.color.g, summaryText.color.b, 0f);

        // The next day (or PLAY AGAIN), with the jinx book beside it.
        bool pressed = false;
        var restart = MakeButton(p, buttonLabel, () =>
        {
            if (pressed) return;
            pressed = true;
            onButton();
        });
        float buttonX = HasCodex ? 230f : 0f;
        Place((RectTransform)restart.transform, new Vector2(0.5f, 0.5f), new Vector2(buttonX, -412), new Vector2(420, 90));
        restart.gameObject.SetActive(false);
        Button book = null;
        if (HasCodex)
        {
            book = MakeButton(p, "JINX BOOK", ShowCodex);
            book.image.color = SecondaryButton;
            Place((RectTransform)book.transform, new Vector2(0.5f, 0.5f), new Vector2(-buttonX, -412), new Vector2(420, 90));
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
                    digits[i].text = UnityEngine.Random.Range(0, 10).ToString();
                    Sfx.Play("tick", Sfx.Level.Faint, 1.5f, 0.1f);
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
                Sfx.Play("land", Sfx.Level.Feedback, grade == "C" ? 0.8f : 1f + 0.12f * i, 0f);
                yield return new WaitForSeconds(0.25f);
            }

            yield return new WaitForSeconds(0.4f);
            result.text = resultLine;
            Pop(result.rectTransform);
            if (ticket && Art.stamp) StampGrade(p, grade);

            switch (grade)
            {
                case "S": Sfx.Duck(2f); Sfx.Play("jackpot", Sfx.Level.Big, 1f, 0f); break;
                case "A": Sfx.Play("lucky", Sfx.Level.Event, 1f, 0f); break;
                case "B": Sfx.Play("oops", Sfx.Level.Feedback, 1.1f, 0f); break;
                default: Sfx.Duck(2.5f); Sfx.Play("sad", Sfx.Level.Event, 1f, 0f); break;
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

    /// <summary>
    /// A new morning's card over the sleeping bedroom: which day it is and what changes today.
    /// </summary>
    public void ShowDayIntro(int dayNumber, int dayCount, string dayName, string intro, Action onStart)
    {
        var p = OpenPanel(new Vector2(1300, 760), 0);

        var counter = MakeText(p, $"DAY {dayNumber} OF {dayCount}", 39, TextAnchor.MiddleCenter, Gold);
        Place(counter.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 270), new Vector2(1100, 60));

        bool unlucky = dayName.Contains("13");
        var heading = MakeText(p, dayName, 91, TextAnchor.MiddleCenter, unlucky ? Danger : Mint);
        AddShadow(heading);
        Place(heading.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 170), new Vector2(1200, 130));

        var body = MakeText(p, intro, 39, TextAnchor.MiddleCenter, Color.white);
        Place(body.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -15), new Vector2(1150, 220));

        bool started = false;
        var start = MakeButton(p, "START THE DAY", () =>
        {
            if (started) return;
            started = true;
            Sfx.UI("start", Sfx.Level.Event);
            ClosePanel();
            onStart();
        });
        Place((RectTransform)start.transform, new Vector2(0.5f, 0.5f), new Vector2(0, -250), new Vector2(520, 110));
        start.transform.DOScale(1.04f, 0.8f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(start.gameObject);

        StaggerIn(p);
        if (unlucky)
        {
            heading.rectTransform.DOShakeAnchorPos(0.6f, 10f, 20).SetDelay(0.5f).SetLink(heading.gameObject);
            // The sting lands with the shake.
            DOVirtual.DelayedCall(0.5f, () => Sfx.Play("ominous", Sfx.Level.Big, 1f, 0f)).SetLink(heading.gameObject);
        }
        else Sfx.Play("morning", Sfx.Level.Big, 1f, 0f);
    }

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
            Place(card.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1840, 1040));
        }

        // Heading with the overall count.
        var all = new System.Collections.Generic.List<JinxData>();
        foreach (var pg in CodexPages) foreach (var j in pg.entries) if (!all.Contains(j)) all.Add(j);
        var heading = MakeText(p, $"JINX BOOK   {Codex.CountFound(all)} / {all.Count}", 78, TextAnchor.MiddleCenter, Mint);
        AddShadow(heading);
        Place(heading.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 425), new Vector2(1600, 100));

        // One tab per time slot; the open one is gold.
        codexTabs = new Button[CodexPages.Length];
        for (int i = 0; i < CodexPages.Length; i++)
        {
            int index = i;
            var tab = MakeButton(p, $"{CodexPages[i].title}  {Codex.CountFound(CodexPages[i].entries)}/{CodexPages[i].entries.Count}",
                () => ShowCodexPage(index));
            // The open tab is made non-interactable; keep it looking the same instead of greyed out.
            var colors = tab.colors;
            colors.disabledColor = colors.normalColor;
            tab.colors = colors;
            float x = (i - (CodexPages.Length - 1) / 2f) * 440f;
            Place((RectTransform)tab.transform, new Vector2(0.5f, 0.5f), new Vector2(x, 320), new Vector2(420, 84));
            codexTabs[i] = tab;
        }

        var close = MakeButton(p, "CLOSE", () =>
        {
            Sfx.Play("page", Sfx.Level.Feedback, 0.8f, 0.05f, Sfx.Bus.UI);
            if (codexLayer) Destroy(codexLayer);
            codexLayer = null;
            bookOpen = false;
        });
        Place((RectTransform)close.transform, new Vector2(0.5f, 0.5f), new Vector2(0, -440), new Vector2(360, 90));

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

    /// <summary>
    /// The night card's tile for a jinx new to the book: its picture over its name, gold for a lucky sign and
    /// red for a jinx. Starts hidden; Reveal shows it.
    /// </summary>
    static RectTransform NewCard(RectTransform parent, JinxData jinx, Vector2 at, Vector2 cell, float icon)
    {
        var tile = CardTile(parent, at, cell);
        var slot = MakeFrame(tile, Art ? Art.chip : null, jinx.isLucky ? new Color(0.24f, 0.34f, 0.26f) : new Color(0.36f, 0.22f, 0.26f));
        Place(slot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, cell.y / 2f - 4f - icon / 2f), new Vector2(icon, icon));
        if (jinx.sprite)
        {
            var picture = MakeImage(slot.transform, Color.white);
            picture.sprite = jinx.sprite;
            picture.preserveAspect = true;
            Place(picture.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(icon - 16f, icon - 16f));
        }
        else
        {
            Stretch(MakeText(slot.transform, "!", 39, TextAnchor.MiddleCenter, Gold).rectTransform);
        }
        CardName(tile, jinx.displayName, jinx.isLucky ? Gold : new Color(1f, 0.55f, 0.5f), cell, icon);
        return tile;
    }

    /// <summary>The last night-card tile when there are more new entries than fit: "+N more" in the book.</summary>
    static RectTransform MoreCard(RectTransform parent, int more, Vector2 at, Vector2 cell, float icon)
    {
        var tile = CardTile(parent, at, cell);
        var slot = MakeFrame(tile, Art ? Art.chip : null, new Color(0.24f, 0.22f, 0.32f));
        Place(slot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, cell.y / 2f - 4f - icon / 2f), new Vector2(icon, icon));
        Stretch(MakeText(slot.transform, $"+{more}", 39, TextAnchor.MiddleCenter, Gold).rectTransform);
        CardName(tile, "more in the JINX BOOK", ListInk, cell, icon);
        return tile;
    }

    static RectTransform CardTile(RectTransform parent, Vector2 at, Vector2 cell)
    {
        var tile = (RectTransform)new GameObject("NewCard", typeof(RectTransform)).transform;
        tile.SetParent(parent, false);
        Place(tile, new Vector2(0.5f, 0.5f), at, cell);
        tile.gameObject.SetActive(false);
        return tile;
    }

    /// <summary>A tile's name under its picture: one line, shrinking only if a long name would wrap.</summary>
    static void CardName(RectTransform tile, string name, Color color, Vector2 cell, float icon)
    {
        var label = MakeText(tile, name, 26, TextAnchor.UpperCenter, color);
        Place(label.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, cell.y / 2f - 4f - icon - 8f - 18f), new Vector2(cell.x - 10f, 36f));
        label.resizeTextForBestFit = true;
        label.resizeTextMaxSize = label.fontSize;
        label.resizeTextMinSize = Placeholder.PixelFont ? Placeholder.FontPixel : 14;
        label.verticalOverflow = VerticalWrapMode.Truncate;
    }

    /// <summary>One line of the book: the jinx's picture, its name and where the superstition comes from.</summary>
    static void CodexEntry(RectTransform parent, JinxData jinx, Vector2 left, float height)
    {
        bool found = Codex.IsFound(jinx);
        float iconSize = Mathf.Min(84f, height - 12f);

        var slot = MakeFrame(parent, Art ? Art.chip : null, new Color(0.24f, 0.22f, 0.32f));
        Place(slot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(left.x + iconSize / 2f, left.y), new Vector2(iconSize, iconSize));
        if (jinx.sprite)
        {
            var icon = MakeImage(slot.transform, found ? Color.white : new Color(0f, 0f, 0f, 0.75f));
            icon.sprite = jinx.sprite;
            icon.preserveAspect = true;
            Place(icon.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(iconSize - 14f, iconSize - 14f));
        }
        else
        {
            var mark = MakeText(slot.transform, found ? "!" : "?", 39, TextAnchor.MiddleCenter, found ? Gold : Color.white);
            Stretch(mark.rectTransform);
        }

        float textX = left.x + iconSize + 18f;
        const float TextWidth = 740f;
        string name = found ? jinx.displayName : "???";
        var nameColor = !found ? new Color(1f, 1f, 1f, 0.5f) : jinx.isLucky ? Gold : Color.white;
        var title = MakeText(parent, found && jinx.isLucky ? $"{name}  (LUCKY)" : name, 30, TextAnchor.LowerLeft, nameColor);
        Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(textX + TextWidth / 2f, left.y + height * 0.2f), new Vector2(TextWidth, height * 0.42f));

        var detail = MakeText(parent, found ? $"{jinx.origin} - {jinx.codexLine}" : "Not met yet.", 26, TextAnchor.UpperLeft,
            new Color(0.88f, 0.88f, 0.94f, found ? 1f : 0.45f));
        Place(detail.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(textX + TextWidth / 2f, left.y - height * 0.22f), new Vector2(TextWidth, height * 0.5f));
        detail.resizeTextForBestFit = true;
        detail.resizeTextMaxSize = detail.fontSize;
        detail.resizeTextMinSize = Placeholder.PixelFont ? Placeholder.FontPixel : 14;
        detail.verticalOverflow = VerticalWrapMode.Truncate;
    }

    /// <summary>
    /// Dims the world and lays a framed card of <paramref name="cardSize"/> in the middle.
    /// Content is placed on the returned full-screen root, relative to the screen centre.
    /// </summary>
    RectTransform OpenPanel(Vector2 cardSize, float cardY)
    {
        bool framed = Art && Art.card;
        var rt = OpenScreen(framed ? Dim : PanelColor);
        if (framed)
        {
            var card = MakeFrame(rt, Art.card, Color.white);
            Place(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, cardY), cardSize);
        }
        CardOpen = true;
        return rt;
    }

    /// <summary>A full-screen menu layer tinted with <paramref name="tint"/>; hides the HUD and blocks the world.</summary>
    RectTransform OpenScreen(Color tint)
    {
        ClosePanel();
        hudGroup.SetActive(false);
        var img = MakeImage(root, tint);
        img.raycastTarget = true; // swallow clicks so the world behind is not interactable
        Stretch(img.rectTransform);
        panel = img.gameObject;
        MenuOpen = true;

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
        if (codexLayer) Destroy(codexLayer);
        codexLayer = null;
        bookOpen = false;
        MenuOpen = CardOpen = false;
        hudGroup.SetActive(true);
    }

    void OnDestroy()
    {
        MenuOpen = CardOpen = false;
        bookOpen = false;
    }

    /// <summary>Children of a freshly opened panel drop in one after another.</summary>
    static void StaggerIn(RectTransform panelRoot, float duration = 0.4f, float step = 0.04f)
    {
        int i = 0;
        foreach (RectTransform child in panelRoot)
        {
            if (!child.gameObject.activeSelf) continue;
            var end = child.anchoredPosition;
            child.anchoredPosition = end + new Vector2(0, 40);
            child.DOAnchorPos(end, duration).SetEase(Ease.OutBack).SetDelay(step * i).SetLink(child.gameObject);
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
        b.onClick.AddListener(() => { Sfx.UI("ui_click", Sfx.Level.Feedback); onClick(); });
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
        Sfx.UI("ui_hover", Sfx.Level.Soft);
    }
    public void OnPointerExit(PointerEventData e) => To(1f, 0.12f);
    public void OnPointerDown(PointerEventData e) { if (Usable) To(0.92f, 0.06f); }
    public void OnPointerUp(PointerEventData e) => To(1f, 0.12f);

    void To(float scale, float time)
    {
        if (!art) return; // a pointer event before Start
        art.DOKill();
        art.DOScale(scale, time).SetEase(Ease.OutQuad).SetLink(gameObject);
    }
}
