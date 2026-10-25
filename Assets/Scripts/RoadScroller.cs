using UnityEngine;

public class RoadScroller : MonoBehaviour
{
    [SerializeField] private float speed = 8f;        // world units per second
    [SerializeField] private float tileHeight = 10f;  // must match Asphalt Y scale

    public float Speed { get => speed; set => speed = value; } // GameManager will drive this later

    private Transform[] tiles;

    void Awake()
    {
        // cache every child of Road (TileA, TileB) once instead of every frame
        tiles = new Transform[transform.childCount];
        for (int i = 0; i < tiles.Length; i++) tiles[i] = transform.GetChild(i);
    }

    void Update()
    {
        float dy = speed * Time.deltaTime; // frame-rate independent movement

        foreach (Transform t in tiles)
        {
            t.localPosition += Vector3.down * dy;

            // tile is fully below the screen -> jump it above the stack
            // adding (not setting) keeps the leftover offset, so no seam or gap
            if (t.localPosition.y <= -tileHeight)
                t.localPosition += Vector3.up * tileHeight * tiles.Length;
        }
    }
}