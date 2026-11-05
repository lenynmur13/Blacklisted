using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; } // global access: GameManager.Instance.GameOver()
    public const string HighScoreKey = "HighScore";          // PlayerPrefs key, shared with the menu

    [Header("References")]
    [SerializeField] private RoadScroller road;
    [SerializeField] private GameObject gameOverPanel; // UI shown when a run ends, hidden at start
    [SerializeField] private TMP_Text gameOverText;    // rewritten with the run's results
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text speedText;
    [SerializeField] private TMP_Text nearMissText;    // popup for near misses and cop takedowns
    [SerializeField] private Nitro nitro;
    [SerializeField] private CarRoster roster;         // to announce newly unlocked cars

    [Header("Speed")]
    [SerializeField] private float startSpeed = 8.67f;     // 130 km/h
    [SerializeField] private float maxSpeed = 66.6f;       // cruise cap: 999 km/h
    [SerializeField] private float topSpeed = 66.6f;       // absolute cap including nitro: 999 km/h
    [SerializeField] private float acceleration = 0.5f;    // units/s gained per second
    [SerializeField] private float nitroCruiseGain = 1.2f; // cruise speed banked per second of boost
    [SerializeField] private float kmhPerUnit = 15f;       // display scale: 1 u/s = 15 km/h

    [Header("Score")]
    [SerializeField] private float pointsPerUnit = 10f;    // points per world unit of distance

    [Header("Near miss")]
    [SerializeField] private float nearMissBasePoints = 250f; // at 100 km/h; scales linearly with speed
    [SerializeField] private float nearMissNitro = 0.12f;     // tank refill per near miss
    [SerializeField] private float comboWindow = 3f;          // seconds to chain the next one
    [SerializeField] private int maxCombo = 10;
    [SerializeField] private float popupTime = 1.2f;          // seconds the popup stays on screen

    public bool IsGameOver { get; private set; }  // true for any ending: wrecked, busted or escaped
    public bool Crashed { get; private set; }     // only the traffic-crash ending (drives the crash sound)
    public float CruiseSpeed { get; private set; }
    public float Score { get; private set; }

    private int combo;
    private float lastNearMissTime = -99f;
    private float popupTimer;

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;            // reset in case we reloaded from a frozen game
        gameOverPanel.SetActive(false);
        nearMissText.alpha = 0f;        // popup hidden until the first bonus
        CruiseSpeed = startSpeed;
        road.Speed = startSpeed;        // in sync before the first Update of any script
    }

    void Update()
    {
        if (IsGameOver)
        {
            // Update still runs at timeScale 0, so input keeps working while frozen
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.rKey.wasPressedThisFrame)
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); // reload = fresh run
            if (kb != null && kb.mKey.wasPressedThisFrame)
                SceneManager.LoadScene("Menu");                                    // back to title screen
            return;
        }

        // natural ramp toward the cruise cap
        CruiseSpeed = Mathf.MoveTowards(CruiseSpeed, maxSpeed, acceleration * Time.deltaTime);

        // nitro banks speed: part of every boost stays after release
        if (nitro.IsBoosting)
            CruiseSpeed = Mathf.Min(maxSpeed, CruiseSpeed + nitroCruiseGain * Time.deltaTime);

        // boost on top of cruise, but never past the absolute top speed
        road.Speed = Mathf.Min(topSpeed, CruiseSpeed * nitro.SpeedMultiplier);

        // distance-based score; nitro doubles it
        Score += road.Speed * pointsPerUnit * nitro.ScoreMultiplier * Time.deltaTime;

        // combo breaks if the next near miss doesn't come in time
        if (combo > 0 && Time.time - lastNearMissTime > comboWindow) combo = 0;

        UpdateHud();
        UpdatePopup();
    }

    public void NearMiss()
    {
        if (IsGameOver) return;

        // chained within the window -> combo grows, otherwise a fresh x1
        combo = Time.time - lastNearMissTime <= comboWindow ? Mathf.Min(maxCombo, combo + 1) : 1;
        lastNearMissTime = Time.time;

        float kmh = road.Speed * kmhPerUnit;
        int points = Mathf.RoundToInt(nearMissBasePoints * (kmh / 100f) * combo); // faster + chained = more
        Score += points;
        nitro.AddFill(nearMissNitro);

        ShowPopup(combo > 1 ? $"NEAR MISS x{combo}\n+{points:N0}" : $"NEAR MISS\n+{points:N0}");
    }

    public void AddBonus(int points, string label) // cop takedowns and any future pickups
    {
        if (IsGameOver) return;
        Score += points;
        ShowPopup($"{label}\n+{points:N0}");
    }

    void ShowPopup(string text)
    {
        nearMissText.text = text;
        popupTimer = popupTime; // restart the popup
    }

    void UpdatePopup()
    {
        popupTimer -= Time.deltaTime;
        nearMissText.alpha = Mathf.Clamp01(popupTimer / 0.3f); // solid, then fades out over the last 0.3 s

        // quick 130% -> 100% punch in the first 0.15 s
        float punch = Mathf.Clamp01((popupTimer - (popupTime - 0.15f)) / 0.15f);
        nearMissText.transform.localScale = Vector3.one * (1f + 0.3f * punch);
    }

    void UpdateHud()
    {
        scoreText.text = Mathf.FloorToInt(Score).ToString("N0");               // 12,480 style
        int kmh = Mathf.Min(999, Mathf.RoundToInt(road.Speed * kmhPerUnit));   // rounding never shows 1000
        speedText.text = kmh + " km/h";
    }

    // three ways a run ends
    public void GameOver() { Crashed = true; EndRun("WRECKED", "#FFFFFF"); } // hit traffic
    public void Busted() => EndRun("BUSTED", "#FF3B3B");                      // cops caught up
    public void Escaped() => EndRun("ESCAPED!", "#3BFF7A");                   // every cop wrecked = win

    void EndRun(string title, string color)
    {
        if (IsGameOver) return;         // only the first ending counts
        IsGameOver = true;
        Time.timeScale = 0f;            // freezes road, traffic, cops and spawner
        nearMissText.alpha = 0f;

        // save the best score between sessions
        int final = Mathf.FloorToInt(Score);
        int oldBest = PlayerPrefs.GetInt(HighScoreKey, 0);
        bool newBest = final > oldBest;
        int best = newBest ? final : oldBest;
        if (newBest)
        {
            PlayerPrefs.SetInt(HighScoreKey, best);
            PlayerPrefs.Save(); // write to disk now, not only on quit
        }

        // any car whose threshold this run crossed for the first time
        string unlocks = "";
        if (newBest && roster != null)
            foreach (CarRoster.Car c in roster.cars)
                if (c.unlockScore > oldBest && c.unlockScore <= best)
                    unlocks += $"<size=55%><color=#38C6E8>NEW CAR UNLOCKED: {c.displayName}</color></size>\n";

        gameOverText.text =
            $"<color={color}>{title}</color>\n" +
            $"<size=60%>Score {final:N0}</size>\n" +
            (newBest ? "<size=60%><color=#FFD23F>NEW BEST!</color></size>\n" : $"<size=60%>Best {best:N0}</size>\n") +
            unlocks +
            "<size=45%>R to restart · M for menu</size>";
        gameOverPanel.SetActive(true);
    }
}