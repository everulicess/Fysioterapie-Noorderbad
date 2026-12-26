using TMPro;
using UnityEngine;

public class HeadAngleDebug : MonoBehaviour
{
    public HeadInput head;
    public TMP_Text readout;

    [Header("Optional bar")]
    [Tooltip("A small image that slides left/right with your head. Its parent is the bar.")]
    public RectTransform marker;
    [Tooltip("Degrees at the ends of the bar.")]
    public float barRangeDegrees = 90f;

    [Header("Calibration")]
    public float calibrationSeconds = 3f;
    public bool calibrateOnStart = true;

    bool startedFirstCalibration;
    float maxLeft, maxRight;

    /// <summary>Hook this to a UI Button's On Click to recalibrate.</summary>
    public void Calibrate()
    {
        if (head == null) return;
        head.StartCalibration(calibrationSeconds);
        ResetPeaks();
    }

    public void ResetPeaks()
    {
        maxLeft = 0f;
        maxRight = 0f;
    }

    void Update()
    {
        if (head == null || readout == null) return;

        if (calibrateOnStart && !startedFirstCalibration && head.IsTracking)
        {
            Calibrate();
            startedFirstCalibration = true;
        }

        if (head.IsCalibrating)
        {
            readout.text = "Sit up straight and look at the phone...\ncalibrating";
            return;
        }
        if (!head.IsTracking)
        {
            readout.text = "No tracking: make sure your face and both shoulders are in view";
            return;
        }

        float deg = head.TurnDegrees;
        if (deg < maxLeft) maxLeft = deg;
        if (deg > maxRight) maxRight = deg;

        readout.text =
            $"Turn {deg:+0;-0;0}°   speed {head.TurnSpeed:0}°/s\n" +
            $"max left {-maxLeft:0}°   max right {maxRight:0}°" +
            (head.ShouldersTurning ? "\nSHOULDERS TURNING" : "");

        if (marker != null)
        {
            float x = 0.5f + 0.5f * Mathf.Clamp(deg / barRangeDegrees, -1f, 1f);
            marker.anchorMin = marker.anchorMax = new Vector2(x, 0.5f);
            marker.anchoredPosition = Vector2.zero;
        }
    }
}
