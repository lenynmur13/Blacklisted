using System.Collections.Generic;
using UnityEngine;

public class TrafficCar : MonoBehaviour
{
    public static readonly List<TrafficCar> Active = new List<TrafficCar>(); // live traffic, read by cop AI

    [SerializeField] private SpriteRenderer bodyRenderer; // the Body child, gets a random car sprite
    [SerializeField] private float ownSpeed = 4f;         // driving toward the player, on top of road scroll
    [SerializeField] private float despawnY = -8f;        // behind the camera (camera sits at y = -5)
    [SerializeField] private float hitWidth = 0.8f;       // sideways overlap that counts as a crash
    [SerializeField] private float dodgeWindow = 0.3f;    // swerve must happen this close to impact

    private RoadScroller road;

    public float X => transform.position.x;
    public float Y => transform.position.y;

    void OnEnable() => Active.Add(this);
    void OnDisable() => Active.Remove(this);

    // called by the spawner right after Instantiate, so the car knows the current road speed
    public void Init(RoadScroller roadRef, Sprite sprite)
    {
        road = roadRef;
        bodyRenderer.sprite = sprite;
    }

    void Update()
    {
        float prevY = transform.position.y;

        // closing speed = road scroll (player's speed) + the car's own speed toward us
        float closing = road.Speed + ownSpeed;
        transform.position += Vector3.down * closing * Time.deltaTime;

        CheckPass(prevY, transform.position.y);
        CheckCops(prevY, transform.position.y);

        if (transform.position.y < despawnY)
            Destroy(gameObject); // off-screen; an object pool replaces this later
    }

    // runs once, on the frame this car crosses the player's row
    void CheckPass(float prevY, float newY)
    {
        PlayerController player = PlayerController.Instance;
        if (player == null) return;

        Vector3 p = player.transform.position;
        if (!(prevY >= p.y && newY < p.y)) return; // hasn't reached the player yet, or already passed

        float x = transform.position.x;

        if (Mathf.Abs(x - p.x) < hitWidth)
        {
            GameManager.Instance.GameOver(); // swept hit: catches high-speed pass-throughs
            return;
        }

        // near miss = this car is in the lane the player just escaped, and the escape was last-second
        bool inEscapedLane = Mathf.Abs(x - player.LastLaneLeftX) < 0.1f; // NaN before the first swerve -> false
        bool lateSwerve = Time.time - player.LastLaneChangeTime <= dodgeWindow;

        if (inEscapedLane && lateSwerve)
            GameManager.Instance.NearMiss();
    }

    // same swept check against every chasing cop; traffic reaches them right after passing the player
    void CheckCops(float prevY, float newY)
    {
        for (int i = CopCar.Active.Count - 1; i >= 0; i--) // backwards: Wreck() removes from the list
        {
            CopCar cop = CopCar.Active[i];
            bool crossed = prevY >= cop.Y && newY < cop.Y;
            if (crossed && Mathf.Abs(X - cop.X) < hitWidth) cop.Wreck();
        }
    }
}