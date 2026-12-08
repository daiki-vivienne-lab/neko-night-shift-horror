using UnityEngine;

[DisallowMultipleComponent]
public sealed class CatPunchFeedback : MonoBehaviour
{
    private const float SwingSeconds = 0.52f;
    private const float HitSeconds = 0.72f;

    private static readonly Color32 Fur = new Color32(218, 156, 99, 255);
    private static readonly Color32 DarkFur = new Color32(150, 91, 59, 255);
    private static readonly Color32 Outline = new Color32(54, 33, 27, 255);
    private static readonly Color32 Amber = new Color32(255, 218, 104, 255);

    private Texture2D paw;
    private Texture2D repairPaw;
    private Texture2D hitMark;
    private AudioSource hitSource;
    private AudioClip hitSound;
    private float punchTime;
    private bool didHit;

    private float Elapsed => Time.time - punchTime;
    internal bool SwingVisible => Elapsed < SwingSeconds;
    internal bool HitVisible => didHit && Elapsed < HitSeconds;
    internal bool UsesLeftPaw { get; private set; }
    internal int HitSoundPlayCount { get; private set; }

    internal Rect PawBounds
    {
        get
        {
            float progress = Mathf.Clamp01(Elapsed / SwingSeconds);
            float stroke = progress < 0.32f
                ? Mathf.SmoothStep(0f, 1f, progress / 0.32f)
                : Mathf.SmoothStep(1f, 0f, (progress - 0.32f) / 0.68f);
            float height = Screen.height * 0.39f;
            float width = height * 0.75f;
            float horizontal = Mathf.Lerp(0.76f, 0.56f, stroke);
            float x = Screen.width * (UsesLeftPaw ? 1f - horizontal : horizontal);
            float y = Screen.height * Mathf.Lerp(0.84f, 0.57f, stroke);
            return new Rect(x - width * 0.5f, y, width, height);
        }
    }

    private void Awake()
    {
        Clear();
    }

    internal void Play(bool hit)
    {
        punchTime = Time.time;
        UsesLeftPaw = false;
        didHit = hit;
        if (hit)
            PlayHitSound();
    }

    internal void PlayRepair()
    {
        punchTime = Time.time;
        UsesLeftPaw = true;
        didHit = false;
    }

    private void PlayHitSound()
    {
        if (hitSource == null)
        {
            hitSound = MakeHitSound();
            hitSource = gameObject.AddComponent<AudioSource>();
            hitSource.playOnAwake = false;
            hitSource.spatialBlend = 0f;
            hitSource.volume = 0.35f;
        }

        hitSource.PlayOneShot(hitSound);
        HitSoundPlayCount++;
    }

    private static AudioClip MakeHitSound()
    {
        const int sampleRate = 24000;
        const float duration = 0.09f;
        var samples = new float[Mathf.RoundToInt(sampleRate * duration)];
        var random = new System.Random(1701);
        float fast = 0f;
        float slow = 0f;
        float phase = 0f;
        for (int i = 0; i < samples.Length; i++)
        {
            float t = (float)i / sampleRate;
            float noise = (float)(random.NextDouble() * 2d - 1d);
            fast += 0.65f * (noise - fast);
            slow += 0.07f * (noise - slow);
            phase += 2f * Mathf.PI * Mathf.Lerp(1450f, 540f, t / duration) / sampleRate;
            float edge = Mathf.Clamp01(t / 0.0015f) * Mathf.Clamp01((duration - t) / 0.013f);
            // A quick, dry noise transient and a softer falling tap.
            samples[i] = edge * (0.50f * (fast - slow) * Mathf.Exp(-t / 0.015f)
                + 0.21f * Mathf.Sin(phase) * Mathf.Exp(-t / 0.009f));
        }

        var clip = AudioClip.Create("Cat punch hit", samples.Length, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    internal void Clear()
    {
        punchTime = float.NegativeInfinity;
        didHit = false;
    }

    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint)
            return;

        if (SwingVisible)
        {
            Texture2D swing;
            if (UsesLeftPaw)
            {
                if (repairPaw == null)
                    repairPaw = MakePaw(true);
                swing = repairPaw;
            }
            else
            {
                if (paw == null)
                    paw = MakePaw(false);
                swing = paw;
            }
            GUI.DrawTexture(PawBounds, swing, ScaleMode.StretchToFill, true);
        }

        if (HitVisible)
        {
            if (hitMark == null)
                hitMark = MakeHitMark();
            float size = Mathf.Max(24f, Screen.height * 0.06f);
            var bounds = new Rect((Screen.width - size) * 0.5f, (Screen.height - size) * 0.5f, size, size);
            GUI.DrawTexture(bounds, hitMark, ScaleMode.StretchToFill, true);
        }
    }

    private static Texture2D MakePaw(bool mirrored)
    {
        const int width = 36;
        const int height = 48;
        var pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                // Texture rows grow upwards. Four rounded toes sit above the foreleg.
                bool outer = x >= 8 && x <= 28 && y <= 30 || Inside(x, y, 18, 25, 16, 15)
                    || InToes(x, y, 0f);
                if (!outer)
                    continue;

                bool inner = x >= 10 && x <= 26 && y <= 30 || Inside(x, y, 18, 25, 14, 13)
                    || InToes(x, y, 1.4f);
                int column = mirrored ? width - 1 - x : x;
                pixels[y * width + column] = !inner ? Outline : (x >= 23 || y < 10 ? DarkFur : Fur);
            }
        }

        return MakeTexture(width, height, pixels);
    }

    private static bool InToes(int x, int y, float inset)
    {
        return Inside(x, y, 7, 36, 5 - inset, 8 - inset)
            || Inside(x, y, 14, 40, 5 - inset, 7 - inset)
            || Inside(x, y, 22, 40, 5 - inset, 7 - inset)
            || Inside(x, y, 29, 36, 5 - inset, 8 - inset);
    }

    private static bool Inside(int x, int y, int cx, int cy, float rx, float ry)
    {
        float dx = (x - cx) / rx;
        float dy = (y - cy) / ry;
        return dx * dx + dy * dy <= 1f;
    }

    private static Texture2D MakeHitMark()
    {
        const int size = 24;
        var pixels = new Color32[size * size];
        for (int y = 2; y < size - 2; y++)
        {
            for (int x = 2; x < size - 2; x++)
            {
                int distance = Mathf.Min(Mathf.Abs(x - y), Mathf.Abs(x + y - (size - 1)));
                if (distance <= 3)
                    pixels[y * size + x] = distance <= 1 ? Amber : Outline;
            }
        }

        return MakeTexture(size, size, pixels);
    }

    private static Texture2D MakeTexture(int width, int height, Color32[] pixels)
    {
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }

    private void OnDestroy()
    {
        Destroy(paw);
        Destroy(repairPaw);
        Destroy(hitMark);
        Destroy(hitSound);
    }
}
