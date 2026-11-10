using UnityEngine;

/// <summary>Short feedback text that drifts up and fades.</summary>
public class FloatingText : MonoBehaviour
{
    const float Life = 1.1f;
    TextMesh tm;
    float age;

    public static void Spawn(Vector3 pos, string text, Color color, float height = 0.45f)
    {
        var go = new GameObject("FloatingText");
        go.transform.position = pos;
        var ft = go.AddComponent<FloatingText>();
        ft.tm = Placeholder.Label(go.transform, text, height, color, 500);
    }

    void Update()
    {
        age += Time.deltaTime;
        transform.position += Vector3.up * (1.2f * Time.deltaTime);
        var c = tm.color;
        c.a = 1f - Mathf.Clamp01(age / Life);
        tm.color = c;
        if (age >= Life) Destroy(gameObject);
    }
}
