using UnityEngine;

public class TrafficCar : MonoBehaviour
{
    [SerializeField] private SpriteRenderer bodyRenderer; // the Body child, gets a random car sprite
    [SerializeField] private float ownSpeed = 4f;         // driving toward the player, on top of road scroll
    [SerializeField] private float despawnY = -8f;        // behind the camera (camera sits at y = -5)

    private RoadScroller road;

    // called by the spawner right after Instantiate, so the car knows the current road speed
    public void Init(RoadScroller roadRef, Sprite sprite)
    {
        road = roadRef;
        bodyRenderer.sprite = sprite;
    }

    void Update()
    {
        // closing speed = road scroll (player's speed) + the car's own speed toward us
        float closing = road.Speed + ownSpeed;
        transform.position += Vector3.down * closing * Time.deltaTime;

        if (transform.position.y < despawnY)
            Destroy(gameObject); // off-screen; an object pool replaces this later
    }
}