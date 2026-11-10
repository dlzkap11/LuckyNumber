using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Spawns clickable luck fragments during quiet moments (the clicker part).</summary>
public class SparkleSpawner : MonoBehaviour
{
    public float minInterval = 0.9f;
    public float maxInterval = 1.8f;
    public Rect area = new Rect(-8.6f, -4.6f, 17.2f, 8.2f);

    float timer;

    void OnEnable() => timer = 1f;

    void Update()
    {
        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = Random.Range(minInterval, maxInterval);

        var go = new GameObject("Sparkle");
        go.transform.SetParent(transform, false);
        go.transform.position = new Vector3(
            Random.Range(area.xMin, area.xMax), Random.Range(area.yMin, area.yMax), 0);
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
    float age;
    SpriteRenderer sr;

    void Awake()
    {
        sr = Placeholder.Dot(transform, "Body", 0.45f, new Color(1f, 0.92f, 0.35f), 30);
        gameObject.AddComponent<CircleCollider2D>().radius = 0.32f;
    }

    void Update()
    {
        age += Time.deltaTime;
        float pulse = 1f + 0.15f * Mathf.Sin(age * 9f);
        transform.localScale = Vector3.one * pulse;
        var c = sr.color;
        c.a = Mathf.Clamp01((Life - age) * 2f);
        sr.color = c;
        if (age >= Life) Destroy(gameObject);
    }

    public void OnPointerDown(PointerEventData e)
    {
        GameManager.I.CollectSparkle(transform.position);
        Destroy(gameObject);
    }
}
