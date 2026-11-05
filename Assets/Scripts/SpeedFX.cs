using UnityEngine;
using UnityEngine.Rendering;

public class SpeedFX : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private RoadScroller road;
    [SerializeField] private Nitro nitro;
    [SerializeField] private Volume speedVolume;       // second global volume holding the extreme-speed look
    [SerializeField] private SpriteRenderer[] flames;  // exhaust glows on the player's car

    [Header("Speed warp")]
    [SerializeField] private float warpStartKmh = 500f;          // warp begins fading in here
    [SerializeField] private float warpFullKmh = 900f;           // full effect from here up
    [SerializeField, Range(0f, 1f)] private float nitroWarp = 0.5f; // extra warp while boosting
    [SerializeField] private float warpSmoothing = 3f;           // higher = reacts faster
    [SerializeField] private float kmhPerUnit = 15f;             // same display scale as GameManager

    [Header("Exhaust flames")]
    [SerializeField] private float flameScale = 0.35f;           // size at full nitro
    [SerializeField, Range(0f, 1f)] private float flicker = 0.3f; // random size jitter
    [SerializeField] private float flickerSpeed = 22f;
    [SerializeField] private float flameSmoothing = 10f;
    [SerializeField] private float hotExhaustKmh = 500f;         // faint glow above this, even without nitro
    [SerializeField, Range(0f, 1f)] private float hotExhaustGlow = 0.3f;

    private float warp, flame;

    void Update()
    {
        float dt = Time.unscaledDeltaTime; // keeps easing out on the frozen game-over screen
        bool over = GameManager.Instance != null && GameManager.Instance.IsGameOver;
        float kmh = road.Speed * kmhPerUnit;

        // warp: speed sets the base, nitro adds on top, capped at full effect
        float speedT = Mathf.InverseLerp(warpStartKmh, warpFullKmh, kmh);
        float warpTarget = over ? 0f : Mathf.Clamp01(speedT + (nitro.IsBoosting ? nitroWarp : 0f));
        warp = Mathf.Lerp(warp, warpTarget, 1f - Mathf.Exp(-warpSmoothing * dt)); // frame-rate independent ease
        speedVolume.weight = warp;

        // flames: full on nitro, faint when running hot, off otherwise
        float flameTarget = over ? 0f : nitro.IsBoosting ? 1f : kmh > hotExhaustKmh ? hotExhaustGlow : 0f;
        flame = Mathf.Lerp(flame, flameTarget, 1f - Mathf.Exp(-flameSmoothing * dt));

        for (int i = 0; i < flames.Length; i++)
        {
            SpriteRenderer f = flames[i];
            bool visible = flame > 0.01f;
            f.enabled = visible;
            if (!visible) continue;

            // per-flame noise so they flicker out of sync
            float n = Mathf.PerlinNoise(Time.unscaledTime * flickerSpeed, i * 7.3f) - 0.5f;
            float s = flameScale * flame * (1f + n * 2f * flicker);
            f.transform.localScale = new Vector3(s, s * 1.3f, 1f); // slightly stretched: a jet, not a ball

            Color c = f.color;
            c.a = Mathf.Clamp01(flame * 1.2f);
            f.color = c;
        }
    }
}