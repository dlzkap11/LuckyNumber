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

    float timer;

    void OnEnable() => timer = 1f;

    void Update()
    {
        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = Random.Range(minInterval, maxInterval);

        var cam = Camera.main.transform.position;
        var go = new GameObject("Sparkle");
        go.transform.SetParent(transform, false);
        go.transform.position = new Vector3(
            cam.x + Random.Range(area.xMin, area.xMax), cam.y + Random.Range(area.yMin, area.yMax), 0);
        go.AddComponent<Sparkle>();
    }

    public void Clear()
    {
        foreach (Transform child in transform) Destroy(child.gameObject);
    }
}

public class Sparkle : MonoBehaviour, IPointerDownHandler
{
    const float Life = 3.5f;
    static readonly Color Gold = new Color(1f, 0.92f, 0.35f);

    Transform art;
    Sequence life;
    bool collected;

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
        gameObject.AddComponent<CircleCollider2D>().radius = 0.32f;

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
        Sfx.Play("sparkle", 0.5f, 1f, 0.08f);

        if (gm.cloverSprite)
        {
            // The sparkle bursts into a clover that flies to the counter.
            gm.FlyClovers(transform.position, 1);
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
