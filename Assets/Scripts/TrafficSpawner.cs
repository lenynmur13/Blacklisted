using UnityEngine;

public class TrafficSpawner : MonoBehaviour
{
    [SerializeField] private TrafficCar carPrefab;
    [SerializeField] private RoadScroller road;
    [SerializeField] private Sprite[] carSprites;                  // random look per car
    [SerializeField] private float[] laneX = { -1.2f, 0f, 1.2f };  // same lanes as the player
    [SerializeField] private float spawnY = 50f;                   // near the horizon, inside the far tiles
    [SerializeField] private float minInterval = 0.6f;
    [SerializeField] private float maxInterval = 1.4f;
    [SerializeField] private float startDelay = 1.5f;              // grace period at game start

    private float timer;
    private int lastLane = -1;

    void Start() => timer = startDelay;

    void Update()
    {
        timer -= Time.deltaTime;
        if (timer > 0f) return;

        Spawn();
        timer = Random.Range(minInterval, maxInterval); // irregular rhythm feels less robotic
    }

    void Spawn()
    {
        // never repeat the previous lane back to back, so cars don't stack into a single column
        int lane;
        do lane = Random.Range(0, laneX.Length);
        while (lane == lastLane && laneX.Length > 1);
        lastLane = lane;

        Vector3 pos = new Vector3(laneX[lane], spawnY, 0f);
        TrafficCar car = Instantiate(carPrefab, pos, Quaternion.identity);
        car.Init(road, carSprites[Random.Range(0, carSprites.Length)]);
    }
}