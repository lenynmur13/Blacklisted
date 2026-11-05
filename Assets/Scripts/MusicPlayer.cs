using UnityEngine;

public class MusicPlayer : MonoBehaviour
{
    private static MusicPlayer instance; // the one player that survives scene loads

    [SerializeField] private AudioClip[] tracks;                          // 1 = loop it, 2+ = random playlist
    [SerializeField, Range(0f, 1f)] private float volume = 0.5f;          // normal playing volume
    [SerializeField, Range(0f, 1f)] private float gameOverVolume = 0.2f;  // ducked while the run is over
    [SerializeField] private float fadeInTime = 2f;                       // seconds to reach full volume
    [SerializeField] private float duckSpeed = 1.5f;                      // volume change per second when ducking
    [SerializeField] private float switchFadeOutTime = 0.8f;              // old music fade-out before new music starts

    private AudioSource source;
    private AudioClip[] pendingTracks;   // next scene's playlist, waiting for the fade-out
    private float pendingVolume;
    private int lastIndex = -1;          // avoids playing the same song twice in a row
    private float startedAt;             // grace period while a clip spins up

    void Awake()
    {
        if (instance != null)
        {
            // same playlist (pressing R): keep the current song going
            // different playlist (menu <-> race): hand it to the surviving player
            if (!SamePlaylist(instance.tracks, tracks)) instance.SwitchTo(tracks, volume);
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject); // lives outside the scene, so loads don't touch it

        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f; // 2D: no positional falloff
        source.volume = 0f;       // starts silent, fades in
        PlayNext();
    }

    static bool SamePlaylist(AudioClip[] a, AudioClip[] b)
    {
        if (a == null || b == null || a.Length != b.Length) return false;
        for (int i = 0; i < a.Length; i++)
            if (a[i] != b[i]) return false;
        return true;
    }

    void SwitchTo(AudioClip[] newTracks, float vol)
    {
        pendingTracks = newTracks;
        pendingVolume = vol;
    }

    void PlayNext()
    {
        if (tracks == null || tracks.Length == 0) return;

        int i = 0;
        if (tracks.Length > 1)
        {
            do i = Random.Range(0, tracks.Length);
            while (i == lastIndex); // never the same song back to back
        }
        lastIndex = i;

        source.clip = tracks[i];
        source.loop = tracks.Length == 1; // a single track loops; a playlist moves on when a song ends
        source.time = 0f;
        source.Play();
        startedAt = Time.unscaledTime;
    }

    bool SongFinished()
    {
        if (source.loop || source.clip == null) return false;
        if (Time.unscaledTime - startedAt < 0.5f) return false;                         // still spinning up
        return !source.isPlaying || source.time >= source.clip.length - 0.05f;          // reached the end
    }

    void Update()
    {
        if (source == null) return; // duplicate copy waiting to be destroyed
        float dt = Time.unscaledDeltaTime; // works while the game is frozen

        if (pendingTracks != null)
        {
            // fade the old music out, then start the new playlist from silence
            source.volume = Mathf.MoveTowards(source.volume, 0f, dt / switchFadeOutTime);
            if (source.volume <= 0f)
            {
                tracks = pendingTracks;
                volume = pendingVolume;
                pendingTracks = null;
                lastIndex = -1;
                PlayNext(); // the normal fade-in below brings it up
            }
            return;
        }

        if (SongFinished()) PlayNext(); // random next song in the race playlist

        // GameManager only exists in the race scene; on the menu this is simply false
        bool over = GameManager.Instance != null && GameManager.Instance.IsGameOver;
        float target = over ? gameOverVolume : volume;
        float rate = over ? duckSpeed : volume / fadeInTime; // quicker drop on a crash, gentle rise back
        source.volume = Mathf.MoveTowards(source.volume, target, rate * dt);
    }
}