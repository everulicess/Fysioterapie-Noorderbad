using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class KeypointOverlay : MonoBehaviour
{
    [SerializeField] MoveNetRunner runner;
    [SerializeField] TMP_Text stats;
    [Range(0f, 1f)] public float minConfidence = 0.3f;
    public float dotSize = 30f;

    static readonly int[] Shown = { 0, 5, 6 };   // nose, left shoulder, right shoulder
    static readonly Color[] Colors = { Color.yellow, Color.cyan, Color.magenta };

    RectTransform area;
    RectTransform[] dots;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        area = (RectTransform)transform;
        dots = new RectTransform[Shown.Length];
        for (int i = 0; i < Shown.Length; i++)
        {
            var go = new GameObject("Dot_" + MoveNetRunner.KeypointNames[Shown[i]], typeof(RectTransform), typeof(Image));
            go.transform.SetParent(area, false);
            var img = go.GetComponent<Image>();
            img.color = Colors[i];
            img.raycastTarget = false;
            dots[i] = (RectTransform)go.transform;
            dots[i].sizeDelta = new Vector2(dotSize, dotSize);
        }
    }

    // Update is called once per frame
    void Update()
    {
        var kps = runner != null ? runner.LatestKeypoints : null;
        for (int i = 0; i < Shown.Length; i++)
        {
            bool show = kps != null && kps[Shown[i]].visibility >= minConfidence;
            dots[i].gameObject.SetActive(show);
            if (!show) continue;
            Vector2 p = kps[Shown[i]].position;
            dots[i].anchorMin = dots[i].anchorMax = new Vector2(p.x, 1f - p.y);   // UI counts y from the bottom
            dots[i].anchoredPosition = Vector2.zero;
        }

        if (stats != null && runner != null)
        {
            stats.text = kps == null
                ? "MoveNet: waiting for first result..."
                : $"MoveNet avg {runner.AverageInferenceMs:0} ms ({runner.ResultsPerSecond:0} per s)   nose {kps[0].visibility:0.00}   " +
                  $"L shoulder {kps[5].visibility:0.00}   R shoulder {kps[6].visibility:0.00}";
        }
    }
}
