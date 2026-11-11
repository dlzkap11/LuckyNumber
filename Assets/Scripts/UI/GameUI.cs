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

    RectTransform root;
    Text cloverText, luckText, slotText, messageText;
    Image luckFill, cloverIcon;
    GameObject panel, hudGroup;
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

        cloverText = MakeText(hud, "", 44, TextAnchor.UpperLeft, Ink);
        Place(cloverText.rectTransform, new Vector2(0, 1), new Vector2(40, -30), new Vector2(500, 60));
        if (cloverSprite)
        {
            // Clover icon + number instead of the word "CLOVER".
            cloverIcon = MakeImage(hud, Color.white);
            cloverIcon.sprite = cloverSprite;
            cloverIcon.preserveAspect = true;
            var icon = cloverIcon.rectTransform;
            icon.anchorMin = icon.anchorMax = new Vector2(0, 1);
            icon.pivot = new Vector2(0.5f, 0.5f); // centred, so the landing bump scales around the middle
            icon.anchoredPosition = new Vector2(66, -54);
            icon.sizeDelta = new Vector2(72, 72);
            Place(cloverText.rectTransform, new Vector2(0, 1), new Vector2(112, -30), new Vector2(400, 60));
        }

        slotText = MakeText(hud, "", 40, TextAnchor.UpperCenter, Ink);
        Place(slotText.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(900, 60));

        luckText = MakeText(hud, "", 44, TextAnchor.UpperRight, Ink);
        Place(luckText.rectTransform, new Vector2(1, 1), new Vector2(-40, -30), new Vector2(500, 60));

        var barBack = MakeImage(hud, new Color(0, 0, 0, 0.3f));
        Place(barBack.rectTransform, new Vector2(1, 1), new Vector2(-40, -95), new Vector2(360, 22));
        luckFill = MakeImage(barBack.transform, new Color(0.95f, 0.75f, 0.2f));
        luckFill.rectTransform.anchorMin = Vector2.zero;
        luckFill.rectTransform.anchorMax = new Vector2(0.5f, 1);
        luckFill.rectTransform.offsetMin = luckFill.rectTransform.offsetMax = Vector2.zero;

        messageText = MakeText(hud, "", 52, TextAnchor.MiddleCenter, Ink);
        Place(messageText.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -110), new Vector2(1500, 80));
    }

    // ---------- HUD ----------

    public void SetClover(int value)
    {
        if (value == shownClover && cloverText.text != "") return;
        bool gained = value > shownClover;
        cloverCount?.Kill();
        cloverCount = DOTween.To(() => shownClover, v => { shownClover = v; cloverText.text = CloverLabel(v); }, value, 0.35f)
            .SetLink(gameObject);
        if (cloverText.text == "") cloverText.text = CloverLabel(value);

        var rt = cloverText.rectTransform;
        rt.DOKill(true);
        if (gained) rt.DOPunchScale(Vector3.one * 0.18f, 0.25f, 6, 0.6f).SetLink(gameObject);
    }

    string CloverLabel(int value) => cloverIcon ? value.ToString() : $"CLOVER  {value}";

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
        var rt = messageText.rectTransform;
        rt.DOKill();
        messageText.DOKill();
        messageText.text = text;
        messageText.color = new Color(Ink.r, Ink.g, Ink.b, 0f);
        rt.localScale = Vector3.one * 0.6f;
        rt.DOScale(1f, 0.35f).SetEase(Ease.OutBack).SetLink(gameObject);
        messageText.DOFade(1f, 0.2f).SetLink(gameObject);

        yield return new WaitForSeconds(seconds);

        messageText.DOFade(0f, 0.25f).SetLink(gameObject);
        yield return new WaitForSeconds(0.25f);
        messageText.text = "";
        messageRoutine = null;
    }

    // ---------- Panels ----------

    public void ShowTitle(Action onStart)
    {
        var p = OpenPanel();
        var title = MakeText(p, "JINX FAIRY", 120, TextAnchor.MiddleCenter, Mint);
        Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 300), new Vector2(1400, 160));
        title.rectTransform.DOScale(1.04f, 1.4f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(title.gameObject);
        title.rectTransform.localRotation = Quaternion.Euler(0, 0, -2f);
        title.rectTransform.DORotate(new Vector3(0, 0, 2f), 2.1f)
            .SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(title.gameObject);

        Place(MakeText(p, "Lucky Number jam prototype", 36, TextAnchor.MiddleCenter, Color.white).rectTransform,
            new Vector2(0.5f, 0.5f), new Vector2(0, 200), new Vector2(1400, 50));

        const string how =
            "You are the luck fairy (the cursor). Your human has no idea you exist.\n\n" +
            "A dotted line shows where they are about to look.\n" +
            "Block the JINX before the line reaches it:  CLICK  /  HOLD  /  DRAG  /  MASH\n\n" +
            "Do NOT block lucky signs (11:11, heads-up coin, $7.77) - let them be seen.\n" +
            "Click sparkles for clover, spend it at the Fairy's Rest between time slots.\n" +
            "Tonight's lottery ticket depends on your luck.";
        Place(MakeText(p, how, 34, TextAnchor.MiddleCenter, Color.white).rectTransform,
            new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(1600, 420));

        var start = MakeButton(p, "START THE DAY", () => { Sfx.UI("start"); ClosePanel(); onStart(); });
        Place((RectTransform)start.transform, new Vector2(0.5f, 0.5f), new Vector2(0, -380), new Vector2(460, 100));
        start.transform.DOScale(1.05f, 0.7f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(start.gameObject);

        StaggerIn(p);
    }

    public void ShowShop(GameManager gm, Action onContinue)
    {
        var p = OpenPanel();
        Place(MakeText(p, "FAIRY'S REST", 84, TextAnchor.MiddleCenter, Mint).rectTransform,
            new Vector2(0.5f, 0.5f), new Vector2(0, 400), new Vector2(1400, 110));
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
                new Vector2(0, 190 - i * 110), new Vector2(1100, 90));
        }
        refresh();

        Place((RectTransform)MakeButton(p, "CONTINUE", () => { ClosePanel(); onContinue(); }).transform,
            new Vector2(0.5f, 0.5f), new Vector2(0, -400), new Vector2(400, 100));

        StaggerIn(p);
    }

    public void ShowEnding(string numbers, string resultLine, string stats, string codex, string grade, Action onRestart)
    {
        var p = OpenPanel();
        Place(MakeText(p, "TONIGHT'S LOTTERY TICKET", 48, TextAnchor.MiddleCenter, Color.white).rectTransform,
            new Vector2(0.5f, 0.5f), new Vector2(0, 470), new Vector2(1400, 70));

        // One Text per digit so each can roll and land on its own.
        var digits = new Text[3];
        for (int i = 0; i < 3; i++)
        {
            digits[i] = MakeText(p, "?", 150, TextAnchor.MiddleCenter, Gold);
            Place(digits[i].rectTransform, new Vector2(0.5f, 0.5f), new Vector2((i - 1) * 180, 345), new Vector2(170, 180));
        }

        var result = MakeText(p, "", 52, TextAnchor.MiddleCenter, Mint);
        Place(result.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 220), new Vector2(1600, 70));
        var statsText = MakeText(p, "", 38, TextAnchor.MiddleCenter, Color.white);
        Place(statsText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 150), new Vector2(1600, 60));

        var codexText = MakeText(p, "", 24, TextAnchor.UpperLeft, new Color(0.9f, 0.9f, 0.95f));
        Place(codexText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -140), new Vector2(1700, 460));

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
                    d.DOColor(Mint, 0.15f).SetLoops(-1, LoopType.Yoyo).SetLink(d.gameObject);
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

            codexText.text = "TODAY'S JINXES\n" + codex;
            codexText.color = new Color(0.9f, 0.9f, 0.95f, 0f);
            codexText.DOFade(1f, 0.6f).SetLink(codexText.gameObject);
            yield return new WaitForSeconds(0.4f);

            restart.gameObject.SetActive(true);
            Pop((RectTransform)restart.transform);
        }
    }

    RectTransform OpenPanel()
    {
        ClosePanel();
        hudGroup.SetActive(false);
        var img = MakeImage(root, PanelColor);
        img.raycastTarget = true; // swallow clicks so the world behind is not interactable
        Stretch(img.rectTransform);
        panel = img.gameObject;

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
        hudGroup.SetActive(true);
    }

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
        t.fontSize = size;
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

    static Button MakeButton(Transform parent, string label, Action onClick)
    {
        var img = MakeImage(parent, new Color(0.85f, 0.95f, 0.7f));
        img.raycastTarget = true;
        img.gameObject.name = "Button";
        var b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        b.onClick.AddListener(() => { Sfx.UI("ui_click", 0.7f); onClick(); });
        img.gameObject.AddComponent<ButtonJuice>();
        var t = MakeText(img.transform, label, 34, TextAnchor.MiddleCenter, Ink);
        Stretch(t.rectTransform);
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
