using System.Collections.Generic;
using UnityEngine;

public class CopCar : MonoBehaviour
{
    public static readonly List<CopCar> Active = new List<CopCar>(); // cops still chasing; traffic checks these

    private enum Attack { None, Telegraph, Charge, Retreat }

    [Header("Parts")]
    [SerializeField] private Transform body;
    [SerializeField] private SpriteRenderer sirenRed;
    [SerializeField] private SpriteRenderer sirenBlue;

    [Header("Driving")]
    [SerializeField] private float laneChangeSpeed = 13f;     // out-steers the player (8) so they stay glued to you
    [SerializeField] private float dodgeLockTime = 0.3f;      // brief commit after a traffic dodge
    [SerializeField] private float repositionLock = 0.08f;    // near-instant follow when you change lanes
    [SerializeField] private float repositionClearance = 1f;  // x lookahead needed to pull into a lane
    [SerializeField] private float reflex = 0.3f;             // seconds needed to react; less than this = crash
    [SerializeField] private float flashRate = 6f;            // normal siren alternations per second
    [SerializeField] private float hitWidth = 0.8f;           // sideways overlap that counts as a ram

    [Header("Ram attack")]
    [SerializeField] private float telegraphTime = 1.4f;   // warning phase before the charge
    [SerializeField] private float chargeTime = 1.1f;      // seconds to reach the player's bumper
    [SerializeField] private float retreatSpeed = 2.5f;    // units/s back into formation afterwards
    [SerializeField] private float attackFlashRate = 16f;  // strobe rate while threatening

    [Header("Ram tell (body language)")]
    [SerializeField] private float weaveAmount = 0.18f;    // sideways swerve in units at full intensity
    [SerializeField] private float weaveSpeed = 9f;        // swerve frequency
    [SerializeField] private float weaveLean = 14f;        // body roll in degrees while weaving
    [SerializeField] private float windUpDistance = 0.35f; // drops back this far before charging

    [Header("Wreck")]
    [SerializeField] private float wreckSpin = 540f;       // degrees per second
    [SerializeField] private float wreckSlide = 12f;       // units per second it tumbles back
    [SerializeField] private float wreckLifetime = 1.5f;

    public float X => transform.position.x;
    public float Y => transform.position.y;
    public int Lane => lane;
    public bool Wrecked { get; private set; }
    public bool Attacking => attack != Attack.None;
    public bool Threatening => attack == Attack.Telegraph || attack == Attack.Charge; // drives the HUD warning

    private PursuitManager pursuit;
    private RoadScroller road;
    private float[] laneX;
    private int lane;
    private float baseX;               // lane position without the weave
    private float formationOffset;     // extra distance behind the shared pursuit gap
    private float dodgeLockUntil;
    private Quaternion bodyBaseRotation;
    private float wreckTimer;
    private readonly HashSet<TrafficCar> doomed = new HashSet<TrafficCar>(); // cars this cop can no longer avoid

    private Attack attack;
    private float attackTimer;
    private float lunge;               // + surges toward the player, - drops back (wind-up)
    private float chargeSpeed;

    void OnEnable() => Active.Add(this);
    void OnDisable() => Active.Remove(this);

    float ClosingSpeed => road.Speed + 4f; // traffic speed relative to the cop (road + traffic's own speed)

    public void Init(PursuitManager p, RoadScroller r, float[] lanes, int startLane, float offset)
    {
        pursuit = p;
        road = r;
        laneX = lanes;
        lane = startLane;
        baseX = laneX[lane];
        formationOffset = offset;
        bodyBaseRotation = body.localRotation;
        PlaceInFormation();
    }

    void Update()
    {
        if (pursuit == null) return;            // not initialized yet
        if (Wrecked) { UpdateWreck(); return; }

        UpdateAttack();

        bool dodged = ThinkAhead();             // survival first, re-checked every frame
        if (!dodged && attack != Attack.Charge && Time.time >= dodgeLockUntil)
            Reposition();                       // then chase (lane is locked mid-charge, so the ram is dodgeable)

        PlaceInFormation();                     // move after deciding, so reactions show the same frame
        FlashSirens();
    }

    void PlaceInFormation()
    {
        Vector3 p = transform.position;
        float playerY = PlayerController.Instance.transform.position.y;
        float behind = Mathf.Max(0f, pursuit.Gap + formationOffset - lunge); // a lunge eats into the gap

        baseX = Mathf.MoveTowards(baseX, laneX[lane], laneChangeSpeed * Time.deltaTime);

        // telegraph: weave grows from nothing to full over the first 40% of the warning
        float weave = 0f, roll = 0f;
        if (attack == Attack.Telegraph)
        {
            float intensity = Mathf.Clamp01(attackTimer / (telegraphTime * 0.4f));
            float phase = attackTimer * weaveSpeed;
            weave = Mathf.Sin(phase) * weaveAmount * intensity;
            roll = -Mathf.Cos(phase) * weaveLean * intensity; // leans into the direction it's swerving
        }

        transform.position = new Vector3(baseX + weave, playerY - behind, p.z);
        body.localRotation = bodyBaseRotation * Quaternion.Euler(0f, 0f, roll);
    }

    // ---------- ram attack ----------

    public void StartAttack()
    {
        if (attack != Attack.None) return;
        attack = Attack.Telegraph;
        attackTimer = 0f;
    }

    public void CancelAttack() // player hit nitro: the cop can't follow through
    {
        if (attack == Attack.Telegraph || attack == Attack.Charge) attack = Attack.Retreat;
    }

    void UpdateAttack()
    {
        float dt = Time.deltaTime;
        float reach = pursuit.Gap + formationOffset; // lunge needed to touch the player's bumper

        switch (attack)
        {
            case Attack.Telegraph:
                attackTimer += dt;
                // wind-up: ease back over the warning, like it's revving before the hit
                float k = attackTimer / telegraphTime;
                lunge = -windUpDistance * k * k * (3f - 2f * k); // smoothstep
                if (attackTimer >= telegraphTime)
                {
                    attack = Attack.Charge;
                    attackTimer = 0f;
                    chargeSpeed = (reach - lunge) / chargeTime; // always arrives in chargeTime, from wherever it wound up
                }
                break;

            case Attack.Charge:
                attackTimer += dt;
                lunge = Mathf.MoveTowards(lunge, reach, chargeSpeed * dt);
                if (lunge >= reach - 0.01f)
                {
                    // arrived at the player's row: same lane = rammed, otherwise the player dodged it
                    float playerX = PlayerController.Instance.transform.position.x;
                    if (Mathf.Abs(X - playerX) < hitWidth) GameManager.Instance.Busted();
                    else pursuit.OnRamDodged();
                    attack = Attack.Retreat;
                }
                else if (attackTimer >= chargeTime * 1.5f)
                {
                    attack = Attack.Retreat; // couldn't close the distance (player sped away)
                }
                break;

            case Attack.Retreat:
                lunge = Mathf.MoveTowards(lunge, 0f, retreatSpeed * dt);
                if (Mathf.Approximately(lunge, 0f)) attack = Attack.None;
                break;
        }
    }

    // ---------- perception ----------

    // the player's car blocks the view: a cop tailing you can't see traffic hidden in front of you
    bool CanSee(TrafficCar t)
    {
        Vector3 p = PlayerController.Instance.transform.position;
        bool playerInThatLane = Mathf.Abs(p.x - t.X) < 0.6f;
        bool hiddenBehindPlayer = t.Y > p.y && Y < p.y;
        return !(playerInThatLane && hiddenBehindPlayer);
    }

    TrafficCar NearestInLane(int l, float maxDist)
    {
        TrafficCar nearest = null;
        float best = float.MaxValue;
        foreach (TrafficCar t in TrafficCar.Active)
        {
            if (Mathf.Abs(t.X - laneX[l]) > 0.1f) continue; // different lane
            float d = t.Y - Y;
            if (d <= 0f || d > maxDist) continue;           // already passed, or too far to matter
            if (!CanSee(t)) continue;                       // blocked from view by the player
            if (d < best) { best = d; nearest = t; }
        }
        return nearest;
    }

    float RoomInLane(int l)
    {
        TrafficCar t = NearestInLane(l, float.MaxValue);
        return t == null ? float.MaxValue : t.Y - Y; // open road (as far as the cop can tell) = infinite room
    }

    // ---------- traffic avoidance ----------

    bool ThinkAhead()
    {
        float lookahead = ClosingSpeed * pursuit.ReactionTime(); // shrinks above 650 km/h
        TrafficCar threat = NearestInLane(lane, lookahead);
        if (threat == null) return false;          // road ahead is clear
        if (doomed.Contains(threat)) return false; // already too late for this one

        // revealed too late (you swerved out of its way at the last moment): no time to react
        float timeToImpact = (threat.Y - Y) / ClosingSpeed;
        if (timeToImpact < reflex) { doomed.Add(threat); return false; }

        // excessive speed: one roll per threat to misread it entirely
        if (Random.value > pursuit.DodgeChance()) { doomed.Add(threat); return false; }

        int best = BestEscapeLane(threat.Y - Y);
        if (best < 0) return false;                // nothing better right now; re-checked next frame

        lane = best;
        dodgeLockUntil = Time.time + dodgeLockTime;
        return true;
    }

    // any lane (even two over) whose path is crossable in time; partners' lanes only as a last resort
    int BestEscapeLane(float roomHere)
    {
        int best = -1;
        float bestScore = roomHere; // must beat staying put

        for (int t = 0; t < laneX.Length; t++)
        {
            if (t == lane) continue;

            float crossTime = Mathf.Abs(laneX[t] - laneX[lane]) / laneChangeSpeed;
            float neededRoom = ClosingSpeed * crossTime * 1.2f; // 20% safety margin

            // every lane on the way (including the target) must stay clear while the cop crosses it
            bool pathClear = true;
            int dir = t > lane ? 1 : -1;
            for (int m = lane + dir; m != t + dir; m += dir)
                if (RoomInLane(m) < neededRoom) { pathClear = false; break; }
            if (!pathClear) continue;

            float score = RoomInLane(t);
            if (pursuit.LaneHasCopNear(t, Y, this)) score *= 0.5f; // squeeze behind a partner only if it's the best option
            if (score > bestScore) { bestScore = score; best = t; }
        }
        return best;
    }

    void Reposition()
    {
        int want = pursuit.DesiredLane(this);
        if (want == lane) return;

        int step = lane + (want > lane ? 1 : -1);                     // one lane at a time
        float lookahead = ClosingSpeed * pursuit.ReactionTime() * repositionClearance;
        if (NearestInLane(step, lookahead) != null) return;           // don't pull out in front of traffic
        if (pursuit.LaneHasCopNear(step, Y, this)) return;            // formation moves stay tidy

        lane = step;
        dodgeLockUntil = Time.time + repositionLock;                  // almost no hesitation
    }

    // ---------- visuals ----------

    void FlashSirens()
    {
        float rate = Threatening ? attackFlashRate : flashRate; // fast strobe backs up the weave
        bool redPhase = Mathf.FloorToInt(Time.time * rate) % 2 == 0;
        sirenRed.enabled = redPhase;
        sirenBlue.enabled = !redPhase;
    }

    public void Wreck()
    {
        if (Wrecked) return;
        Wrecked = true;
        attack = Attack.None;
        Active.Remove(this);                     // traffic and the pursuit stop counting it
        sirenRed.enabled = sirenBlue.enabled = false;
        pursuit.OnCopWrecked();
    }

    void UpdateWreck()
    {
        wreckTimer += Time.deltaTime;
        body.localRotation = bodyBaseRotation * Quaternion.Euler(0f, 0f, wreckSpin * wreckTimer); // spin out
        transform.position += Vector3.down * wreckSlide * Time.deltaTime;                         // fall out of the chase
        if (wreckTimer >= wreckLifetime) Destroy(gameObject);
    }
}