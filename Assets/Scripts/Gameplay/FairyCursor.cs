using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>The mouse cursor is the fairy: hides the OS cursor and follows the pointer with a sparkly tail.</summary>
public class FairyCursor : MonoBehaviour
{
    Camera cam;
    float tailTimer;
    Vector3 lastTail;

    void Awake()
    {
        cam = Camera.main;
        Placeholder.Dot(transform, "Glow", 0.6f, new Color(0.7f, 1f, 0.6f, 0.35f), 1000);
        Placeholder.Dot(transform, "Body", 0.3f, new Color(0.85f, 1f, 0.55f), 1001);
    }

    void OnEnable() => Cursor.visible = false;
    void OnDisable() => Cursor.visible = true;

    void Update()
    {
        var pointer = Pointer.current;
        if (pointer == null || !cam) return;

        Vector3 world = cam.ScreenToWorldPoint(pointer.position.ReadValue());
        world.z = 0;
        transform.position = world;

        if (pointer.press.wasPressedThisFrame)
        {
            Juice.Ring(world, new Color(0.85f, 1f, 0.55f, 0.8f), 1.1f);
            Sfx.Play("tap", 0.2f, 1f, 0.1f);
            transform.DOKill(true);
            transform.DOPunchScale(Vector3.one * 0.5f, 0.2f, 6, 0.5f);
        }

        tailTimer -= Time.deltaTime;
        if (tailTimer <= 0f && (world - lastTail).sqrMagnitude > 0.0025f)
        {
            tailTimer = 0.03f;
            lastTail = world;
            FadeOut.Spawn(world, 0.18f, new Color(0.85f, 1f, 0.55f, 0.8f), 999, 0.4f);
        }
    }
}
