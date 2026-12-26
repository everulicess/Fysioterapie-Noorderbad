using System;
using System.Collections.Generic;
using UnityEngine;

public class RepRecord
{
    public int index;               // 1, 2, 3... within the session
    public int side;                // -1 = left, +1 = right
    public float startTime;         // seconds since the game started (pauses excluded)
    public float duration;          // seconds from leaving the middle to coming back
    public bool reachedTarget;      // got within the tolerance of the target angle (or beyond)
    public float timeToTarget;      // seconds from leaving the middle to reaching the target zone
    public float peakDegrees;       // furthest turn to that side, in degrees (always positive)
    public float holdSeconds;       // total time spent in the target zone during this rep
    public bool heldLongEnough;     // holdSeconds >= the prescribed hold time
    public float holdSteadiness;    // standard deviation of the angle while in the zone (lower = steadier)
    public float maxSpeed;          // fastest turn speed during this rep, degrees per second
    public bool tooFast;            // maxSpeed went over the limit
    public bool shoulders;          // the shoulder warning appeared during this rep
}
public class RepTracker 
{
    public event Action<RepRecord> RepFinished;
    public readonly List<RepRecord> reps = new List<RepRecord>();

    readonly ExerciseSettings settings;
    RepRecord current;
    float zoneSum, zoneSumSq;
    int zoneCount;

    public RepTracker(ExerciseSettings settings)
    {
        this.settings = settings;
    }

    float MiddleBand => settings.toleranceDegrees;
    float MinimumAttempt => settings.targetDegrees * 0.5f;

    /// <summary>Call once per frame while the game is playing (not while tracking is lost).</summary>
    public void Update(float angle, float speed, bool shouldersTurning, float dt, float time)
    {
        if (current == null)
        {
            if (Mathf.Abs(angle) > MiddleBand) StartRep(angle, time);
            return;
        }

        float towardSide = current.side * angle;   // positive = turned toward this rep's side

        // Back in the middle, or straight through to the other side: this rep is over.
        if (Mathf.Abs(angle) <= MiddleBand || towardSide < -MiddleBand)
        {
            EndRep(time);
            if (Mathf.Abs(angle) > MiddleBand) StartRep(angle, time);   // already turning the other way
            return;
        }

        current.peakDegrees = Mathf.Max(current.peakDegrees, towardSide);
        current.maxSpeed = Mathf.Max(current.maxSpeed, speed);
        if (speed > settings.maxTurnSpeed) current.tooFast = true;
        if (shouldersTurning) current.shoulders = true;

        // In the target zone = within the tolerance of the target, or further.
        if (towardSide >= settings.targetDegrees - settings.toleranceDegrees)
        {
            if (!current.reachedTarget)
            {
                current.reachedTarget = true;
                current.timeToTarget = time - current.startTime;
            }
            current.holdSeconds += dt;
            zoneSum += angle;
            zoneSumSq += angle * angle;
            zoneCount++;
        }
    }

    /// <summary>Close a rep that is still open when the game ends.</summary>
    public void Finish(float time)
    {
        if (current != null) EndRep(time);
    }

    void StartRep(float angle, float time)
    {
        current = new RepRecord { side = angle < 0f ? -1 : 1, startTime = time };
        zoneSum = zoneSumSq = 0f;
        zoneCount = 0;
    }

    void EndRep(float time)
    {
        var r = current;
        current = null;
        if (r.peakDegrees < MinimumAttempt) return;   // a wobble, not an attempt

        r.duration = time - r.startTime;
        r.heldLongEnough = r.holdSeconds >= settings.holdSeconds;
        if (zoneCount > 1)
        {
            float mean = zoneSum / zoneCount;
            r.holdSteadiness = Mathf.Sqrt(Mathf.Max(0f, zoneSumSq / zoneCount - mean * mean));
        }
        r.index = reps.Count + 1;
        reps.Add(r);
        RepFinished?.Invoke(r);
    }

    // ---------------------------------------------------------------- summaries for the session log

    public int Attempts(int side) => reps.FindAll(r => r.side == side).Count;
    public int Reached(int side) => reps.FindAll(r => r.side == side && r.reachedTarget).Count;
    public int Held(int side) => reps.FindAll(r => r.side == side && r.heldLongEnough).Count;
    public int TooFastCount => reps.FindAll(r => r.tooFast).Count;
    public int ShoulderCount => reps.FindAll(r => r.shoulders).Count;

    public float MeanPeak(int side)
    {
        var list = reps.FindAll(r => r.side == side);
        if (list.Count == 0) return 0f;
        float sum = 0f;
        foreach (var r in list) sum += r.peakDegrees;
        return sum / list.Count;
    }

    public float MaxPeak(int side)
    {
        float max = 0f;
        foreach (var r in reps) if (r.side == side) max = Mathf.Max(max, r.peakDegrees);
        return max;
    }

    public float MeanHoldSteadiness()
    {
        var list = reps.FindAll(r => r.reachedTarget && r.holdSteadiness > 0f);
        if (list.Count == 0) return 0f;
        float sum = 0f;
        foreach (var r in list) sum += r.holdSteadiness;
        return sum / list.Count;
    }
}
