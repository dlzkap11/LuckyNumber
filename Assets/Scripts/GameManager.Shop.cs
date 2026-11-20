using System.Collections.Generic;
using UnityEngine;

/// <summary>Ids of the items at the Fairy's Rest. They also pick each item's icon (<see cref="UiArt.UpgradeIcon"/>).</summary>
public static class UpgradeId
{
    public const string BigHand = "bighand", Wings = "wings", Eye = "eye", Charm = "charm", Palm = "palm",
        Streak = "streak", Hourglass = "hourglass", GoldStar = "goldstar", Pouch = "pouch", Coffee = "coffee",
        SpareCharm = "sparecharm", Ticket = "ticket", Horseshoe = "horseshoe";
}

/// <summary>An item at the Fairy's Rest: a permanent upgrade, or a consumable that can be bought again.</summary>
public class Upgrade
{
    public string id, name, description;
    public int cost;
    public bool owned;       // permanent upgrades: bought once for the whole run
    public bool consumable;  // offered again once its effect is over (GameManager.IsActive)
    public Sprite icon;      // overrides UiArt.UpgradeIcon(id) when set

    // Leveled upgrades (maxLevel > 0) can be bought again until maxed; each level costs costStep more.
    public int level, maxLevel, costStep;
    public bool Leveled => maxLevel > 0;
    /// <summary>What the next purchase costs.</summary>
    public int Price => cost + level * costStep;

    /// <summary>Consumables: the day (index into GameManager.days) it was last bought, or -1.</summary>
    public int boughtDay = -1;
}

/// <summary>The Fairy's Rest: what is for sale, what the player owns and what is still in effect.</summary>
public partial class GameManager
{
    public readonly List<Upgrade> Upgrades = new List<Upgrade>
    {
        new Upgrade { id = UpgradeId.BigHand, name = "Big Hand", description = "Click area on jinxes and handles +30%", cost = 20 },
        // Descriptions of items whose numbers are tunable in the Inspector are written by RefreshShopText.
        new Upgrade { id = UpgradeId.Wings, name = "Swift Wings", cost = 35 },
        new Upgrade { id = UpgradeId.Eye, name = "Lucky Eye", description = "Lucky signs get a green outline today", cost = 25, consumable = true },
        new Upgrade { id = UpgradeId.Charm, name = "Clover Charm", description = "Auto-blocks 1 jinx per time slot", cost = 60 },
        new Upgrade { id = UpgradeId.Palm, name = "Steady Palm", description = "HOLD covered before the gaze = blocked at once", cost = 50 },
        new Upgrade { id = UpgradeId.Streak, name = "Lucky Streak", cost = 45 },
        // Leveled: one level per visit until maxed.
        new Upgrade { id = UpgradeId.Hourglass, name = "Fever Hourglass", cost = 30, costStep = 15, maxLevel = 3 },
        new Upgrade { id = UpgradeId.GoldStar, name = "Star Magnet", cost = 25, costStep = 15, maxLevel = 3 },
        new Upgrade { id = UpgradeId.Pouch, name = "Clover Pouch", cost = 45, costStep = 25, maxLevel = 3 },
        // Consumables: hidden from the shop while their effect is still running.
        new Upgrade { id = UpgradeId.Coffee, name = "Morning Coffee", cost = 15, consumable = true },
        new Upgrade { id = UpgradeId.SpareCharm, name = "Spare Charm", description = "Auto-blocks 1 more jinx, kept until used", cost = 20, consumable = true },
        new Upgrade { id = UpgradeId.Ticket, name = "Lucky Ticket", cost = 40, consumable = true },
        new Upgrade { id = UpgradeId.Horseshoe, name = "Horseshoe", description = "Forgives 1 covered lucky sign today", cost = 30, consumable = true },
    };

    bool charmAvailable;    // the Clover Charm's auto-block for this time slot is not used yet
    int spareCharms;        // Spare Charm auto-blocks not used yet
    bool horseshoeReady;    // the Horseshoe bought today has not been used yet

    /// <summary>Clover a sparkle gives, with the Clover Pouch.</summary>
    int SparkleClover => cloverPerSparkle + pouchClover * Level(UpgradeId.Pouch);

    Upgrade Item(string id) => Upgrades.Find(u => u.id == id);
    bool Owns(string id) => Item(id)?.owned ?? false;
    int Level(string id) => Item(id)?.level ?? 0;

    /// <summary>
    /// Whether a consumable that lasts for the rest of its day (Morning Coffee, Lucky Eye, Lucky Ticket,
    /// Horseshoe) was bought today.
    /// </summary>
    bool BoughtToday(string id) => Item(id)?.boughtDay == day;

    /// <summary>Whether a consumable's effect is still running (so the shop does not offer it again yet).</summary>
    public bool IsActive(Upgrade item)
    {
        if (!item.consumable) return false;
        return item.id == UpgradeId.SpareCharm ? spareCharms > 0 : item.boughtDay == day;
    }

    /// <summary>
    /// The items one visit to the Fairy's Rest offers: up to <see cref="shopOffers"/>, picked at random from the
    /// upgrades not owned yet and the consumables whose effect is over.
    /// </summary>
    List<Upgrade> PickShopOffers()
    {
        var forSale = Upgrades.FindAll(u => u.consumable ? !IsActive(u) : !u.owned);
        Shuffle(forSale);
        if (forSale.Count > shopOffers) forSale.RemoveRange(shopOffers, forSale.Count - shopOffers);
        return forSale;
    }

    public bool TryBuy(Upgrade upgrade)
    {
        if (upgrade.owned || IsActive(upgrade) || Clover < upgrade.Price) return false;
        Clover -= upgrade.Price;
        if (upgrade.Leveled)
        {
            upgrade.level++;
            upgrade.owned = upgrade.level >= upgrade.maxLevel;
            RefreshShopText();
        }
        else if (!upgrade.consumable) upgrade.owned = true;
        else
        {
            upgrade.boughtDay = day;
            if (upgrade.id == UpgradeId.SpareCharm) spareCharms++;
            if (upgrade.id == UpgradeId.Horseshoe) horseshoeReady = true;
        }
        RefreshHud();
        return true;
    }

    /// <summary>
    /// Spends an auto-block on a jinx that got through: the Clover Charm's one per time slot goes first, a Spare
    /// Charm is kept for when that is spent. Returns the name of the item used, or null when there is none left.
    /// </summary>
    string SpendCharm()
    {
        if (charmAvailable)
        {
            charmAvailable = false;
            return "Clover Charm";
        }
        if (spareCharms > 0)
        {
            spareCharms--;
            return "Spare Charm";
        }
        return null;
    }

    /// <summary>Uses up today's Horseshoe. False when none was bought today or it is already spent.</summary>
    bool SpendHorseshoe()
    {
        if (!horseshoeReady || !BoughtToday(UpgradeId.Horseshoe)) return false;
        horseshoeReady = false;
        return true;
    }

    /// <summary>
    /// Shop icons for the items that have no UI art of their own, borrowed from jinx entries (the coffee cup, the
    /// triple-seven price display for the Lucky Ticket, the 7:11 clock for the Fever Hourglass) and from the luck
    /// sparkle (Star Magnet).
    /// </summary>
    void BorrowShopIcons()
    {
        var book = CodexPage.AllEntries(ui.CodexPages);
        void Borrow(string id, string jinxAsset)
        {
            var jinx = book.Find(j => j.name == jinxAsset);
            if (jinx) Item(id).icon = jinx.sprite;
        }
        Borrow(UpgradeId.Coffee, "Jinx_Coffee");
        Borrow(UpgradeId.Ticket, "Jinx_Vending_777");
        Borrow(UpgradeId.Hourglass, "Jinx_Clock_711");
        if (effectArt && effectArt.sparkle) Item(UpgradeId.GoldStar).icon = effectArt.sparkle;
    }

    /// <summary>
    /// Shop descriptions built from the tuning values (so Inspector changes show in the shop), and the leveled
    /// items describe what their next level does.
    /// </summary>
    void RefreshShopText()
    {
        // Already in the game's language (the shop translates the fixed descriptions as it shows them).
        Item(UpgradeId.Wings).description = Loc.F("Gaze takes +{0:0.##}s to arrive", swiftWingsBonus);
        Item(UpgradeId.Coffee).description = Loc.F("Gaze {0:0}% slower for the rest of today", coffeeSlowdown * 100f);
        Item(UpgradeId.Ticket).description = Loc.F("+{0:0.#}% luck in tonight's draw", ticketLuck);
        Item(UpgradeId.Streak).description = Loc.F("Every {0} jinxes blocked in a row: +{1} clover", streakLength, streakClover);
        Item(UpgradeId.Pouch).description = Loc.F("Sparkles give +{0} -> +{1} clover", SparkleClover, SparkleClover + pouchClover);
        Item(UpgradeId.Hourglass).description = Loc.F("Fever Time {0:0}s -> {1:0}s", FeverDuration, FeverDuration + feverTimeStep);
        var star = Item(UpgradeId.GoldStar);
        star.description = Loc.F("Fever Stars x{0:0.#} -> x{1:0.#} as often", FeverMultiplier(star.level), FeverMultiplier(star.level + 1));
    }
}
