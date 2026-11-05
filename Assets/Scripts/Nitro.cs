using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class Nitro : MonoBehaviour
{
    [Header("Tank")]
    [SerializeField] private float drainPerSecond = 0.25f;    // full tank = 4 s of boost
    [SerializeField] private float rechargePerSecond = 0.04f; // half tank in 12.5 s, full in 25 s
    [SerializeField] private float minToActivate = 0.15f;    // stops stutter-boosting on an empty tank

    [Header("Boost")]
    [SerializeField] private float boostMultiplier = 1.8f;    // speed x1.6 while boosting
    [SerializeField] private float rampUpTime = 1.0f;        // kicks in fast
    [SerializeField] private float rampDownTime = 1.5f;       // eases off slower, feels like momentum
    [SerializeField] private float scoreMultiplier = 2f;      // reward for risk

    [Header("Feel")]
    [SerializeField] private Camera cam;
    [SerializeField] private float fovBoost = 12f;            // degrees added at full boost
    [SerializeField] private float shakeAmount = 0.03f;       // world units of camera jitter

    [Header("HUD")]
    [SerializeField] private RectTransform fillBar;           // scaled on X to show the tank
    [SerializeField] private Image fillImage;
    [SerializeField] private Color normalColor = new Color(0.22f, 0.78f, 0.91f);
    [SerializeField] private Color boostColor = Color.white;

    public float Fill { get; private set; } = 1f;             // 0..1, starts full
    public bool IsBoosting { get; private set; }
    public float SpeedMultiplier { get; private set; } = 1f;  // smoothed, read by GameManager
    public float ScoreMultiplier => IsBoosting ? scoreMultiplier : 1f;
    public void AddFill(float amount) => Fill = Mathf.Min(1f, Fill + amount); // near-miss refill

    private float baseFov;
    private Vector3 camBasePos;
    private float multVelocity; // SmoothDamp's internal state

    void Start()
    {
        baseFov = cam.fieldOfView;
        camBasePos = cam.transform.localPosition;
    }

    void Update()
    {
        bool gameOver = GameManager.Instance.IsGameOver;
        Keyboard kb = Keyboard.current;
        bool held = !gameOver && kb != null && (kb.spaceKey.isPressed || kb.leftShiftKey.isPressed);

        // hysteresis: needs minToActivate to start, but runs down to 0 once started
        if (!IsBoosting && held && Fill >= minToActivate) IsBoosting = true;
        if (IsBoosting && (!held || Fill <= 0f)) IsBoosting = false;

        // drain while boosting, recharge otherwise
        Fill = IsBoosting
            ? Mathf.Max(0f, Fill - drainPerSecond * Time.deltaTime)
            : Mathf.Min(1f, Fill + rechargePerSecond * Time.deltaTime);

        // smooth the speed change so boost feels like a kick, not a teleport
        float target = IsBoosting ? boostMultiplier : 1f;
        float smoothTime = IsBoosting ? rampUpTime : rampDownTime;
        SpeedMultiplier = Mathf.SmoothDamp(SpeedMultiplier, target, ref multVelocity, smoothTime);

        // 0..1 share of boost currently applied; scales the camera effects with it
        float k = Mathf.InverseLerp(1f, boostMultiplier, SpeedMultiplier);
        cam.fieldOfView = baseFov + fovBoost * k;
        float shake = gameOver ? 0f : shakeAmount * k; // no jitter on the frozen game-over frame
        cam.transform.localPosition = camBasePos + (Vector3)(Random.insideUnitCircle * shake);

        fillBar.localScale = new Vector3(Fill, 1f, 1f);
        fillImage.color = IsBoosting ? boostColor : normalColor;
    }
}