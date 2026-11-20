using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Spawns clickable luck fragments during quiet moments (the clicker part). Now and then one is a golden
/// Fever Star; during Fever Time the sparkles pour out.
/// </summary>
public class SparkleSpawner : MonoBehaviour
{
    public float minInterval = 0.9f;
    public float maxInterval = 1.8f;
    [Tooltip("Time between sparkles during Fever Time.")]
    public float feverMinInterval = 0.09f;
    public float feverMaxInterval = 0.16f;
    [Tooltip("Spawn area relative to the camera, so sparkles follow it from room to room.")]
    public Rect area = new Rect(-8.6f, -4.6f, 17.2f, 8.2f);

    /// <summary>Gap kept between a sparkle's hit circle and any other clickable thing.</summary>
    const float Margin = 0.2f;
    static readonly Color StarInk = new Color(1f, 0.6f, 0.1f);

    float timer;
    Sparkle star;   // the Fever Star on screen, if any (one at a time)
    /// <summary>Reused by <see cref="ClearCovered"/>, which may run every frame while a jinx moves.</summary>
    readonly List<Collider2D> overlaps = new List<Collider2D>();

    void OnEnable() => timer = 1f;

    void Update()
    {
        var gm = GameManager.I;
        bool fever = gm && gm.InFever;
        if (fever) timer = Mathf.Min(timer, feverMaxInterval); // the flood starts at once

        // Time's up: a Fever Star still waiting could no longer start a fever, so it fades away.
        if (star && !star.Collected && gm && !gm.SlotTimeLeft)
        {
            star.Dismiss();
            star = null;
        }

        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = fever ? Random.Range(feverMinInterval, feverMaxInterval) : Random.Range(minInterval, maxInterval);

        var main = Camera.main;
        if (!main) return;
        var cam = main.transform.position;

        bool golden = !fever && !star && gm && gm.CanSpawnFeverStar && Random.value < gm.FeverStarChance;
        float radius = golden ? Sparkle.StarHitRadius : Sparkle.HitRadius;

        // Never on top of a jinx, a drag handle or another sparkle: a sparkle under the pointer takes the
        // click meant for the jinx, and can break a HOLD by stealing the hover from it.
        Vector3 pos = default;
        bool clear = false;
        for (int tries = 0; tries < 8 && !clear; tries++)
        {
            pos = new Vector3(
                cam.x + Random.Range(area.xMin, area.xMax), cam.y + Random.Range(area.yMin, area.yMax), 0);
            clear = !Physics2D.OverlapCircle(pos, radius + Margin);
        }
        if (!clear) return; // crowded screen: skip this one

        var go = new GameObject(golden ? "FeverStar" : "Sparkle");
        go.transform.SetParent(transform, false);
        go.transform.position = pos;
        var sparkle = go.AddComponent<Sparkle>();
        sparkle.Init(golden, fever);
        if (golden)
        {
            star = sparkle;
            FloatingText.Spawn(pos + Vector3.up * 1.1f, Loc.T("FEVER STAR!"), StarInk, 0.34f);
            Sfx.Play("discover", Sfx.Level.Event, 1.3f, 0f);
        }
    }

    public void Clear()
    {
        foreach (Transform child in transform) Destroy(child.gameObject);
    }

    /// <summary>
    /// Fades out uncollected sparkles that something else now covers: call after a jinx appears (so neither the
    /// jinx nor its drag handle ends up underneath a sparkle that was already there) and while one moves.
    /// </summary>
    public void ClearCovered()
    {
        foreach (Transform child in transform)
        {
            var sparkle = child.GetComponent<Sparkle>();
            if (!sparkle || sparkle.Collected) continue;
            int count = Physics2D.OverlapCircle(child.position, sparkle.Radius + Margin, ContactFilter2D.noFilter, overlaps);
            for (int i = 0; i < count; i++)
            {
                if (overlaps[i].GetComponent<Sparkle>()) continue; // itself, or a neighbour
                sparkle.Dismiss(); // its collider is off at once, so it can't take the jinx's click
                break;
            }
        }
    }
}

public class Sparkle : MonoBehaviour, IPointerDownHandler
{
    const float Life = 3.5f;
    const float FeverLife = 2.4f;   // the flood clears quickly so the screen keeps refilling
    const float StarLife = 5f;      // the Fever Star stays a little longer: it is rare
    /// <summary>
    /// Forgiving round hit area: the star's ray tips reach ~0.47 units (15 px at 16 PPU, pulsing to 1.18x),
    /// so the circle covers the whole star plus a margin instead of only its core.
    /// </summary>
    public const float HitRadius = 0.65f;
    public const float StarHitRadius = 0.9f;
    const float StarScale = 1.6f;
    static readonly Color Gold = new Color(1f, 0.92f, 0.35f);
    static readonly Color StarTint = new Color(1f, 0.72f, 0.25f);

    Transform art;
    Sequence life;
    bool collected;
    bool golden;

    /// <summary>Already clicked and flying to the counter.</summary>
    public bool Collected => collected;

    /// <summary>This sparkle's hit radius.</summary>
    public float Radius => golden ? StarHitRadius : HitRadius;

    /// <param name="feverStar">A golden Fever Star: clicking it starts Fever Time.</param>
    /// <param name="fever">Spawned during Fever Time (shorter life).</param>
    public void Init(bool feverStar, bool fever)
    {
        golden = feverStar;
        float lifetime = golden ? StarLife : fever ? FeverLife : Life;
        float size = golden ? StarScale : 1f;

        art = new GameObject("Art").transform;
        art.SetParent(transform, false);
        var fx = EffectArt.Current;
        bool pixel = fx && fx.sparkle;
        if (golden) AddHalo(fx);
        if (pixel)
        {
            // A gold four-point star that twinkles between a long-ray and a short-ray frame.
            var star = Placeholder.Shape(art, "Body", fx.sparkle, Vector2.one, golden ? StarTint : Color.white, 30);
            if (fx.sparkleTwinkle)
                DOVirtual.DelayedCall(golden ? 0.12f : 0.18f, () => star.sprite = star.sprite == fx.sparkle ? fx.sparkleTwinkle : fx.sparkle)
                    .SetLoops(-1).SetLink(gameObject);
        }
        else
        {
            Placeholder.Dot(art, "Body", 0.45f, golden ? StarTint : Gold, 30);
            var glint = Placeholder.Box(art, "Glint", new Vector2(0.08f, 0.6f), new Color(1f, 1f, 0.85f, 0.9f), 31);
            glint.transform.localRotation = Quaternion.Euler(0, 0, 45f);
        }
        gameObject.AddComponent<CircleCollider2D>().radius = Radius;

        // Pop in, twinkle while alive, fade out at the end of its life.
        art.localScale = Vector3.zero;
        life = DOTween.Sequence()
            .Append(art.DOScale(size, 0.3f).SetEase(Ease.OutBack))
            .Append(art.DOScale(size * 1.18f, 0.25f).SetEase(Ease.InOutSine).SetLoops(Mathf.FloorToInt((lifetime - 0.9f) / 0.25f), LoopType.Yoyo))
            .Append(art.DOScale(0f, 0.6f).SetEase(Ease.InBack))
            .SetLink(gameObject)
            .OnComplete(() => { if (!collected) Destroy(gameObject); });
        // The placeholder spins; pixel art twinkles instead (rotation would smear its pixels).
        if (!pixel)
            art.DOLocalRotate(new Vector3(0, 0, 360f), 2.4f, RotateMode.FastBeyond360)
                .SetEase(Ease.Linear).SetLoops(-1).SetLink(gameObject);

        // The Fever Star sheds little glints so it catches the eye.
        if (golden)
            DOVirtual.DelayedCall(0.4f, () => { if (!collected) Juice.Burst(transform.position, Gold, 4, 0.9f, 0.14f); })
                .SetLoops(-1).SetLink(gameObject);
    }

    /// <summary>A soft pulsing glow ring behind the Fever Star.</summary>
    void AddHalo(EffectArt fx)
    {
        var ringArt = fx ? fx.ring : null;
        var halo = ringArt
            ? Placeholder.Shape(transform, "Halo", ringArt, Vector2.one * (1.5f / Mathf.Max(ringArt.bounds.size.x, 0.01f)), StarTint, 29)
            : Placeholder.Dot(transform, "Halo", 1.5f, new Color(1f, 0.8f, 0.3f, 0.35f), 29);
        var baseScale = halo.transform.localScale;
        halo.transform.DOScale(baseScale * 1.25f, 0.4f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(gameObject);
        halo.DOFade(0.25f, 0.4f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(gameObject);
    }

    /// <summary>Shrinks away uncollected (e.g. a Fever Star when the slot's time runs out).</summary>
    public void Dismiss()
    {
        if (TakeOffBoard()) ShrinkAway(0.3f);
    }

    /// <summary>
    /// Ends the sparkle's life on the board: no more clicks (its collider is off at once) and no fade of its own.
    /// False when it was already taken.
    /// </summary>
    bool TakeOffBoard()
    {
        if (collected) return false;
        collected = true;
        GetComponent<Collider2D>().enabled = false;
        life.Kill();
        return true;
    }

    void ShrinkAway(float seconds) =>
        transform.DOScale(0f, seconds).SetEase(Ease.InBack).SetLink(gameObject).OnComplete(() => Destroy(gameObject));

    public void OnPointerDown(PointerEventData e)
    {
        if (!TakeOffBoard()) return;
        var gm = GameManager.I;

        if (golden)
        {
            // The star bursts and Fever Time begins.
            foreach (Transform child in transform) child.DOKill();
            gm.StartFever(transform.position);
            ShrinkAway(0.2f);
            return;
        }

        art.localScale = Vector3.one;
        int clover = gm.CollectSparkle(transform.position);
        Juice.Burst(transform.position, Gold, 6, 0.6f, 0.12f);
        // The clover note sounds on the click itself (quick clicks climb the scale), not when it lands.
        Sfx.Clover();

        if (gm.cloverSprite)
        {
            // The sparkle bursts into its clover (one per clover it gave), flying to the counter.
            gm.FlyClovers(transform.position, clover, chimeOnLanding: false);
            art.DOScale(0f, 0.12f).SetLink(gameObject).OnComplete(() => Destroy(gameObject));
            return;
        }

        // No clover art assigned: the sparkle itself flies to the counter.
        DOTween.Sequence()
            .Append(transform.DOMove(gm.CloverTarget, 0.5f).SetEase(Ease.InCubic))
            .Join(art.DOScale(0.4f, 0.5f).SetEase(Ease.InQuad))
            .SetLink(gameObject)
            .OnComplete(() => Destroy(gameObject));
    }
}
