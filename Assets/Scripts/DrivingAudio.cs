using UnityEngine;

public class DrivingAudio : MonoBehaviour
{
    private enum State { Cruise, Nitro, Slowdown, Stopped }

    [Header("References")]
    [SerializeField] private Nitro nitro;
    [SerializeField] private RoadScroller road;

    [Header("Clips")]
    [SerializeField] private AudioClip[] cruiseClips;     // drive_cruise_01, _02, ... chained back to back
    [SerializeField] private bool shuffleCruise = false;  // false = in order, true = random (no immediate repeats)
    [SerializeField] private AudioClip nitroClip;         // loops while nitro is held
    [SerializeField] private AudioClip slowdownClip;      // plays once after release, then cruise resumes
    [SerializeField] private AudioClip crashClip;         // optional one-shot on game over

    [Header("Mix")]
    [SerializeField, Range(0f, 1f)] private float volume = 1f;         // master for all car sounds
    [SerializeField, Range(0f, 1f)] private float cruiseVolume = 0.7f;   // per-clip balance
    [SerializeField, Range(0f, 1f)] private float nitroVolume = 0.9f;
    [SerializeField, Range(0f, 1f)] private float slowdownVolume = 0.9f;
    [SerializeField, Range(0f, 1f)] private float crashVolume = 1f;
    [SerializeField] private float crossfadeTime = 0.35f;    // hides gaps and clicks between clips
    [SerializeField] private float gameOverFadeTime = 0.5f;

    [Header("Pitch by speed")]
    [SerializeField] private float minPitch = 1f;
    [SerializeField] private float maxPitch = 1.08f;      // subtle, recordings already have their own revs
    [SerializeField] private float pitchSpeedLow = 8f;    // road speed that maps to minPitch
    [SerializeField] private float pitchSpeedHigh = 35f;  // ~max speed with boost

    private AudioSource a, b, sfx;
    private AudioSource current, previous; // current fades in, previous fades out
    private float currentGain = 1f, previousGain = 1f; // per-clip volume travels with its player
    private float fadeT = 1f;              // 0..1 crossfade progress
    private State state;
    private int cruiseIndex = -1;
    private float masterFade = 1f;         // drops to 0 on game over
    private float playStartedAt;           // when the current clip started, for the startup grace period

    void Awake()
    {
        a = CreateSource();
        b = CreateSource();
        sfx = CreateSource(); // separate player so the crash never cuts the fade-out
        current = a;
        previous = b;
    }

    AudioSource CreateSource()
    {
        AudioSource s = gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.spatialBlend = 0f; // 2D sound: same volume regardless of position
        return s;
    }

    void Start()
    {
        state = State.Cruise;
        CrossfadeTo(NextCruiseClip(), false, cruiseVolume);
        fadeT = 1f; // first clip starts at full volume, no fade-in
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime; // keeps working while timeScale is 0 (game over)

        if (GameManager.Instance.IsGameOver && state != State.Stopped)
        {
            state = State.Stopped;
            if (crashClip && GameManager.Instance.Crashed) sfx.PlayOneShot(crashClip, volume * crashVolume); // only on an actual crash
        }

        switch (state)
        {
            case State.Cruise:
                if (nitro.IsBoosting) Enter(State.Nitro);
                else if (NearEnd()) CrossfadeTo(NextCruiseClip(), false, cruiseVolume); // chain to the next driving clip
                break;

            case State.Nitro:
                if (!nitro.IsBoosting) Enter(State.Slowdown);
                break;

            case State.Slowdown:
                if (nitro.IsBoosting) Enter(State.Nitro); // re-boost mid-slowdown
                else if (NearEnd()) Enter(State.Cruise);
                break;

            case State.Stopped:
                masterFade = Mathf.MoveTowards(masterFade, 0f, dt / gameOverFadeTime);
                break;
        }

        // crossfade between the two players, each scaled by its own clip's volume
        fadeT = Mathf.MoveTowards(fadeT, 1f, dt / crossfadeTime);
        current.volume = volume * masterFade * currentGain * fadeT;
        previous.volume = volume * masterFade * previousGain * (1f - fadeT);
        if (fadeT >= 1f && previous.isPlaying) previous.Stop();

        // slight pitch rise with speed
        float k = Mathf.InverseLerp(pitchSpeedLow, pitchSpeedHigh, road.Speed);
        a.pitch = b.pitch = Mathf.Lerp(minPitch, maxPitch, k);
    }

    void Enter(State next)
    {
        state = next;
        switch (next)
        {
            case State.Nitro:
                CrossfadeTo(nitroClip, true, nitroVolume);
                break;
            case State.Slowdown:
                if (slowdownClip) CrossfadeTo(slowdownClip, false, slowdownVolume);
                else Enter(State.Cruise); // no slowdown clip assigned: straight back to cruise
                break;
            case State.Cruise:
                CrossfadeTo(NextCruiseClip(), false, cruiseVolume);
                break;
        }
    }

    void CrossfadeTo(AudioClip clip, bool loop, float gain)
    {
        if (clip == null) return;
        (current, previous) = (previous, current);             // old current becomes the one fading out
        (currentGain, previousGain) = (gain, currentGain);     // its volume goes with it
        current.clip = clip;
        current.loop = loop;
        current.time = 0f;
        current.Play();
        playStartedAt = Time.unscaledTime;                     // start of grace period for NearEnd
        fadeT = 1f - fadeT; // if interrupted mid-fade, continue from the current mix instead of jumping
        Debug.Log($"[Audio] {state} -> playing '{clip.name}' ({clip.length:F1}s, loop={loop}, load={clip.loadState})");
    }

    bool NearEnd()
    {
        if (current.clip == null || current.loop) return false;
        if (current.clip.loadState != AudioDataLoadState.Loaded) return false; // still loading, not finished
        if (Time.unscaledTime - playStartedAt < 0.25f) return false;            // grace period while playback spins up
        if (!current.isPlaying) return true;                                    // genuinely finished
        // remaining real-time seconds; higher pitch plays faster
        float remaining = (current.clip.length - current.time) / Mathf.Max(0.01f, current.pitch);
        return remaining <= crossfadeTime;
    }

    AudioClip NextCruiseClip()
    {
        if (cruiseClips.Length == 0) return null;

        if (shuffleCruise && cruiseClips.Length > 1)
        {
            int i;
            do i = Random.Range(0, cruiseClips.Length);
            while (i == cruiseIndex); // never the same clip twice in a row
            cruiseIndex = i;
        }
        else
        {
            cruiseIndex = (cruiseIndex + 1) % cruiseClips.Length; // 01 -> 02 -> ... -> wrap
        }
        return cruiseClips[cruiseIndex];
    }
}