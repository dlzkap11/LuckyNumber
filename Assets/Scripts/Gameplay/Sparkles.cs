using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Spawns clickable luck fragments during quiet moments (the clicker part).</summary>
public class SparkleSpawner : MonoBehaviour
{
    public float minInterval = 0.9f;
    public float maxInterval = 1.8f;
    [Tooltip("Spawn area relative to the camera, so sparkles follow it from room to room.")]
    public Rect area = new Rect(-8.6f, -4.6f, 17.2f, 8.2f);

    /// <summary>Gap kept between a sparkle's hit circle and any other clickable thing.</summary>
    const float Margin = 0.2f;

    float timer;

    void OnEnable() => timer = 1f;

    void Update()
    {
        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = Random.Range(minInterval, maxInterval);

        var main = Camera.main;
        if (!main) return;
        var cam = main.transform.position;

        // Never on top of a jinx, a drag handle or another sparkle: a sparkle under the pointer takes the
        // click meant for the jinx, and can break a HOLD by stealing the hover from it.
        Vector3 pos = default;
        bool clear = false;
        for (int tries = 0; tries < 8 && !clear; tries++)
        {
            pos = new Vector3(
                cam.x + Random.Range(area.xMin, area.xMax), cam.y + Random.Range(area.yMin, area.yMax), 0);
            clear = !Physics2D.OverlapCircle(pos, Sparkle.HitRadius + Margin);
        }
        if (!clear) return; // crowded screen: skip this one

        var go = new GameObject("Sparkle");
        go.transform.SetParent(transform, false);
        go.transform.position = pos;
        go.AddComponent<Sparkle>();
    }

    public void Clear()
    {
        foreach (Transform child in transform) Destroy(child.gameObject);
    }

    /// <summary>
    /// Removes uncollected sparkles that something else now covers: call after a jinx appears, so neither
    /// the jinx nor its drag handle ends up underneath a sparkle that was already there.
    /// </summary>
    public void ClearCovered()
    {
        foreach (Transform child in transform)
        {
            var sparkle = child.GetComponent<Sparkle>();
            if (!sparkle || sparkle.Collected) continue;
            foreach (var hit in Physics2D.OverlapCircleAll(child.position, Sparkle.HitRadius + Margin))
            {
                if (hit.GetComponent<Sparkle>()) continue; // itself, or a neighbour
                Destroy(child.gameObject);
                break;
            }
        }
    }
}

public class Sparkle : MonoBehaviour, IPointerDownHandler
{
    const float Life = 3.5f;
    /// <summary>
    /// Forgiving round hit area: the star's ray tips reach ~0.47 units (15 px at 16 PPU, pulsing to 1.18x),
    /// so the circle covers the whole star plus a margin instead of only its core.
    /// </summary>
    public const float HitRadius = 0.65f;
    static readonly Color Gold = new Color(1f, 0.92f, 0.35f);

    Transform art;
    Sequence life;
    bool collected;

    /// <summary>Already clicked and flying to the counter.</summary>
    public bool Collected => collected;

    void Awake()
    {
        art = new GameObject("Art").transform;
        art.SetParent(transform, false);
        var fx = EffectArt.Current;
        bool pixel = fx && fx.sparkle;
        if (pixel)
        {
            // A gold four-point star that twinkles between a long-ray and a short-ray frame.
            var star = Placeholder.Shape(art, "Body", fx.sparkle, Vector2.one, Color.white, 30);
            if (fx.sparkleTwinkle)
                DOVirtual.DelayedCall(0.18f, () => star.sprite = star.sprite == fx.sparkle ? fx.sparkleTwinkle : fx.sparkle)
                    .SetLoops(-1).SetLink(gameObject);
        }
        else
        {
            Placeholder.Dot(art, "Body", 0.45f, Gold, 30);
            var glint = Placeholder.Box(art, "Glint", new Vector2(0.08f, 0.6f), new Color(1f, 1f, 0.85f, 0.9f), 31);
            glint.transform.localRotation = Quaternion.Euler(0, 0, 45f);
        }
        gameObject.AddComponent<CircleCollider2D>().radius = HitRadius;

        // Pop in, twinkle while alive, fade out at the end of its life.
        art.localScale = Vector3.zero;
        life = DOTween.Sequence()
            .Append(art.DOScale(1f, 0.3f).SetEase(Ease.OutBack))
            .Append(art.DOScale(1.18f, 0.25f).SetEase(Ease.InOutSine).SetLoops(Mathf.FloorToInt((Life - 0.9f) / 0.25f), LoopType.Yoyo))
            .Append(art.DOScale(0f, 0.6f).SetEase(Ease.InBack))
            .SetLink(gameObject)
            .OnComplete(() => { if (!collected) Destroy(gameObject); });
        // The placeholder spins; pixel art twinkles instead (rotation would smear its pixels).
        if (!pixel)
            art.DOLocalRotate(new Vector3(0, 0, 360f), 2.4f, RotateMode.FastBeyond360)
                .SetEase(Ease.Linear).SetLoops(-1).SetLink(gameObject);
    }

    public void OnPointerDown(PointerEventData e)
    {
        if (collected) return;
        collected = true;
        GetComponent<Collider2D>().enabled = false;
        life.Kill();
        art.localScale = Vector3.one;

        var gm = GameManager.I;
        gm.CollectSparkle(transform.position);
        Juice.Burst(transform.position, Gold, 6, 0.6f, 0.12f);
        // The clover note sounds on the click itself (quick clicks climb the scale), not when it lands.
        Sfx.Clover();

        if (gm.cloverSprite)
        {
            // The sparkle bursts into a clover that flies to the counter.
            gm.FlyClovers(transform.position, 1, chimeOnLanding: false);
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
