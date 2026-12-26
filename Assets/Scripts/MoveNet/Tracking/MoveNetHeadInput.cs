using UnityEngine;

public class MoveNetHeadInput : HeadInput
{
    [Header("Source")]
    public MoveNetRunner runner;

    [Tooltip("Keypoints below this confidence are ignored.")]
    [Range(0f, 1f)] public float minConfidence = 0.3f;

    [Header("Maths (tune with an inclinometer)")]
    [Tooltip("Nose-to-neck distance divided by shoulder width. Bigger = smaller angles.")]
    [Range(0.1f, 0.6f)] public float noseReach = 0.27f;

    [Header("Compensation check")]
    [Tooltip("If the shoulders look narrower than this fraction of the calibrated width, the trunk is turning too.")]
    [Range(0.5f, 1f)] public float shoulderTurnWarning = 0.85f;

    const int Nose = 0, LeftShoulder = 5, RightShoulder = 6;

    float lastShoulderWidth;
    float neutralShoulderWidth;
    float calibrationWidthSum;
    int calibrationWidthCount;
    protected override bool ReadDegrees(out float degrees)
    {
        degrees = 0f;
        if (runner == null || !runner.HasDetection) return false;

        var k = runner.LatestKeypoints;
        if (k == null || k.Length <= RightShoulder) return false;

        var nose = k[Nose];
        var ls = k[LeftShoulder];
        var rs = k[RightShoulder];
        if (nose.visibility < minConfidence || ls.visibility < minConfidence || rs.visibility < minConfidence)
            return false;

        float width = Mathf.Abs(ls.position.x - rs.position.x);
        if (width < 0.02f) return false;              // shoulders on top of each other: unusable

        float middle = 0.5f * (ls.position.x + rs.position.x);
        float offset = (nose.position.x - middle) / width;
        degrees = Mathf.Asin(Mathf.Clamp(offset / noseReach, -1f, 1f)) * Mathf.Rad2Deg;

        lastShoulderWidth = width;
        ShouldersTurning = neutralShoulderWidth > 0f && width < neutralShoulderWidth * shoulderTurnWarning;
        return true;
    }
    protected override void OnCalibrationSample()
    {
        calibrationWidthSum += lastShoulderWidth;
        calibrationWidthCount++;
    }
    protected override void OnCalibrationDone(bool ok)
    {
        if (ok && calibrationWidthCount > 0)
            neutralShoulderWidth = calibrationWidthSum / calibrationWidthCount;
        calibrationWidthSum = 0f;
        calibrationWidthCount = 0;
    }
}
