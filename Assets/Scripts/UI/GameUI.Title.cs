using System;
using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Random = UnityEngine.Random;

/// <summary>The title screen, the rules card and each new morning's card.</summary>
public partial class GameUI
{
    // Title layout: the sleeping human and their bed fill the left of the bedroom, so the logo and the
    // menu stack in a column on the right.
    const float TitleColumnX = 470f;
    const float LogoPixel = 7f;   // canvas units per logo pixel
    static readonly Color TitleTint = new Color(0.12f, 0.1f, 0.25f, 0.38f);   // pre-dawn blue over the bedroom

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

        var tagline = MakeText(p, Loc.T("Keep your human lucky, all day long."), 40, TextAnchor.MiddleCenter, Color.white);
        AddShadow(tagline);
        Place(tagline.rectTransform, Centre, new Vector2(TitleColumnX, 20), new Vector2(900, 60));

        bool started = false;
        Button start = null, howTo = null, book = null, language = null;
        start = MakeButton(p, Loc.T("START THE DAY"), () =>
        {
            if (started) return;
            started = true;
            start.interactable = howTo.interactable = language.interactable = false;
            if (book) book.interactable = false;
            Sfx.UI("start", Sfx.Level.Event);
            // Fade the title away over the bedroom, then the human wakes up in it.
            var group = panel.GetComponent<CanvasGroup>();
            group.DOKill();
            group.DOFade(0f, 0.35f).SetLink(panel).OnComplete(() => { ClosePanel(); onStart(); });
        });
        Place((RectTransform)start.transform, Centre, new Vector2(TitleColumnX, -110), new Vector2(560, 116));
        start.GetComponentInChildren<Text>().fontSize = Placeholder.SnapFontSize(48);
        start.transform.DOScale(1.04f, 0.8f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(start.gameObject);

        howTo = MakeButton(p, Loc.T("HOW TO PLAY"), () => ShowHowTo(onStart));
        howTo.image.color = SecondaryButton;
        Place((RectTransform)howTo.transform, Centre, new Vector2(TitleColumnX, -240), new Vector2(420, 96));

        if (HasCodex)
        {
            book = MakeButton(p, Loc.T("JINX BOOK"), ShowCodex);
            book.image.color = SecondaryButton;
            Place((RectTransform)book.transform, Centre, new Vector2(TitleColumnX, -352), new Vector2(420, 96));
        }

        language = LanguageButton(p, () => started);

        StaggerIn(p);
        logo.DOScale(1.025f, 1.5f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(logo.gameObject);
        StartCoroutine(DriftClovers(drift));
    }

    /// <summary>
    /// The title's top-right button that switches between English and Korean. It names the other language in
    /// that language's own font ("한국어" while the game is in English), then reloads the scene so every piece of
    /// UI is built again in the new language and font.
    /// </summary>
    Button LanguageButton(RectTransform panelRoot, Func<bool> started)
    {
        var other = Loc.Korean ? Language.English : Language.Korean;
        bool switching = false;
        var button = MakeButton(panelRoot, other == Language.Korean ? "한국어" : "ENGLISH", () =>
        {
            if (switching || started()) return;
            switching = true;
            Loc.Set(other);
            DOTween.KillAll();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        });
        button.image.color = SecondaryButton;
        Place((RectTransform)button.transform, new Vector2(1, 1), new Vector2(-32, -28), new Vector2(280, 88));

        var font = Art ? (other == Language.Korean ? Art.koreanFont : Art.font) : null;
        if (font)
        {
            var label = button.GetComponentInChildren<Text>();
            int pixel = Mathf.Max(1, other == Language.Korean ? Art.koreanPixelSize : Art.pixelSize);
            Placeholder.UsePointFiltering(font);
            label.font = font;
            label.fontSize = pixel * 3;
        }
        return button;
    }

    /// <summary>The pixel logo (or a text fallback), gently tilting inside a holder the stagger-in can move.</summary>
    RectTransform TitleLogo(RectTransform panelRoot)
    {
        var holder = (RectTransform)new GameObject("Logo", typeof(RectTransform)).transform;
        holder.SetParent(panelRoot, false);
        RectTransform inner;
        if (Art && Art.logo)
        {
            Place(holder, Centre, new Vector2(TitleColumnX, 250), Art.logo.rect.size * LogoPixel);
            var img = MakeImage(holder, Color.white);
            img.sprite = Art.logo;
            inner = img.rectTransform;
        }
        else
        {
            Place(holder, Centre, new Vector2(TitleColumnX, 250), new Vector2(900, 300));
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
            float size = cloverArt.rect.width * Random.Range(2, 4);   // 2-3 canvas units per pixel
            float x = Random.Range(-900f, 900f);
            Place(rt, Centre, new Vector2(x, -600f), new Vector2(size, size));
            float time = Random.Range(7f, 11f);
            DOTween.Sequence().SetLink(img.gameObject)
                .Append(rt.DOAnchorPosY(600f, time).SetEase(Ease.Linear))
                .Join(rt.DOAnchorPosX(x + Random.Range(-140f, 140f), time).SetEase(Ease.InOutSine))
                .Join(rt.DORotate(new Vector3(0, 0, Random.Range(-200f, 200f)), time, RotateMode.FastBeyond360))
                .Join(img.DOFade(0.55f, 1.5f))
                .Insert(time - 1.5f, img.DOFade(0f, 1.5f))
                .OnComplete(() => Destroy(img.gameObject));
            yield return new WaitForSeconds(Random.Range(0.6f, 1.2f));
        }
    }

    /// <summary>The rules, as a card with an illustrated row per idea. GOT IT goes back to the title.</summary>
    void ShowHowTo(Action onStart)
    {
        var p = OpenPanel(new Vector2(1500, 940), 0);
        var heading = MakeText(p, Loc.T("HOW TO PLAY"), 78, TextAnchor.MiddleCenter, Mint);
        AddShadow(heading);
        Place(heading.rectTransform, Centre, new Vector2(0, 375), new Vector2(1200, 100));

        HowToRow(p, 240, Art ? Art.titleFairy : null,
            Loc.T("You are the luck fairy: the cursor. Your human has no idea you exist."));
        var gazeRow = HowToRow(p, 100, Art ? Art.titleHero : null,
            Loc.T("A dotted line shows where they are about to look.\nBlock the JINX before the line gets there:"));
        VerbChips(p, new Vector2(gazeRow.x, 8));
        HowToRow(p, -125, cloverArt,
            Loc.T("Let LUCKY signs be seen - never block them.\nClick sparkles for clover and spend it at the Fairy's Rest."));
        HowToRow(p, -262, Art ? Art.iconLuck : null,
            Loc.T("The luckier their day, the better tonight's lottery ticket."));

        var back = MakeButton(p, Loc.T("GOT IT"), () => ShowTitle(onStart));
        Place((RectTransform)back.transform, Centre, new Vector2(0, -385), new Vector2(360, 100));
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
            Place(img.rectTransform, Centre, new Vector2(IconX, y), icon.rect.size * scale);
        }
        var t = MakeText(panelRoot, text, 36, TextAnchor.MiddleLeft, Color.white);
        Place(t.rectTransform, Centre, new Vector2(TextX + 550f, y), new Vector2(1100, 110));
        return new Vector2(TextX, y);
    }

    /// <summary>CLICK / HOLD / DRAG / MASH on chips, coloured like the hints over the jinxes.</summary>
    static void VerbChips(RectTransform panelRoot, Vector2 left)
    {
        var verbs = new[] { InteractionType.Click, InteractionType.Hold, InteractionType.Drag, InteractionType.Mash };
        for (int i = 0; i < verbs.Length; i++)
        {
            var chip = MakeFrame(panelRoot, Art ? Art.chip : null, ChipColor);
            Place(chip.rectTransform, Centre, new Vector2(left.x + 90f + i * 200f, left.y), new Vector2(180, 64));
            var t = MakeText(chip.transform, Loc.T(verbs[i].ToString().ToUpperInvariant()), 39, TextAnchor.MiddleCenter,
                JinxBlock.VerbColor(verbs[i]));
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
        Place(holder, Centre, position, size);
        var img = MakeImage(holder, Color.white);
        img.sprite = sprite;
        Stretch(img.rectTransform);
        img.rectTransform.DOAnchorPosY(14f, 0.9f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo)
            .SetDelay(phase).SetLink(img.gameObject);
    }

    /// <summary>
    /// A new morning's card over the sleeping bedroom: which day it is and what changes today.
    /// </summary>
    public void ShowDayIntro(int dayNumber, int dayCount, string dayName, string intro, Action onStart)
    {
        var p = OpenPanel(new Vector2(1300, 760), 0);

        var counter = MakeText(p, Loc.F("DAY {0} OF {1}", dayNumber, dayCount), 39, TextAnchor.MiddleCenter, Gold);
        Place(counter.rectTransform, Centre, new Vector2(0, 270), new Vector2(1100, 60));

        bool unlucky = dayName.Contains("13");
        var heading = MakeText(p, dayName, 91, TextAnchor.MiddleCenter, unlucky ? Danger : Mint);
        AddShadow(heading);
        Place(heading.rectTransform, Centre, new Vector2(0, 170), new Vector2(1200, 130));

        var body = MakeText(p, intro, 39, TextAnchor.MiddleCenter, Color.white);
        Place(body.rectTransform, Centre, new Vector2(0, -15), new Vector2(1150, 220));

        bool started = false;
        var start = MakeButton(p, Loc.T("START THE DAY"), () =>
        {
            if (started) return;
            started = true;
            Sfx.UI("start", Sfx.Level.Event);
            ClosePanel();
            onStart();
        });
        Place((RectTransform)start.transform, Centre, new Vector2(0, -250), new Vector2(520, 110));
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
}
