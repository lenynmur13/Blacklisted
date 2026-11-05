using UnityEngine;
using UnityEngine.InputSystem; // Unity 6 default input system

public class PlayerController : MonoBehaviour
{
    public static PlayerController Instance { get; private set; } // lets traffic find the player

    [SerializeField] private float[] laneX = { -1.2f, 0f, 1.2f }; // lane centers, must match the road
    [SerializeField] private float maxLean = 10f;                  // degrees of body roll mid-change
    [SerializeField] private Transform body;                       // visual child, leans independently
    [SerializeField] private RoadScroller road;                    // current speed drives steering speed

    [Header("Lane change speed")]
    [SerializeField] private float laneChangeSpeed = 8f;           // sideways units/s at normal speeds
    [SerializeField] private float fastLaneChangeSpeed = 18f;      // sideways units/s at full speed
    [SerializeField] private float fastStartKmh = 500f;            // steering starts quickening here
    [SerializeField] private float fastFullKmh = 900f;             // fully quickened from here up
    [SerializeField] private float kmhPerUnit = 15f;               // same display scale as GameManager

    public float LastLaneChangeTime { get; private set; } = -99f;  // when the player last swerved
    public float LastLaneLeftX { get; private set; } = float.NaN;  // center of the lane they swerved out of
    public int CurrentLane => currentLane; // target lane, updated the moment a key is pressed (cops read this)

    private int currentLane = 1;         // 0 = left, 1 = middle, 2 = right
    private Quaternion bodyBaseRotation; // the camera-facing tilt, preserved under the lean

    void Awake() => Instance = this;

    void Start()
    {
        bodyBaseRotation = body.localRotation;
        Vector3 p = transform.position;
        transform.position = new Vector3(laneX[currentLane], p.y, p.z); // snap to starting lane
    }

    void Update()
    {
        HandleInput();
        MoveTowardLane();
    }

    void HandleInput()
    {
        if (GameManager.Instance.IsGameOver) return; // no steering after a crash

        Keyboard kb = Keyboard.current;
        if (kb == null) return; // no keyboard attached (phone); touch input comes later

        int before = currentLane;
        if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame)
            currentLane = Mathf.Max(0, currentLane - 1);                 // clamp at left edge
        if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame)
            currentLane = Mathf.Min(laneX.Length - 1, currentLane + 1);  // clamp at right edge

        if (currentLane != before)
        {
            LastLaneChangeTime = Time.time; // a real swerve, not a press against the edge
            LastLaneLeftX = laneX[before];  // the lane we escaped; only a car in it can be a near miss
        }
    }

    float CurrentLaneChangeSpeed()
    {
        // 0 below fastStartKmh, 1 above fastFullKmh, linear in between
        float kmh = road.Speed * kmhPerUnit;
        float t = Mathf.InverseLerp(fastStartKmh, fastFullKmh, kmh);
        return Mathf.Lerp(laneChangeSpeed, fastLaneChangeSpeed, t);
    }

    void MoveTowardLane()
    {
        Vector3 p = transform.position;
        float targetX = laneX[currentLane];
        float step = CurrentLaneChangeSpeed() * Time.deltaTime;
        float newX = Mathf.MoveTowards(p.x, targetX, step); // constant-speed slide, no overshoot
        transform.position = new Vector3(newX, p.y, p.z);

        // lean proportional to distance left to travel; 1.2 = one lane width
        float t = Mathf.Clamp((targetX - newX) / 1.2f, -1f, 1f);
        // roll around the body's own facing axis; negative = clockwise when moving right
        body.localRotation = bodyBaseRotation * Quaternion.Euler(0f, 0f, -t * maxLean);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        // fires when our trigger box overlaps any collider; only traffic counts as a crash
        if (other.TryGetComponent(out TrafficCar _))
            GameManager.Instance.GameOver();
    }
}