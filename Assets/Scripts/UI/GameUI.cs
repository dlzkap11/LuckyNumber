using System;
using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// All UI, built in code. This file holds the HUD, the panel plumbing and the widget builders; each screen
/// (title, fairy's rest, lottery ending, jinx book) is in its own GameUI.*.cs file.
/// </summary>
public partial class GameUI : MonoBehaviour
{
    static readonly Color Ink = new Color(0.12f, 0.12f, 0.18f);
    static readonly Color PanelColor = new Color(0.1f, 0.1f, 0.16f, 0.93f);
    static readonly Color Gold = new Color(1f, 0.9f, 0.35f);
    static readonly Color Mint = new Color(0.8f, 1f, 0.6f);
    static readonly Color Danger = new Color(0.85f, 0.25f, 0.2f);
    static readonly Color ChipColor = new Color(1f, 0.97f, 0.88f);
    static readonly Color ButtonColor = new Color(0.85f, 0.95f, 0.7f);
    static readonly Color SecondaryButton = new Color(1f, 0.93f, 0.78f);
    static readonly Color Dim = new Color(0.07f, 0.06f, 0.1f, 0.72f);
    static readonly Color IconSlot = new Color(0.24f, 0.22f, 0.32f);   // dark plate behind an icon on a card
    static readonly Color LuckGold = new Color(0.95f, 0.75f, 0.2f);
    static readonly Vector2 Centre = new Vector2(0.5f, 0.5f);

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

    Coroutine messageRoutine;
    Sprite cloverArt;
    int shownClover;            // the number on the counter right now (it counts up or down to cloverGoal)
    int cloverGoal = -1;
    Tween cloverCount, luckTween;
    bool timerWarned;
    // What the slot chip currently shows (SetSlot and SetFever are called every frame).
    int shownSecond = -1;
    string shownSlot, shownPlace;
    int shownFeverTenths = -1;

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
            icon.pivot = Centre; // centred, so the landing bump scales around the middle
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

        luckFill = MakeMeter(hud, 0.3f, LuckGold, out var luckBar);
        Place(luckBar, new Vector2(1, 1), new Vector2(-56, -94), new Vector2(360, 8 * ArtPixel));
        luckFill.rectTransform.anchorMax = new Vector2(0.5f, 1);

        BuildFever(hud);

        // Centre-screen message on its own chip; the group fades both together.
        var message = (RectTransform)new GameObject("Message", typeof(RectTransform), typeof(CanvasGroup)).transform;
        message.SetParent(hud, false);
        Place(message, new Vector2(0.5f, 1), new Vector2(0, -180), new Vector2(1500, 90));
        message.pivot = Centre;
        messageGroup = message.GetComponent<CanvasGroup>();
        messageGroup.alpha = 0f;
        messageChip = MakeFrame(message, Art ? Art.chip : null, ChipColor);
        messageChip.rectTransform.anchorMin = messageChip.rectTransform.anchorMax = Centre;
        messageText = MakeText(message, "", 52, TextAnchor.MiddleCenter, Ink);
        Stretch(messageText.rectTransform);

        BuildIris();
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
        // Against where the counter is heading, not the number it shows on the way there: a value that happens
        // to equal the number mid-count would otherwise be dropped and the count run on to the old total.
        if (value == cloverGoal) return;
        bool first = cloverGoal < 0;
        bool gained = !first && value > cloverGoal;
        cloverGoal = value;

        cloverCount?.Kill();
        if (first)
        {
            shownClover = value;
            SetCloverText(value);
            return;
        }
        cloverCount = DOTween.To(() => shownClover, v => { shownClover = v; SetCloverText(v); }, value, 0.35f)
            .SetLink(gameObject);

        var rt = cloverText.rectTransform;
        rt.DOKill(true);
        if (gained) rt.DOPunchScale(Vector3.one * 0.18f, 0.25f, 6, 0.6f).SetLink(gameObject);
    }

    string CloverLabel(int value) => cloverIcon ? value.ToString() : Loc.F("CLOVER  {0}", value);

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
        luckText.text = Loc.F("LUCK  {0}%", percent.ToString("0"));
        var target = Mathf.Clamp01(percent / 100f);
        var color = percent >= 70 ? new Color(0.3f, 0.8f, 0.35f) : percent >= 40 ? LuckGold : Danger;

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
        FitWidth(slotChip, slotText, SlotChipPadding);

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

    /// <summary>
    /// The slot chip's width beyond its text. With an icon: 24 pad + 64 icon + 16 gap on the left, 40 on the
    /// right (the text is shifted by SlotIconShift).
    /// </summary>
    float SlotChipPadding => slotIcon && slotIcon.enabled ? 144f : 80f;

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
        feverFill = MakeMeter(layer, 0.45f, FeverInk, out var bar);
        Place(bar, new Vector2(0.5f, 1), new Vector2(0, -106), new Vector2(440, 6 * ArtPixel));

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
        shownFeverTenths = -1;
        rt.DOScale(1.08f, 0.3f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetLink(gameObject);
        slotChip.rectTransform.DOKill(true);
        slotChip.rectTransform.DOPunchScale(Vector3.one * 0.15f, 0.35f, 6, 0.6f).SetLink(gameObject);
    }

    /// <summary>Called every frame during Fever Time.</summary>
    public void SetFever(float secondsLeft, float total)
    {
        feverFill.rectTransform.anchorMax = new Vector2(total > 0f ? Mathf.Clamp01(secondsLeft / total) : 0f, 1f);
        // The bar moves every frame; the text (and the chip fitted to it) only when the shown tenth changes.
        int tenths = Mathf.RoundToInt(secondsLeft * 10f);
        if (tenths == shownFeverTenths) return;
        shownFeverTenths = tenths;
        slotText.text = Loc.F("FEVER TIME!   {0}.{1}", tenths / 10, tenths % 10);
        FitWidth(slotChip, slotText, SlotChipPadding);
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
            Place(card.rectTransform, Centre, new Vector2(0, cardY), cardSize);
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

    /// <summary>
    /// A meter: a dark groove (<paramref name="groove"/>, for the caller to place) with the fill laid inside it,
    /// two art pixels in from the edge. Returns the fill, stretched full; its anchorMax.x is the meter's value.
    /// </summary>
    /// <param name="grooveAlpha">Darkness of the flat groove used while there is no bar art.</param>
    static Image MakeMeter(Transform parent, float grooveAlpha, Color fillColor, out RectTransform groove)
    {
        bool framed = Art && Art.bar;
        var back = MakeFrame(parent, framed ? Art.bar : null, framed ? Color.white : new Color(0, 0, 0, grooveAlpha));
        groove = back.rectTransform;
        var inner = (RectTransform)new GameObject("Inner", typeof(RectTransform)).transform;
        inner.SetParent(groove, false);
        Stretch(inner);
        if (framed)
        {
            inner.offsetMin = new Vector2(2 * ArtPixel, 2 * ArtPixel);
            inner.offsetMax = -inner.offsetMin;
        }
        // The pixel fill has a bright lip and is tinted; without art it is a flat box.
        var fill = MakeFrame(inner, Art ? Art.barFill : null, fillColor);
        Stretch(fill.rectTransform);
        return fill;
    }

    /// <summary>One line that shrinks (down to a single font pixel size) instead of wrapping when it is too long.</summary>
    static void ShrinkToFit(Text text)
    {
        text.resizeTextForBestFit = true;
        text.resizeTextMaxSize = text.fontSize;
        text.resizeTextMinSize = Placeholder.PixelFont ? Placeholder.FontPixel : 14;
        text.verticalOverflow = VerticalWrapMode.Truncate;
    }

    /// <summary>
    /// A square plate for a picture on a card. With a <paramref name="sprite"/>, the picture is fitted inside it,
    /// <paramref name="inset"/> units smaller; without one the plate is left empty (see <see cref="SlotMark"/>).
    /// </summary>
    static Image MakeIconSlot(Transform parent, Color plate, Vector2 at, float size, Sprite sprite, Color tint, float inset)
    {
        var slot = MakeFrame(parent, Art ? Art.chip : null, plate);
        Place(slot.rectTransform, Centre, at, new Vector2(size, size));
        if (!sprite) return slot;
        var picture = MakeImage(slot.transform, tint);
        picture.sprite = sprite;
        picture.preserveAspect = true;
        Place(picture.rectTransform, Centre, Vector2.zero, new Vector2(size - inset, size - inset));
        return slot;
    }

    /// <summary>A short mark ("!", "?", "+3") filling an icon slot that has no picture.</summary>
    static void SlotMark(Image slot, string mark, Color color) =>
        Stretch(MakeText(slot.transform, mark, 39, TextAnchor.MiddleCenter, color).rectTransform);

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
