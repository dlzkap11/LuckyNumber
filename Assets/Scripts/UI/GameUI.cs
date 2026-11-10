using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>All UI, built in code: HUD, title, fairy's rest (shop) and the lottery ending.</summary>
public class GameUI : MonoBehaviour
{
    static readonly Color Ink = new Color(0.12f, 0.12f, 0.18f);
    static readonly Color PanelColor = new Color(0.1f, 0.1f, 0.16f, 0.93f);

    RectTransform root;
    Text cloverText, luckText, slotText, messageText;
    Image luckFill;
    GameObject panel, hudGroup;
    Coroutine messageRoutine;

    public void Build(Camera cam)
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
        hud.anchorMin = Vector2.zero;
        hud.anchorMax = Vector2.one;
        hud.offsetMin = hud.offsetMax = Vector2.zero;
        hudGroup = hud.gameObject;
        root = hud;

        cloverText = MakeText(root, "", 44, TextAnchor.UpperLeft, Ink);
        Place(cloverText.rectTransform, new Vector2(0, 1), new Vector2(40, -30), new Vector2(500, 60));

        slotText = MakeText(root, "", 40, TextAnchor.UpperCenter, Ink);
        Place(slotText.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(900, 60));

        luckText = MakeText(root, "", 44, TextAnchor.UpperRight, Ink);
        Place(luckText.rectTransform, new Vector2(1, 1), new Vector2(-40, -30), new Vector2(500, 60));

        var barBack = MakeImage(root, new Color(0, 0, 0, 0.3f));
        Place(barBack.rectTransform, new Vector2(1, 1), new Vector2(-40, -95), new Vector2(360, 22));
        luckFill = MakeImage(barBack.transform, new Color(0.3f, 0.8f, 0.35f));
        luckFill.rectTransform.anchorMin = Vector2.zero;
        luckFill.rectTransform.anchorMax = new Vector2(0.5f, 1);
        luckFill.rectTransform.offsetMin = luckFill.rectTransform.offsetMax = Vector2.zero;

        messageText = MakeText(root, "", 52, TextAnchor.MiddleCenter, Ink);
        Place(messageText.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -110), new Vector2(1500, 80));

        root = (RectTransform)transform;
    }

    // ---------- HUD ----------

    public void SetClover(int value) => cloverText.text = $"CLOVER  {value}";

    public void SetLuck(float percent)
    {
        luckText.text = $"LUCK  {percent:0}%";
        luckFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(percent / 100f), 1);
        luckFill.color = percent >= 70 ? new Color(0.3f, 0.8f, 0.35f)
            : percent >= 40 ? new Color(0.95f, 0.75f, 0.2f) : new Color(0.85f, 0.3f, 0.25f);
    }

    public void SetSlot(string slotName, string place, float secondsLeft)
    {
        int s = Mathf.Max(0, Mathf.CeilToInt(secondsLeft));
        slotText.text = $"{slotName} - {place}   {s / 60}:{s % 60:00}";
    }

    public void ShowMessage(string text, float seconds)
    {
        if (messageRoutine != null) StopCoroutine(messageRoutine);
        messageRoutine = StartCoroutine(MessageRoutine(text, seconds));
    }

    IEnumerator MessageRoutine(string text, float seconds)
    {
        messageText.text = text;
        yield return new WaitForSeconds(seconds);
        messageText.text = "";
        messageRoutine = null;
    }

    // ---------- Panels ----------

    public void ShowTitle(Action onStart)
    {
        var p = OpenPanel();
        Place(MakeText(p, "JINX FAIRY", 120, TextAnchor.MiddleCenter, new Color(0.8f, 1f, 0.6f)).rectTransform,
            new Vector2(0.5f, 0.5f), new Vector2(0, 300), new Vector2(1400, 160));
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

        Place((RectTransform)MakeButton(p, "START THE DAY", () => { ClosePanel(); onStart(); }).transform,
            new Vector2(0.5f, 0.5f), new Vector2(0, -380), new Vector2(460, 100));
    }

    public void ShowShop(GameManager gm, Action onContinue)
    {
        var p = OpenPanel();
        Place(MakeText(p, "FAIRY'S REST", 84, TextAnchor.MiddleCenter, new Color(0.8f, 1f, 0.6f)).rectTransform,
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
            buttons[i] = MakeButton(p, "", () => { gm.TryBuy(u); refresh(); });
            Place((RectTransform)buttons[i].transform, new Vector2(0.5f, 0.5f),
                new Vector2(0, 190 - i * 110), new Vector2(1100, 90));
        }
        refresh();

        Place((RectTransform)MakeButton(p, "CONTINUE", () => { ClosePanel(); onContinue(); }).transform,
            new Vector2(0.5f, 0.5f), new Vector2(0, -400), new Vector2(400, 100));
    }

    public void ShowEnding(string numbers, string resultLine, string stats, string codex, Action onRestart)
    {
        var p = OpenPanel();
        Place(MakeText(p, "TONIGHT'S LOTTERY TICKET", 48, TextAnchor.MiddleCenter, Color.white).rectTransform,
            new Vector2(0.5f, 0.5f), new Vector2(0, 470), new Vector2(1400, 70));

        var digits = MakeText(p, "?   ?   ?", 150, TextAnchor.MiddleCenter, new Color(1f, 0.9f, 0.35f));
        Place(digits.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 345), new Vector2(1400, 180));
        var result = MakeText(p, "", 52, TextAnchor.MiddleCenter, new Color(0.8f, 1f, 0.6f));
        Place(result.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 220), new Vector2(1600, 70));
        var statsText = MakeText(p, "", 38, TextAnchor.MiddleCenter, Color.white);
        Place(statsText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 150), new Vector2(1600, 60));

        var codexText = MakeText(p, "", 24, TextAnchor.UpperLeft, new Color(0.9f, 0.9f, 0.95f));
        Place(codexText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -140), new Vector2(1700, 460));

        var restart = MakeButton(p, "PLAY AGAIN", () => onRestart());
        Place((RectTransform)restart.transform, new Vector2(0.5f, 0.5f), new Vector2(0, -450), new Vector2(400, 90));
        restart.gameObject.SetActive(false);

        StartCoroutine(Reveal());

        IEnumerator Reveal()
        {
            var shown = new[] { '?', '?', '?' };
            for (int i = 0; i < 3; i++)
            {
                yield return new WaitForSeconds(0.9f);
                shown[i] = numbers[i];
                digits.text = $"{shown[0]}   {shown[1]}   {shown[2]}";
            }
            yield return new WaitForSeconds(0.6f);
            result.text = resultLine;
            statsText.text = stats;
            codexText.text = "TODAY'S JINXES\n" + codex;
            restart.gameObject.SetActive(true);
        }
    }

    RectTransform OpenPanel()
    {
        ClosePanel();
        hudGroup.SetActive(false);
        var img = MakeImage(root, PanelColor);
        img.raycastTarget = true; // swallow clicks so the world behind is not interactable
        img.rectTransform.anchorMin = Vector2.zero;
        img.rectTransform.anchorMax = Vector2.one;
        img.rectTransform.offsetMin = img.rectTransform.offsetMax = Vector2.zero;
        panel = img.gameObject;
        return img.rectTransform;
    }

    void ClosePanel()
    {
        if (panel) Destroy(panel);
        panel = null;
        hudGroup.SetActive(true);
    }

    // ---------- Builders ----------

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
        b.onClick.AddListener(() => onClick());
        var t = MakeText(img.transform, label, 34, TextAnchor.MiddleCenter, Ink);
        t.rectTransform.anchorMin = Vector2.zero;
        t.rectTransform.anchorMax = Vector2.one;
        t.rectTransform.offsetMin = t.rectTransform.offsetMax = Vector2.zero;
        return b;
    }
}
