using UnityEngine;

[CreateAssetMenu(fileName = "CarRoster", menuName = "StreetRacer/Car Roster")]
public class CarRoster : ScriptableObject
{
    [System.Serializable]
    public class Car
    {
        public string displayName = "New Car";
        public Sprite rear;       // in-race sprite (what the player sees from behind)
        public Sprite front;      // menu showcase sprite; falls back to rear if empty
        public int unlockScore;   // best score needed; 0 = unlocked from the start
    }

    public const string SelectedKey = "SelectedCar"; // PlayerPrefs key for the chosen car

    public Car[] cars;

    public bool IsUnlocked(int index, int bestScore) => bestScore >= cars[index].unlockScore;

    // saved choice, falling back to car 0 if missing, out of range, or locked (e.g. after clearing PlayerPrefs)
    public int SelectedIndex(int bestScore)
    {
        int i = PlayerPrefs.GetInt(SelectedKey, 0);
        if (i < 0 || i >= cars.Length || !IsUnlocked(i, bestScore)) i = 0;
        return i;
    }
}