using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The Fairy's Rest: the shop between time slots.</summary>
public partial class GameUI
{
    /// <summary>
    /// The Fairy's Rest between time slots: the items on offer this visit (picked by GameManager), each bought with
    /// clover, at most once per visit. A bought item stays in its row as OWNED / BOUGHT / UPGRADED until the shop closes.
    /// </summary>
    public void ShowShop(GameManager gm, IList<Upgrade> offers, Action onContinue)
    {
        var p = OpenPanel(new Vector2(1300, 980), 0);
        var heading = MakeText(p, Loc.T("FAIRY'S REST"), 84, TextAnchor.MiddleCenter, Mint);
        AddShadow(heading);
        Place(heading.rectTransform, Centre, new Vector2(0, 400), new Vector2(1200, 110));
        var wallet = MakeText(p, "", 44, TextAnchor.MiddleCenter, Color.white);
        Place(wallet.rectTransform, Centre, new Vector2(0, 310), new Vector2(1400, 60));

        if (offers.Count == 0)
        {
            var empty = MakeText(p, Loc.T("Nothing for sale right now.\nEvery upgrade is yours and your items are still working."),
                34, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.7f));
            Place(empty.rectTransform, Centre, new Vector2(0, -20), new Vector2(1100, 160));
        }

        var buttons = new Button[offers.Count];
        // One purchase per item per visit: a leveled upgrade bought here waits for the next rest to level again.
        var boughtHere = new HashSet<Upgrade>();
        Action refresh = () =>
        {
            wallet.text = Loc.F("Clover: {0}", gm.Clover);
            for (int i = 0; i < buttons.Length; i++)
            {
                var u = offers[i];
                bool bought = u.owned || (u.consumable && gm.IsActive(u)) || boughtHere.Contains(u);
                buttons[i].interactable = !bought && gm.Clover >= u.Price;
                string name = Loc.T(u.name), label;
                if (!bought)
                    label = $"{(u.Leveled ? $"{name} Lv{u.level + 1}" : name)}  ({u.Price})  -  {Loc.T(u.description)}";
                else if (u.Leveled)
                    label = $"{name} Lv{u.level}  -  {Loc.T(u.owned ? "MAX" : "UPGRADED")}";
                else
                    label = $"{name}  -  {Loc.T(u.consumable ? "BOUGHT" : "OWNED")}";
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
            Place((RectTransform)buttons[i].transform, Centre,
                new Vector2(0, -20 + (buttons.Length - 1) * 65f - i * 130), new Vector2(1100, 110));
            var upgradeIcon = u.icon ? u.icon : Art ? Art.UpgradeIcon(u.id) : null;
            if (upgradeIcon && Art)
            {
                // A dark icon slot at the button's left, centred on the face (clear of the bottom shade);
                // the label moves right of it. Pictures larger than the UI icons are scaled down to fit.
                var label = buttons[i].GetComponentInChildren<Text>().rectTransform;
                var slot = MakeFrame(buttons[i].transform, Art.chip, IconSlot);
                Place(slot.rectTransform, new Vector2(0, 0.5f), new Vector2(16, ButtonShade / 2f), new Vector2(64, 64));
                var icon = MakeImage(slot.transform, Color.white);
                icon.sprite = upgradeIcon;
                icon.preserveAspect = true;
                float scale = Mathf.Min(3f, 52f / Mathf.Max(upgradeIcon.rect.width, upgradeIcon.rect.height));
                Place(icon.rectTransform, Centre, Vector2.zero, upgradeIcon.rect.size * scale);
                label.offsetMin = new Vector2(96, label.offsetMin.y);
            }
        }
        refresh();

        Place((RectTransform)MakeButton(p, Loc.T("CONTINUE"), () => { ClosePanel(); onContinue(); }).transform,
            Centre, new Vector2(0, -400), new Vector2(400, 100));

        StaggerIn(p);
    }
}
