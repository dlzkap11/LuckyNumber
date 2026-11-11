using DG.Tweening;
using MoreMountains.Feedbacks;
using MoreMountains.Tools;
using UnityEngine;

/// <summary>
/// Game feel hub. Feel (MMF_Player) drives camera shake and hit-stop; DOTween drives particle bursts.
/// Everything is built in code so the scene needs no hand-made feedback objects.
/// </summary>
public class Juice : MonoBehaviour
{
    static Juice I;

    MMF_Player success, fail, big;

    public static void Setup(Camera cam)
    {
        DOTween.Init(recycleAllByDefault: false, useSafeMode: true, logBehaviour: LogBehaviour.ErrorsOnly)
            .SetCapacity(500, 100);

        I = new GameObject("Juice").AddComponent<Juice>();

        var shaker = cam.gameObject.AddComponent<MMPositionShaker>();
        shaker.Mode = MMPositionShaker.Modes.Transform;
        shaker.TargetTransform = cam.transform;

        if (!FindAnyObjectByType<MMTimeManager>())
            new GameObject("MMTimeManager").AddComponent<MMTimeManager>();

        I.success = I.Build("Success", shaker, 0.12f, 0.06f, 0.035f);
        I.fail = I.Build("Fail", shaker, 0.32f, 0.28f, 0.07f);
        I.big = I.Build("Big", shaker, 0.7f, 0.45f, 0f);
    }

    MMF_Player Build(string name, MMPositionShaker shaker, float shakeTime, float shakeRange, float freeze)
    {
        var go = new GameObject("Feedback_" + name);
        go.transform.SetParent(transform, false);
        var player = go.AddComponent<MMF_Player>();
        player.InitializationMode = MMFeedbacks.InitializationModes.Script;

        var shake = (MMF_PositionShake)player.AddFeedback(typeof(MMF_PositionShake));
        shake.TargetShaker = shaker;
        shake.Duration = shakeTime;
        shake.ShakeRange = shakeRange;
        shake.ShakeSpeed = 28f;
        shake.RandomizeDirection = true;
        shake.ShakeMainDirection = Vector3.up;
        shake.ShakeAltDirection = Vector3.right;
        shake.RandomizeDirectionZ = false;
        shake.AddDirectionalNoise = false;

        if (freeze > 0f)
        {
            var hitStop = (MMF_FreezeFrame)player.AddFeedback(typeof(MMF_FreezeFrame));
            hitStop.FreezeFrameDuration = freeze;
        }

        player.Initialization();
        return player;
    }

    public static void Success(Vector3 at) { if (I) I.success.PlayFeedbacks(at); }
    public static void Fail(Vector3 at) { if (I) I.fail.PlayFeedbacks(at); }
    public static void Big() { if (I) I.big.PlayFeedbacks(); }

    /// <summary>Ring of dots flying outward and fading. Pure DOTween.</summary>
    /// <param name="order">Sorting order. Use above 100 to draw over the UI canvas (e.g. on the ending panel).</param>
    public static void Burst(Vector3 at, Color color, int count = 10, float radius = 1.3f, float size = 0.22f, int order = 45)
    {
        for (int i = 0; i < count; i++)
        {
            var sr = EffectArt.Particle(EffectArt.Current ? EffectArt.Current.plus : null, "BurstDot", size, color, order);
            sr.transform.position = at;
            float angle = (i + Random.value * 0.5f) / count * Mathf.PI * 2f;
            var target = at + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * radius * Random.Range(0.7f, 1.15f);
            var go = sr.gameObject;
            DOTween.Sequence()
                .Append(sr.transform.DOMove(target, 0.45f).SetEase(Ease.OutCubic))
                .Join(sr.transform.DOScale(0f, 0.45f).SetEase(Ease.InQuad))
                .Join(sr.DOFade(0f, 0.45f).SetEase(Ease.InQuad))
                .SetLink(go)
                .OnComplete(() => Destroy(go));
        }
    }

    /// <summary>
    /// Icons (e.g. clovers) spring out of <paramref name="from"/> and fly to <paramref name="to"/> one after another.
    /// <paramref name="onArrive"/> runs once per icon as it lands.
    /// </summary>
    public static void FlyIcons(Sprite sprite, Vector3 from, Vector3 to, int count, float size, System.Action onArrive)
    {
        if (!sprite) return;
        from.z = to.z = 0f;
        for (int i = 0; i < count; i++)
        {
            var go = new GameObject("FlyingIcon");
            go.transform.position = from;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 300; // above the HUD canvas
            float scale = size / Mathf.Max(sprite.bounds.size.x, 0.01f);
            go.transform.localScale = Vector3.zero;

            var hop = from + (Vector3)(Random.insideUnitCircle.normalized * Random.Range(0.6f, 1.1f));
            DOTween.Sequence()
                .SetDelay(i * 0.08f)
                .Append(go.transform.DOScale(scale * 1.2f, 0.18f).SetEase(Ease.OutBack))
                .Join(go.transform.DOMove(hop, 0.25f).SetEase(Ease.OutQuad))
                .Join(go.transform.DORotate(new Vector3(0, 0, Random.Range(-30f, 30f)), 0.25f))
                .Append(go.transform.DOMove(to, 0.45f).SetEase(Ease.InCubic))
                .Join(go.transform.DOScale(scale * 0.7f, 0.45f).SetEase(Ease.InQuad))
                .Join(go.transform.DORotate(Vector3.zero, 0.45f))
                .SetLink(go)
                .OnComplete(() => { onArrive?.Invoke(); Destroy(go); });
        }
    }

    /// <summary>Expanding ring flash (used for blocks and lucky signs).</summary>
    public static void Ring(Vector3 at, Color color, float size = 2.2f)
    {
        // A pixel ring grows to `size` units; the placeholder is a filled disc scaled the same way.
        var ringArt = EffectArt.Current ? EffectArt.Current.ring : null;
        var sr = EffectArt.Particle(ringArt, "Ring", 0.4f, color, 44);
        sr.transform.position = at;
        var go = sr.gameObject;
        float endScale = ringArt ? size / ringArt.bounds.size.x : size;
        DOTween.Sequence()
            .Append(sr.transform.DOScale(endScale, 0.35f).SetEase(Ease.OutQuad))
            .Join(sr.DOFade(0f, 0.35f).SetEase(Ease.InQuad))
            .SetLink(go)
            .OnComplete(() => Destroy(go));
    }
}
