using UnityEngine;

public class PlayerSkin : MonoBehaviour
{
    [SerializeField] private CarRoster roster;
    [SerializeField] private SpriteRenderer body; // Player's Body child

    void Awake()
    {
        // runs before the race starts, so the chosen car is in place on the first frame
        int best = PlayerPrefs.GetInt(GameManager.HighScoreKey, 0);
        CarRoster.Car car = roster.cars[roster.SelectedIndex(best)];
        if (car.rear != null) body.sprite = car.rear;
    }
}