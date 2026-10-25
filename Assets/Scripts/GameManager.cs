using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; } // global access: GameManager.Instance.GameOver()

    [Header("References")]
    [SerializeField] private RoadScroller road;
    [SerializeField] private GameObject gameOverPanel; // UI shown on crash, hidden at start
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text speedText;

    [Header("Speed")]
    [SerializeField] private float startSpeed = 8f;     // world units per second at the start
    [SerializeField] private float maxSpeed = 22f;      // cap so it never becomes unplayable
    [SerializeField] private float acceleration = 0.15f; // units/s gained per second (~90s to max)
    [SerializeField] private float kmhPerUnit = 15f;    // display scale: 8 u/s -> 120 km/h

    [Header("Score")]
    [SerializeField] private float pointsPerUnit = 10f; // points per world unit of distance

    public bool IsGameOver { get; private set; }
    public float CruiseSpeed { get; private set; }      // ramped speed; turbo will multiply on top
    public float Score { get; private set; }

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;            // reset in case we reloaded from a frozen game
        gameOverPanel.SetActive(false);
        CruiseSpeed = startSpeed;
        road.Speed = startSpeed;        // in sync before the first Update of any script
    }

    void Update()
    {
        if (IsGameOver)
        {
            // Update still runs at timeScale 0, so input keeps working while frozen
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); // reload = fresh run
            return;
        }

        // linear ramp toward the cap; MoveTowards never overshoots maxSpeed
        CruiseSpeed = Mathf.MoveTowards(CruiseSpeed, maxSpeed, acceleration * Time.deltaTime);
        road.Speed = CruiseSpeed;

        // distance-based score: faster driving earns points faster
        Score += road.Speed * pointsPerUnit * Time.deltaTime;

        UpdateHud();
    }

    void UpdateHud()
    {
        scoreText.text = Mathf.FloorToInt(Score).ToString("N0");               // 12,480 style
        speedText.text = Mathf.RoundToInt(road.Speed * kmhPerUnit) + " km/h";
    }

    public void GameOver()
    {
        if (IsGameOver) return;         // ignore extra hits in the same crash
        IsGameOver = true;
        Time.timeScale = 0f;            // freezes everything that uses deltaTime: road, traffic, spawner
        gameOverPanel.SetActive(true);
    }
}