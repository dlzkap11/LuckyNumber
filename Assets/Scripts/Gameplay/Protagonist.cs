using System.Collections;
using UnityEngine;

/// <summary>The oblivious office worker. Placeholder: boxes + a text face (calm / shocked / happy).</summary>
public class Protagonist : MonoBehaviour
{
    public const string Calm = "- _ -";
    public const string Shocked = "O o O";
    public const string Happy = "^ u ^";

    TextMesh face;
    Vector3 home;
    Coroutine routine;

    public Vector3 Eye => home + new Vector3(0.45f, 1.75f, 0);

    public static Protagonist Create(Vector3 position)
    {
        var go = new GameObject("Protagonist");
        go.transform.position = position;
        var p = go.AddComponent<Protagonist>();
        p.home = position;
        Placeholder.Box(go.transform, "Body", new Vector2(2.2f, 2.6f), new Color(0.25f, 0.35f, 0.55f), 2)
            .transform.localPosition = new Vector3(0, -0.6f, 0);
        Placeholder.Box(go.transform, "Head", new Vector2(1.7f, 1.5f), new Color(0.96f, 0.8f, 0.66f), 3)
            .transform.localPosition = new Vector3(0, 1.55f, 0);
        p.face = Placeholder.Label(go.transform, Calm, 0.42f, new Color(0.15f, 0.12f, 0.1f), 4);
        p.face.transform.localPosition = new Vector3(0.1f, 1.55f, 0);
        return p;
    }

    public void React(string expression, bool shake)
    {
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(ReactRoutine(expression, shake));
    }

    IEnumerator ReactRoutine(string expression, bool shake)
    {
        face.text = expression;
        float t = 0f;
        while (t < 0.8f)
        {
            t += Time.deltaTime;
            if (shake && t < 0.45f)
                transform.position = home + (Vector3)(Random.insideUnitCircle * 0.12f);
            else
                transform.position = home;
            yield return null;
        }
        transform.position = home;
        face.text = Calm;
        routine = null;
    }
}
