using UnityEngine;

/// <summary>
/// Fever Time: catching a golden Fever Star stops game time (the slot clock, jinx spawns and every gaze) while
/// sparkles pour out.
/// </summary>
public partial class GameManager
{
    float feverLeft, feverTotal, feverRest;
    int feverClover;

    /// <summary>Fever Time is running: the slot clock, jinx spawns and gazes are stopped, sparkles pour out.</summary>
    public bool InFever => feverLeft > 0f;

    /// <summary>True while game time is stopped for Fever Time (jinx timers check this).</summary>
    public static bool TimeStopped => I && I.InFever;

    public float FeverDuration => feverDuration + feverTimeStep * Level(UpgradeId.Hourglass);
    float FeverMultiplier(int level) => 1f + feverChanceStep * level;
    public float FeverStarChance => feverStarChance * FeverMultiplier(Level(UpgradeId.GoldStar));

    /// <summary>Whether a sparkle may spawn as a Fever Star right now.</summary>
    public bool CanSpawnFeverStar => SlotTimeLeft && !InFever && feverRest <= 0f && !GameUI.MenuOpen;

    /// <summary>A Fever Star was caught: stop game time and let the sparkles pour out.</summary>
    public void StartFever(Vector3 at)
    {
        if (InFever || !SlotTimeLeft) return;
        feverTotal = feverLeft = FeverDuration;
        feverClover = 0;

        var gold = new Color(1f, 0.8f, 0.25f);
        Juice.Ring(at, new Color(1f, 0.85f, 0.3f, 0.9f), 6f);
        Juice.Burst(at, gold, 24, 3f, 0.3f);
        Juice.Big();
        Sfx.Play("jackpot", Sfx.Level.Big, 1f, 0f);
        Sfx.MusicPitch(1.12f);
        ui.ShowFever();
        ui.ShowMessage(Loc.T("FEVER TIME!  Time stops - grab every sparkle!"), 2f);
        hero.React(Protagonist.Happy, false);
        fairy.React(FairyMood.Happy);
    }

    /// <summary>
    /// Runs the fever's own timer, or the cooldown after one. Returns true while game time is stopped, so
    /// nothing else may tick this frame.
    /// </summary>
    bool TickFever()
    {
        if (!InFever)
        {
            if (feverRest > 0f) feverRest -= Time.deltaTime;
            return false;
        }
        feverLeft -= Time.deltaTime;
        ui.SetFever(Mathf.Max(0f, feverLeft), feverTotal);
        if (feverLeft <= 0f) EndFever();
        return true;
    }

    void EndFever()
    {
        feverLeft = 0f;
        feverRest = feverCooldown;
        ui.HideFever();
        Sfx.MusicPitch(1f);
        Sfx.Play("lucky", Sfx.Level.Event, 1.2f, 0f);
        ui.ShowMessage(feverClover > 0 ? Loc.F("Fever over!  +{0} clover", feverClover) : Loc.T("Fever over!"), 1.6f);
    }
}
