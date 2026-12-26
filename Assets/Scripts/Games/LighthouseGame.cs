using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LighthouseGame : Minigame
{
    public override string Title => "Lighthouse";
    public override string HowToPlay => "Turn your head to shine the light on the boat, and hold it there.";

    [Header("Parts (children of LampPivot, anchored in its centre)")]
    [Tooltip("The light beam. Pivot at the bottom (0.5, 0), so it swings around the lamp.")]
    public RectTransform beam;
    [Tooltip("Faint wedge that shows where to aim. Pivot at the bottom. Its width is set from the tolerance.")]
    public RectTransform targetZone;
    [Tooltip("The boat (with its hold ring inside). Needs a Canvas Group, used to fade it out.")]
    public RectTransform boat;
    [Tooltip("The ring around the boat that fills up while you hold. Image Type: Filled, Radial 360.")]
    public Image holdRing;

    [Header("Texts")]
    public TMP_Text prompt;
    public TMP_Text message;
    public TMP_Text counter;

    [Header("Layout")]
    [Tooltip("Distance from the lamp to a boat, in canvas units.")]
    public float boatDistance = 210f;
    [Tooltip("Where a saved boat sails to, from where it was. x is mirrored for boats on the left.")]
    public Vector2 sailOffset = new Vector2(120f, -90f);
    public float sailSeconds = 1.2f;

    enum State { BackToMiddle, GoToBoat, Holding, Sailing }

    State state;
    int side;                 // -1 = left, +1 = right
    float hold;               // 0..holdSeconds
    float sailTimer;
    int savedLeft, savedRight, smoothReps, shoulderReps, totalReps;
    bool repTooFast, repShoulders;
    float messageTimer;

    CanvasGroup boatFade;

    protected override void OnBegin()
    {
        boatFade = boat.GetComponent<CanvasGroup>();
        //EnsureFilled(holdRing, Image.FillMethod.Radial360);

        // The aim wedge is exactly as wide as the tolerance, at the boat's distance.
        float zoneWidth = 2f * boatDistance * Mathf.Tan(Settings.toleranceDegrees * Mathf.Deg2Rad);
        targetZone.sizeDelta = new Vector2(zoneWidth, targetZone.sizeDelta.y);

        savedLeft = savedRight = smoothReps = shoulderReps = totalReps = 0;
        side = 1;                 // SpawnBoat flips it, so the first boat is on the left
        state = State.BackToMiddle;
        boat.gameObject.SetActive(false);
        targetZone.gameObject.SetActive(false);
        if (message != null) message.text = "";
        UpdateCounter();
    }

    protected override void Tick(float dt)
    {
        float angle = Head.TurnDegrees;
        float target = side * Settings.targetDegrees;
        float tol = Settings.toleranceDegrees;

        // Beam follows the head. UI rotation is counter-clockwise, so turning right = negative z.
        beam.localEulerAngles = new Vector3(0, 0, -angle);
        targetZone.localEulerAngles = new Vector3(0, 0, -target);
        targetZone.gameObject.SetActive(state == State.GoToBoat || state == State.Holding);

        if (messageTimer > 0f)
        {
            messageTimer -= dt;
            if (messageTimer <= 0f && message != null) 
                message.text = "";
        }

        bool repActive = state == State.GoToBoat || state == State.Holding;
        if (repActive && Head.TurnSpeed > Settings.maxTurnSpeed)
        {
            repTooFast = true;
            ShowMessage("Easy does it, turn slowly.");
        }
        if (repActive && Head.ShouldersTurning)
        {
            repShoulders = true;
            ShowMessage("Keep your shoulders still, turn only your head.");
        }

        switch (state)
        {
            case State.BackToMiddle:
                SetPrompt("Look back to the middle");
                if (Mathf.Abs(angle) <= tol) SpawnBoat();
                break;

            case State.GoToBoat:
            case State.Holding:
                bool inZone = Mathf.Abs(angle - target) <= tol;
                if (inZone)
                {
                    state = State.Holding;
                    hold += dt;
                    SetPrompt("Hold it there...");
                }
                else
                {
                    state = State.GoToBoat;
                    hold = Mathf.Max(0f, hold - dt * 0.5f);   // drains gently, never resets
                    SetPrompt(side < 0 ? "Turn your head to the left" : "Turn your head to the right");
                }
                holdRing.fillAmount = Settings.holdSeconds <= 0f ? 1f : hold / Settings.holdSeconds;
                if (hold >= Settings.holdSeconds) CompleteRep();
                break;

            case State.Sailing:
                sailTimer += dt;
                float t = Mathf.Clamp01(sailTimer / Mathf.Max(0.1f, sailSeconds));
                Vector2 from = BoatPosition(side);
                Vector2 to = from + new Vector2(side * sailOffset.x, sailOffset.y);
                boat.anchoredPosition = Vector2.Lerp(from, to, t);
                if (boatFade != null) boatFade.alpha = 1f - t;
                if (t >= 1f)
                {
                    boat.gameObject.SetActive(false);
                    if (savedLeft >= Settings.repsPerSide && savedRight >= Settings.repsPerSide) EndGame();
                    else state = State.BackToMiddle;
                }
                break;
        }
    }

    void SpawnBoat()
    {
        // Alternate sides, but skip a side that is already done.
        side = -side;
        if (side < 0 && savedLeft >= Settings.repsPerSide) side = 1;
        if (side > 0 && savedRight >= Settings.repsPerSide) side = -1;

        hold = 0f;
        repTooFast = repShoulders = false;
        boat.gameObject.SetActive(true);
        boat.anchoredPosition = BoatPosition(side);
        if (boatFade != null) boatFade.alpha = 1f;
        holdRing.fillAmount = 0f;
        state = State.GoToBoat;
    }

    void CompleteRep()
    {
        totalReps++;
        if (side < 0) savedLeft++; else savedRight++;
        if (!repTooFast) smoothReps++;
        if (repShoulders) shoulderReps++;

        SetPrompt("Boat home!");
        holdRing.fillAmount = 0f;
        sailTimer = 0f;
        state = State.Sailing;
        UpdateCounter();
    }

    Vector2 BoatPosition(int s)
    {
        float a = s * Settings.targetDegrees * Mathf.Deg2Rad;
        return new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * boatDistance;
    }

    void ShowMessage(string text)
    {
        if (message != null) message.text = text;
        messageTimer = 2f;
    }

    void UpdateCounter()
    {
        if (counter != null)
            counter.text = $"Boats home  left {savedLeft}/{Settings.repsPerSide}  right {savedRight}/{Settings.repsPerSide}";

    }
    void SetPrompt(string message )
    {
        if (prompt != null) prompt.text = message;
    }

    void EndGame()
    {
        Finish(new MinigameResult("All boats are home")
            .Add($"Left: {savedLeft} of {Settings.repsPerSide}")
            .Add($"Right: {savedRight} of {Settings.repsPerSide}")
            .Add($"Slow, controlled turns: {smoothReps} of {totalReps}")
            .Add($"Shoulders turned along: {shoulderReps} times")
            .Add($"Time: {Elapsed:0} s"));
    }
}
