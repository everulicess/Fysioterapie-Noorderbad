using UnityEngine;

public abstract class HeadInput : MonoBehaviour
{
    [Header("Feel")]
    [Tooltip("How quickly the value follows the head. Higher = snappier, lower = smoother.")]
    [Range(1f, 30f)] public float responsiveness = 10f;

    [Tooltip("Tick this if turning your head moves things the wrong way on screen.")]
    public bool invert = false;

    [Tooltip("Seconds without a reading before we say 'I can't see you'.")]
    public float lostGraceSeconds = 0.5f;

    public bool IsTracking { get; private set; }

    public float TurnDegrees { get; private set; }

    public float TurnSpeed { get; private set; }

    public bool ShouldersTurning { get; protected set; }

    public bool IsCalibrating => calibrationTimeLeft > 0f;

    public bool LastCalibrationOk { get; private set; }

    float zeroDegrees;           // the reading that counts as 'straight ahead'
    bool hasValue;
    float lostTimer;
    float calibrationTimeLeft;
    float calibrationSum;
    int calibrationCount;

    protected abstract bool ReadDegrees(out float degrees);

    protected virtual void OnCalibrationSample() { }

    protected virtual void OnCalibrationDone(bool ok) { }

    public void StartCalibration(float seconds)
    {
        calibrationTimeLeft = Mathf.Max(0.1f, seconds);
        calibrationSum = 0f;
        calibrationCount = 0;
    }
    protected virtual void Update()
    {
        float dt = Mathf.Max(Time.deltaTime, 0.0001f);

        if (ReadDegrees(out float raw))
        {
            lostTimer = 0f;
            IsTracking = true;

            if (IsCalibrating)
            {
                calibrationSum += raw;
                calibrationCount++;
                OnCalibrationSample();
            }

            float target = raw - zeroDegrees;
            if (invert) target = -target;

            float previous = TurnDegrees;
            if (!hasValue)
            {
                TurnDegrees = target;
                hasValue = true;
            }
            else
            {
                TurnDegrees = Mathf.Lerp(TurnDegrees, target, 1f - Mathf.Exp(-responsiveness * dt));
            }

            float instantSpeed = Mathf.Abs(TurnDegrees - previous) / dt;
            TurnSpeed = Mathf.Lerp(TurnSpeed, instantSpeed, 1f - Mathf.Exp(-8f * dt));
        }
        else
        {
            lostTimer += dt;
            if (lostTimer > lostGraceSeconds) IsTracking = false;
            TurnSpeed = Mathf.Lerp(TurnSpeed, 0f, 1f - Mathf.Exp(-8f * dt));
        }

        if (IsCalibrating)
        {
            calibrationTimeLeft -= dt;
            if (calibrationTimeLeft <= 0f)
            {
                calibrationTimeLeft = 0f;
                LastCalibrationOk = calibrationCount > 0;
                if (LastCalibrationOk)
                {
                    zeroDegrees = calibrationSum / calibrationCount;
                    hasValue = false;   // jump straight to the new zero instead of sliding
                }
                OnCalibrationDone(LastCalibrationOk);
            }
        }
    }

}
