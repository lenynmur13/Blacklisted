using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MenuController : MonoBehaviour
{
    [SerializeField] private string gameSceneName = "SampleScene"; // must match your game scene's file name exactly

    [Header("Car selector")]
    [SerializeField] private CarRoster roster;
    [SerializeField] private Image carImage;          // the Car image on the menu
    [SerializeField] private TMP_Text carNameText;
    [SerializeField] private TMP_Text carStatusText;  // lock requirement or hint
    [SerializeField] private Color lockedTint = new Color(0.06f, 0.06f, 0.08f, 1f); // silhouette for locked cars

    [Header("Car idle")]
    [SerializeField] private RectTransform car;
    [SerializeField] private float bobHeight = 8f;    // pixels of up/down, like an idling engine
    [SerializeField] private float bobSpeed = 2f;

    [Header("Play button")]
    [SerializeField] private RectTransform playButton;
    [SerializeField] private Button playButtonComponent; // disabled while a locked car is shown
    [SerializeField] private float pulseAmount = 0.05f;  // 5% grow/shrink
    [SerializeField] private float pulseSpeed = 3f;

    [Header("High score")]
    [SerializeField] private TMP_Text bestText;          // shows the saved best run

    private Vector2 carBasePos;
    private bool loading;
    private int best;
    private int viewIndex;      // car currently on screen
    private bool viewUnlocked;

    void Awake()
    {
        Time.timeScale = 1f;               // coming back from a frozen game-over screen
        carBasePos = car.anchoredPosition;

        best = PlayerPrefs.GetInt(GameManager.HighScoreKey, 0);
        bestText.text = best > 0 ? $"BEST  {best:N0}" : ""; // hidden until the first run

        viewIndex = roster.SelectedIndex(best); // open on the car you last picked
        ShowCar();
    }

    void Update()
    {
        float t = Time.time;
        car.anchoredPosition = carBasePos + Vector2.up * (Mathf.Sin(t * bobSpeed) * bobHeight);

        // only pulse when Play is actually available
        float s = viewUnlocked ? 1f + Mathf.Sin(t * pulseSpeed) * pulseAmount : 1f;
        playButton.localScale = new Vector3(s, s, 1f);

        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) PrevCar();
        if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) NextCar();

        // Enter only, not Space: holding Space would fire nitro the instant the race loads
        if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) Play();
    }

    public void NextCar() // hooked to the ▶ button
    {
        viewIndex = (viewIndex + 1) % roster.cars.Length; // wraps around
        ShowCar();
    }

    public void PrevCar() // hooked to the ◀ button
    {
        viewIndex = (viewIndex - 1 + roster.cars.Length) % roster.cars.Length; // +Length keeps it positive
        ShowCar();
    }

    void ShowCar()
    {
        CarRoster.Car c = roster.cars[viewIndex];
        viewUnlocked = roster.IsUnlocked(viewIndex, best);

        carImage.sprite = c.front != null ? c.front : c.rear;
        carImage.color = viewUnlocked ? Color.white : lockedTint; // dark tint turns it into a silhouette

        if (viewUnlocked)
        {
            carNameText.text = c.displayName;
            carStatusText.text = "◀  ▶  to choose";
            PlayerPrefs.SetInt(CarRoster.SelectedKey, viewIndex); // browsing onto an unlocked car selects it
            PlayerPrefs.Save();
        }
        else
        {
            carNameText.text = "???";
            carStatusText.text = $"LOCKED · reach {c.unlockScore:N0}";
        }

        playButtonComponent.interactable = viewUnlocked;
    }

    public void Play() // also hooked to the button's OnClick
    {
        if (loading || !viewUnlocked) return; // ignore double clicks and locked cars
        loading = true;
        SceneManager.LoadScene(gameSceneName);
    }
}