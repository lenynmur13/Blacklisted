using UnityEngine;

public class TrafficSpawner : MonoBehaviour
{
    [SerializeField] private TrafficCar carPrefab;
    [SerializeField] private RoadScroller road;
    [SerializeField] private Sprite[] carSprites;                  // random look per car
    [SerializeField] private float[] laneX = { -1.2f, 0f, 1.2f };  // same lanes as the player
    [SerializeField] private float spawnY = 50f;                   // near the horizon, inside the far tiles
    [SerializeField] private float startDelay = 1.5f;              // grace period at game start
    [SerializeField] private float kmhPerUnit = 15f;               // same display scale as GameManager

    [Header("Calm traffic")]
    [SerializeField] private float calmMinInterval = 0.6f;
    [SerializeField] private float calmMaxInterval = 1.4f;

    [Header("Danger scaling (km/h)")]
    [SerializeField] private float denseStartKmh = 300f;  // traffic starts getting denser
    [SerializeField] private float wallStartKmh = 700f;   // two-lane walls begin
    [SerializeField] private float insaneKmh = 900f;      // near-unplayable from here
    [SerializeField] private float insaneMinInterval = 0.22f;
    [SerializeField] private float insaneMaxInterval = 0.4f;
    [SerializeField, Range(0f, 1f)] private float wallChanceAtStart = 0.35f;  // at 700 km/h
    [SerializeField, Range(0f, 1f)] private float wallChanceAtInsane = 0.9f;  // at 900+ km/h

    private float timer;
    private int lastLane = -1;

    void Start() => timer = startDelay;

    void Update()
    {
        timer -= Time.deltaTime;
        if (timer > 0f) return;

        float kmh = road.Speed * kmhPerUnit;
        SpawnWave(kmh);

        // spawn gap shrinks from calm to insane between 300 and 900 km/h
        float t = Mathf.InverseLerp(denseStartKmh, insaneKmh, kmh);
        float min = Mathf.Lerp(calmMinInterval, insaneMinInterval, t);
        float max = Mathf.Lerp(calmMaxInterval, insaneMaxInterval, t);
        timer = Random.Range(min, max); // irregular rhythm feels less robotic
    }

    float WallChance(float kmh)
    {
        if (kmh < wallStartKmh) return 0f;
        float t = Mathf.InverseLerp(wallStartKmh, insaneKmh, kmh);
        return Mathf.Lerp(wallChanceAtStart, wallChanceAtInsane, t);
    }

    void SpawnWave(float kmh)
    {
        if (Random.value < WallChance(kmh))
        {
            // wall: every lane but one is blocked, so there's always exactly one way through
            int gap = Random.Range(0, laneX.Length);
            for (int i = 0; i < laneX.Length; i++)
                if (i != gap) SpawnCar(i);
            lastLane = -1; // next single car can go anywhere
        }
        else
        {
            // single car, never the same lane twice in a row so they don't stack into one column
            int lane;
            do lane = Random.Range(0, laneX.Length);
            while (lane == lastLane && laneX.Length > 1);
            lastLane = lane;
            SpawnCar(lane);
        }
    }

    void SpawnCar(int lane)
    {
        Vector3 pos = new Vector3(laneX[lane], spawnY, 0f);
        TrafficCar car = Instantiate(carPrefab, pos, Quaternion.identity);
        car.Init(road, carSprites[Random.Range(0, carSprites.Length)]);
    }
}