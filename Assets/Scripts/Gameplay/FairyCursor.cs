using DG.Tweening;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// The mouse cursor is the fairy: hides the OS cursor and follows the pointer with a sparkly tail.
/// With <see cref="FairyArt"/> it is a glowing orb that flaps its wings and pulls a face after each jinx
/// (<see cref="React"/>); without art it is a pair of placeholder dots.
/// </summary>
public class FairyCursor : MonoBehaviour
{
    const float FlapInterval = 0.09f;
    const float MoodSeconds = 1.0f;
    // Drawn size of the fairy (1 = its 16 PPU art). Kept small so the click point under the orb stays easy to judge.
    const float Scale = 0.5f;
    static readonly Color SadTint = new Color(0.72f, 0.78f, 1f);

    Camera cam;
    float tailTimer;
    Vector3 lastTail;

    FairyArt art;
    Transform visual;            // reactions animate this child; the root follows the pointer
    SpriteRenderer body, face, glow;
    float flapTimer;
    bool wingsUp;
    Color glowTint = Color.white; // mood tint of the halo
    float glowFade = 1f;          // drops to 0 over menu cards, where added light only greys the dark panel
    Tween moodReset, moodTween;

    public static FairyCursor Create(FairyArt art)
    {
        var fairy = new GameObject("FairyCursor").AddComponent<FairyCursor>();
        fairy.Build(art);
        return fairy;
    }

    void Awake() => cam = Camera.main;

    void Build(FairyArt fairyArt)
    {
        visual = new GameObject("Visual").transform;
        visual.SetParent(transform, false);
        visual.localScale = Vector3.one * Scale;
        art = fairyArt && fairyArt.wingsUp ? fairyArt : null;

        if (!art)
        {
            Placeholder.Dot(visual, "Glow", 0.6f, new Color(0.7f, 1f, 0.6f, 0.35f), 1000);
            Placeholder.Dot(visual, "Body", 0.3f, new Color(0.85f, 1f, 0.55f), 1001);
            return;
        }

        glow = Part("Glow", art.glow, 1000);
        if (art.glowMaterial) glow.sharedMaterial = art.glowMaterial;
        body = Part("Body", art.wingsUp, 1001);
        face = Part("Face", art.calm, 1002);
        wingsUp = true;
        // The halo breathes slowly.
        glow.transform.DOScale(1.12f, 0.7f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(gameObject);
    }

    SpriteRenderer Part(string name, Sprite sprite, int order)
    {
        var sr = new GameObject(name).AddComponent<SpriteRenderer>();
        sr.transform.SetParent(visual, false);
        sr.sprite = sprite;
        sr.sortingOrder = order;
        return sr;
    }

    /// <summary>Pull a face for a moment: happy (blocked / lucky seen), sad (jinxed), oops (blocked a lucky sign).</summary>
    public void React(FairyMood mood)
    {
        if (!art) return;
        face.sprite = art.Face(mood);
        moodTween?.Complete();
        visual.localPosition = Vector3.zero;
        body.color = Color.white;
        glowTint = Color.white;

        switch (mood)
        {
            case FairyMood.Happy:
                moodTween = visual.DOLocalJump(Vector3.zero, 0.35f * Scale, 1, 0.35f).SetLink(gameObject);
                break;
            case FairyMood.Sad:
                // The light dims and droops a little.
                body.color = SadTint;
                glowTint = new Color(SadTint.r, SadTint.g, SadTint.b, 0.4f);
                moodTween = visual.DOLocalMoveY(-0.15f * Scale, 0.25f).SetEase(Ease.OutQuad).SetLink(gameObject);
                break;
            case FairyMood.Oops:
                moodTween = visual.DOShakePosition(0.35f, new Vector3(0.15f, 0.05f, 0) * Scale, 25, 90, false, true).SetLink(gameObject);
                break;
        }

        moodReset?.Kill();
        moodReset = DOVirtual.DelayedCall(MoodSeconds, () =>
        {
            face.sprite = art.calm;
            body.color = Color.white;
            glowTint = Color.white;
            visual.DOLocalMove(Vector3.zero, 0.2f).SetLink(gameObject);
        }).SetLink(gameObject);
    }

    void OnEnable() => Cursor.visible = false;
    void OnDisable() => Cursor.visible = true;

    void Update()
    {
        if (art)
        {
            flapTimer -= Time.deltaTime;
            if (flapTimer <= 0f)
            {
                flapTimer = FlapInterval;
                wingsUp = !wingsUp;
                body.sprite = wingsUp ? art.wingsUp : art.wingsDown;
            }

            glowFade = Mathf.MoveTowards(glowFade, GameUI.MenuOpen ? 0f : 1f, Time.unscaledDeltaTime * 4f);
            var tint = glowTint;
            tint.a *= glowFade;
            glow.color = tint;
        }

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
            transform.DOPunchScale(Vector3.one * 0.5f, 0.2f, 6, 0.5f).SetLink(gameObject);
        }

        tailTimer -= Time.deltaTime;
        if (tailTimer <= 0f && (world - lastTail).sqrMagnitude > 0.0025f)
        {
            tailTimer = 0.03f;
            lastTail = world;
            FadeOut.Spawn(world, 0.18f * Scale, new Color(0.85f, 1f, 0.55f, 0.8f), 999, 0.4f);
        }
    }
}
