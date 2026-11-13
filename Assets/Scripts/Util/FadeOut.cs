using UnityEngine;

/// <summary>Shrinks and fades a sprite, then destroys it. Used for the fairy tail and pop effects.</summary>
public class FadeOut : MonoBehaviour
{
    public float life = 0.35f;
    public float growth;
    SpriteRenderer sr;
    Vector3 startScale;
    float startAlpha = 1f;
    float age;

    public static void Spawn(Vector3 pos, float diameter, Color color, int order, float life, float growth = -1f)
    {
        // A pixel cross sparkle when the effect art exists (the fairy's tail), else a soft dot.
        var sr = EffectArt.Particle(EffectArt.Current ? EffectArt.Current.plus : null, "Fx", diameter, color, order);
        sr.transform.position = pos;
        var f = sr.gameObject.AddComponent<FadeOut>();
        f.life = life;
        f.growth = growth;
    }

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
    }

    void Start()
    {
        startScale = transform.localScale;
        startAlpha = sr.color.a; // fade from the tint's own alpha, not from opaque
    }

    void Update()
    {
        age += Time.deltaTime;
        float t = Mathf.Clamp01(age / life);
        transform.localScale = startScale * Mathf.Max(0f, 1f + growth * t);
        var c = sr.color;
        c.a = startAlpha * (1f - t);
        sr.color = c;
        if (age >= life) Destroy(gameObject);
    }
}
