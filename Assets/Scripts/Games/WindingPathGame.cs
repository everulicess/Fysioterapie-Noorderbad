using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class WindingPathGame : Minigame
{
    public override string Title => "Winding path";
    public override string HowToPlay => "Turn your head to keep the ball on the path.";

    [Header("Look")]
    [Tooltip("How far the path swings from the centre, as a fraction of the screen width.")]
    [Range(0.2f, 0.45f)] public float swing = 0.36f;
    [Tooltip("Height of the ball, as a fraction of the play area (0 = bottom).")]
    [Range(0.05f, 0.5f)] public float ballHeight = 0.18f;
    [Tooltip("Picture heights per second the path scrolls down.")]
    public float scrollSpeed = 0.12f;
    [Tooltip("Minimum path width as a fraction of the screen, so it never becomes a thin line.")]
    public float minPathWidth = 0.06f;

    PathRibbon path;
    RectTransform area, ball;
    Image ballImage;
    TMP_Text prompt, counter;
    Image progressFill;

    float onPathTime, trackedTime;
    int peaksLeft, peaksRight;
    bool atLeftPeak, atRightPeak;
    int tooFastCount;
    bool wasTooFast;

    static readonly Color Grass = new Color(0.16f, 0.36f, 0.26f);
    static readonly Color OnPath = new Color(0.45f, 0.90f, 0.55f);
    static readonly Color OffPath = new Color(1.00f, 0.65f, 0.30f);

    protected override void Build()
    {
        area = UIFactory.Stretch(UIFactory.Image("Grass", Root, Grass).rectTransform);

        var pathRect = UIFactory.Stretch(UIFactory.Rect("Path", area));
        path = pathRect.gameObject.AddComponent<PathRibbon>();
        path.color = new Color(0.93f, 0.86f, 0.70f);
        path.amplitude = swing;
        path.wavelength = scrollSpeed * Settings.cycleSeconds;   // so one cycle passes the ball in cycleSeconds
        path.scrollSpeed = scrollSpeed;
        float halfWidth = swing * Settings.toleranceDegrees / Settings.targetDegrees;
        path.width = Mathf.Max(minPathWidth, 2f * halfWidth);
        path.StartAt(ballHeight);   // start centred under the ball, so nobody has to chase it

        ballImage = UIFactory.Image("Ball", area, OnPath, UIFactory.Circle);
        ball = ballImage.rectTransform;
        ball.sizeDelta = new Vector2(90, 90);

        prompt = UIFactory.Text("Prompt", Root, "Follow the path", 48, TextAlignmentOptions.Center, Color.white);
        UIFactory.Place(prompt.rectTransform, new Vector2(0.5f, 1f), new Vector2(1000, 100), new Vector2(0, -80));

        counter = UIFactory.Text("Counter", Root, "", 36, TextAlignmentOptions.Center, new Color(1, 1, 1, 0.85f));
        UIFactory.Place(counter.rectTransform, new Vector2(0.5f, 0f), new Vector2(1000, 70), new Vector2(0, 50));

        var bar = UIFactory.Image("TimeBar", Root, new Color(0, 0, 0, 0.3f)).rectTransform;
        UIFactory.Place(bar, new Vector2(0.5f, 1f), new Vector2(900, 18), new Vector2(0, -150));
        progressFill = UIFactory.Image("Fill", bar, new Color(1, 1, 1, 0.7f));
        var fill = progressFill.rectTransform;
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = new Vector2(0f, 1f);
        fill.offsetMin = fill.offsetMax = Vector2.zero;

        onPathTime = trackedTime = 0f;
        peaksLeft = peaksRight = tooFastCount = 0;
        atLeftPeak = atRightPeak = wasTooFast = false;
    }

    protected override void Tick(float dt)
    {
        // Head angle -> ball position. +/- target degrees = the outer swing of the path.
        float normalized = Mathf.Clamp(Head.TurnDegrees / Settings.targetDegrees, -1.25f, 1.25f);
        float ballX = 0.5f + swing * normalized;

        Rect r = area.rect;
        ball.anchorMin = ball.anchorMax = Vector2.zero;
        ball.anchoredPosition = new Vector2(ballX * r.width, ballHeight * r.height);

        float centre = path.CenterAt(ballHeight);
        bool onPath = Mathf.Abs(ballX - centre) <= path.HalfWidth;
        ballImage.color = onPath ? OnPath : OffPath;

        // The path only moves on while the ball is on it.
        if (onPath) path.Advance(dt);

        trackedTime += dt;
        if (onPath) onPathTime += dt;

        // Count reaching the outer swings while on the path (a 'peak' = a full turn to that side).
        float tolNorm = Settings.toleranceDegrees / Settings.targetDegrees;
        if (onPath && normalized <= -1f + tolNorm && !atLeftPeak) { peaksLeft++; atLeftPeak = true; }
        if (onPath && normalized >= 1f - tolNorm && !atRightPeak) { peaksRight++; atRightPeak = true; }
        if (normalized > -0.5f) atLeftPeak = false;
        if (normalized < 0.5f) atRightPeak = false;

        bool tooFast = Head.TurnSpeed > Settings.maxTurnSpeed;
        if (tooFast && !wasTooFast) tooFastCount++;
        wasTooFast = tooFast;

        if (Head.ShouldersTurning) prompt.text = "Keep your shoulders still";
        else if (tooFast) prompt.text = "Nice and slow...";
        else prompt.text = onPath ? "Follow the path" : (ballX < centre ? "The path waits: a bit more to the right" : "The path waits: a bit more to the left");

        int percent = trackedTime > 0f ? Mathf.RoundToInt(100f * onPathTime / trackedTime) : 0;
        counter.text = $"On the path {percent}%   full turns  L {peaksLeft}  R {peaksRight}";
        // Progress = full left-right swings travelled; one swing = one rep to each side.
        float swings = path.Travelled / Mathf.Max(0.05f, path.wavelength);
        progressFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(swings / Settings.repsPerSide), 1f);

        if (swings >= Settings.repsPerSide)
        {
            Finish(new MinigameResult("Path complete")
                .Add($"On the path: {percent}% of the time")
                .Add($"Full turns left: {peaksLeft}")
                .Add($"Full turns right: {peaksRight}")
                .Add($"Moments too fast: {tooFastCount}")
                .Add($"Time: {Elapsed:0} s"));
        }
    }
}
