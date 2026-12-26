using System;
using UnityEngine;

[Serializable]
public class ExerciseSettings
{
    [Tooltip("How far to turn to each side, in degrees.")]
    [Range(10f, 90f)] public float targetDegrees = 45f;

    [Tooltip("How close to the target counts as 'reached', in degrees (also the target zone size).")]
    [Range(2f, 25f)] public float toleranceDegrees = 10f;

    [Tooltip("How long to hold at the target, in seconds.")]
    [Range(0f, 10f)] public float holdSeconds = 3f;

    [Tooltip("Repetitions per side.")]
    [Range(1, 20)] public int repsPerSide = 5;

    [Tooltip("Turning faster than this (degrees per second) gets a gentle 'slow down'.")]
    [Range(20f, 300f)] public float maxTurnSpeed = 90f;

    [Tooltip("Length of timed games (Winding path, Cleaning), in seconds.")]
    [Range(20f, 300f)] public float gameSeconds = 90f;

    [Tooltip("Seconds for one full left-right-left cycle in the Winding path game.")]
    [Range(4f, 20f)] public float cycleSeconds = 10f;
}
