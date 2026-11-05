using TMPro;
using UnityEngine;

public class PursuitManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CopCar copPrefab;
    [SerializeField] private RoadScroller road;
    [SerializeField] private Nitro nitro;            // player's boost: the cops can't answer it
    [SerializeField] private TMP_Text pursuitText;   // cops left + warnings
    [SerializeField] private TMP_Text introText;     // goal + controls at the start of a run
    [SerializeField] private AudioClip sirenClip;    // optional looping siren
    [SerializeField, Range(0f, 1f)] private float sirenVolume = 1f; // loudest the siren gets (when cops are on your bumper)

    [Header("Pursuit")]
    [SerializeField] private float[] laneX = { -1.2f, 0f, 1.2f };
    [SerializeField] private int[] startLanes = { 0, 2, 1 };                  // one cop per entry
    [SerializeField] private float[] formationOffsets = { 0f, 0.15f, 0.3f };  // staggered so they don't overlap
    [SerializeField] private float spawnDelay = 6f;
    [SerializeField] private float maxGap = 1.6f;          // farthest they trail normally
    [SerializeField] private float gapPerKmh = 0.002f;     // gap change per second per km/h of difference
    [SerializeField] private float warningGap = 0.5f;
    [SerializeField] private float kmhPerUnit = 15f;

    [Header("Nitro advantage (player only)")]
    [SerializeField] private float boostMaxGap = 3.2f;     // nitro can push them past their normal limit, off screen
    [SerializeField] private float boostPullAway = 1f;     // minimum units/s gained while boosting, even below their pace
    [SerializeField] private float catchUpSpeed = 0.4f;    // units/s they claw back to formation after the boost

    [Header("Cop pace (rises during the chase)")]
    [SerializeField] private float copPaceStartKmh = 230f;
    [SerializeField] private float copPaceRampPerSec = 2.5f; // km/h added every second of pursuit
    [SerializeField] private float copPaceMaxKmh = 560f;     // stays under 600 so escaping is always possible

    [Header("Cop AI")]
    [SerializeField] private float dumbStartKmh = 600f;      // below this cops dodge perfectly
    [SerializeField] private float dumbFullKmh = 900f;
    [SerializeField, Range(0f, 1f)] private float dodgeAtDumbStart = 0.8f;
    [SerializeField, Range(0f, 1f)] private float dodgeAtDumbFull = 0.1f;
    [SerializeField] private float smartReaction = 0.9f;     // seconds of road scanned ahead below 600
    [SerializeField] private float dumbReaction = 0.3f;      // ... at 900+

    [Header("Ram attacks")]
    [SerializeField] private float attackIntervalMin = 9f;
    [SerializeField] private float attackIntervalMax = 14f;
    [SerializeField, Range(0.3f, 1f)] private float angerPerWreck = 0.85f; // interval multiplier per wrecked cop
    [SerializeField] private float noRamAboveKmh = 600f;     // cops are too busy surviving traffic up here

    [Header("Rewards")]
    [SerializeField] private int copDownPoints = 5000;
    [SerializeField] private int ramDodgePoints = 1500;
    [SerializeField] private float escapeDelay = 1f;         // let the last spin-out play before the win screen

    [Header("Intro")]
    [SerializeField] private float introTime = 5f;

    public float Gap { get; private set; }
    public float Kmh => road.Speed * kmhPerUnit;
    public float CurrentPaceKmh => Mathf.Min(copPaceMaxKmh, copPaceStartKmh + copPaceRampPerSec * chaseTime);

    private int copsTotal, copsWrecked;
    private bool spawned;
    private float timer, chaseTime, attackTimer;
    private AudioSource siren;

    void Awake()
    {
        Gap = maxGap; // cops arrive from the back of the formation

        introText.text =
            "ESCAPE THE COPS\n" +
            "<size=55%>Push past 600 km/h: they lose control and crash into traffic\n" +
            "A swerving cop is about to RAM: switch lanes or hit NITRO!\n" +
            "←/→ or A/D steer · hold SPACE for nitro · dodge late for NEAR MISS</size>";

        if (sirenClip != null)
        {
            siren = gameObject.AddComponent<AudioSource>();
            siren.clip = sirenClip;
            siren.loop = true;
            siren.volume = 0f;
            siren.spatialBlend = 0f;
        }
    }

    void Update()
    {
        GameManager gm = GameManager.Instance;
        timer += Time.deltaTime;
        introText.alpha = Mathf.Clamp01(introTime - timer); // holds, then fades over the last second

        if (gm.IsGameOver)
        {
            if (siren) siren.volume = 0f;
            return;
        }

        if (!spawned)
        {
            pursuitText.text = $"COPS INCOMING  {Mathf.CeilToInt(spawnDelay - timer)}";
            if (timer >= spawnDelay) SpawnCops();
            return;
        }

        if (copsWrecked >= copsTotal) return; // escape already triggered

        chaseTime += Time.deltaTime;
        UpdateGap();
        if (Gap <= 0f) { gm.Busted(); return; }

        ScheduleAttacks();
        UpdateHud();
    }

    void UpdateGap()
    {
        float dt = Time.deltaTime;
        float rate = (Kmh - CurrentPaceKmh) * gapPerKmh; // + you're pulling away, - they're closing

        if (nitro.IsBoosting)
        {
            // nitro is player-only: always gains ground, and can push them beyond their normal limit
            Gap = Mathf.Min(boostMaxGap, Gap + Mathf.Max(rate, boostPullAway) * dt);

            // nobody can follow through on a ram while you're boosting
            foreach (CopCar c in CopCar.Active) c.CancelAttack();
        }
        else if (Gap > maxGap)
        {
            // after a boost they slowly claw back into formation (faster if you're also slow)
            Gap = Mathf.Max(maxGap, Gap - Mathf.Max(catchUpSpeed, -rate) * dt);
        }
        else
        {
            Gap = Mathf.Min(maxGap, Gap + rate * dt); // normal chase
        }
    }

    void SpawnCops()
    {
        spawned = true;
        copsTotal = startLanes.Length;
        for (int i = 0; i < copsTotal; i++)
        {
            CopCar cop = Instantiate(copPrefab, new Vector3(laneX[startLanes[i]], -20f, 0f), Quaternion.identity);
            cop.Init(this, road, laneX, startLanes[i], formationOffsets[i]); // Init snaps it into formation
        }
        attackTimer = attackIntervalMax; // first ram after the player has had time to settle
        if (siren) siren.Play();
    }

    void ScheduleAttacks()
    {
        attackTimer -= Time.deltaTime;
        if (attackTimer > 0f) return;

        // no new rams while you're boosting or above 600: check again shortly
        if (nitro.IsBoosting || Kmh >= noRamAboveKmh) { attackTimer = 2f; return; }

        foreach (CopCar c in CopCar.Active)
            if (c.Attacking) return; // one ram at a time keeps it readable and fair

        // prefer a cop already in the player's lane, otherwise the lead cop
        int pl = PlayerLane();
        CopCar pick = null;
        foreach (CopCar c in CopCar.Active)
            if (c.Lane == pl) { pick = c; break; }
        if (pick == null && CopCar.Active.Count > 0) pick = CopCar.Active[0];
        if (pick == null) return;

        pick.StartAttack();
        float anger = Mathf.Pow(angerPerWreck, copsWrecked); // fewer cops left = a bit more desperate
        attackTimer = Random.Range(attackIntervalMin, attackIntervalMax) * anger;
    }

    void UpdateHud()
    {
        bool ramming = false;
        foreach (CopCar c in CopCar.Active)
            if (c.Threatening) { ramming = true; break; }

        bool blink = Mathf.FloorToInt(Time.time * 6f) % 2 == 0;
        string warning =
            ramming && blink ? "\n<color=#FF3B3B>RAM INCOMING — SWITCH LANES!</color>" :
            Gap < warningGap && blink ? "\n<color=#FF3B3B>THEY'RE ON YOU — SPEED UP!</color>" : "";

        int left = copsTotal - copsWrecked;
        pursuitText.text = $"COPS  {left}/{copsTotal}" + warning;

        // louder when close, fades as nitro pushes them back
        float closeness = 1f - Mathf.Clamp01(Gap / boostMaxGap);
        if (siren) siren.volume = Mathf.Lerp(0.15f, 1f, closeness) * sirenVolume * left / copsTotal; // far = quieter, close = full slider value
    }

    // ---------- queries used by CopCar ----------

    public int PlayerLane() => PlayerController.Instance.CurrentLane; // the lane you're heading to, not where you are mid-swerve

    public int DesiredLane(CopCar cop)
    {
        int playerLane = PlayerLane();
        if (cop.Attacking) return playerLane;      // the attacker lines up behind you

        int role = CopCar.Active.IndexOf(cop);
        if (role <= 0) return playerLane;          // lead cop tails your lane

        // flankers cover the other lanes, so whichever way you swerve a cop is already behind you
        int k = 0;
        for (int l = 0; l < laneX.Length; l++)
        {
            if (l == playerLane) continue;
            if (++k == role) return l;
        }
        return cop.Lane;
    }

    public float DodgeChance()
    {
        if (Kmh < dumbStartKmh) return 1f;                               // perfect below 600
        float t = Mathf.InverseLerp(dumbStartKmh, dumbFullKmh, Kmh);
        return Mathf.Lerp(dodgeAtDumbStart, dodgeAtDumbFull, t);         // falls apart toward 900
    }

    public float ReactionTime()
    {
        float t = Mathf.InverseLerp(dumbStartKmh, dumbFullKmh, Kmh);
        return Mathf.Lerp(smartReaction, dumbReaction, t);               // sees less road the faster you go
    }

    public bool LaneHasCopNear(int lane, float y, CopCar self)
    {
        foreach (CopCar c in CopCar.Active)
            if (c != self && c.Lane == lane && Mathf.Abs(c.Y - y) < 0.6f) return true;
        return false;
    }

    // ---------- events ----------

    public void OnRamDodged() => GameManager.Instance.AddBonus(ramDodgePoints, "RAM DODGED!");

    public void OnCopWrecked()
    {
        copsWrecked++;
        GameManager.Instance.AddBonus(copDownPoints, "COP DOWN!");

        if (copsWrecked >= copsTotal)
        {
            pursuitText.text = "";
            if (siren) siren.Stop();
            Invoke(nameof(FinishEscape), escapeDelay);
        }
    }

    void FinishEscape()
    {
        if (!GameManager.Instance.IsGameOver) GameManager.Instance.Escaped(); // a crash during the delay still counts as a loss
    }
}