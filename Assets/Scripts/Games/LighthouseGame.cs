using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LighthouseGame : Minigame
{
    public override string Title => "Lighthouse";
    public override string HowToPlay => "Turn your head to shine the light on the boat, and hold it there.";

    [Header("Look")]
    public float beamLength = 1500f;
    public float beamWidth = 110f;
    [Tooltip("Distance from the lamp to the boats, in UI pixels.")]
    public float boatDistance = 560f;

    enum State { BackToMiddle, GoToBoat, Holding, Sailing }

    State state;
    int side;                 // -1 = left, +1 = right
    float hold;               // 0..holdSeconds
    float sailTimer;
    int savedLeft, savedRight, smoothReps, shoulderReps, totalReps;
    bool repTooFast, repShoulders;
    float messageTimer;

    RectTransform lamp, beam, zone, boat;
    Image holdRing, boatImage;
    TMP_Text prompt, counter, message;

    static readonly Color Night = new Color(0.04f, 0.08f, 0.17f);
    static readonly Color Sea = new Color(0.05f, 0.17f, 0.30f);
    static readonly Color Light = new Color(1f, 0.93f, 0.55f, 0.35f);

    protected override void Build()
    {
        UIFactory.Stretch(UIFactory.Image("Sky", Root, Night).rectTransform);
        var sea = UIFactory.Image("Sea", Root, Sea).rectTransform;
        sea.anchorMin = Vector2.zero;
        sea.anchorMax = new Vector2(1f, 0.55f);
        sea.offsetMin = sea.offsetMax = Vector2.zero;

        // Target zone: a faint wedge as wide as the tolerance, pointing at the boat.
        zone = UIFactory.Image("TargetZone", Root, new Color(1f, 1f, 1f, 0.07f)).rectTransform;
        zone.pivot = new Vector2(0.5f, 0f);
        UIFactory.Place(zone, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0, 330));
        float zoneWidth = 2f * boatDistance * Mathf.Tan(Settings.toleranceDegrees * Mathf.Deg2Rad);
        zone.sizeDelta = new Vector2(zoneWidth, boatDistance + 120f);

        // Beam: pivot at the bottom so it swings around the lamp.
        beam = UIFactory.Image("Beam", Root, Light).rectTransform;
        beam.pivot = new Vector2(0.5f, 0f);
        UIFactory.Place(beam, new Vector2(0.5f, 0f), new Vector2(beamWidth, beamLength), new Vector2(0, 330));

        // Lighthouse tower and lamp.
        var tower = UIFactory.Image("Tower", Root, new Color(0.92f, 0.92f, 0.95f)).rectTransform;
        UIFactory.Place(tower, new Vector2(0.5f, 0f), new Vector2(110, 300), new Vector2(0, 180));
        var stripe = UIFactory.Image("Stripe", tower, new Color(0.80f, 0.20f, 0.20f)).rectTransform;
        UIFactory.Place(stripe, new Vector2(0.5f, 0.5f), new Vector2(110, 60), Vector2.zero);
        lamp = UIFactory.Image("Lamp", Root, new Color(1f, 0.95f, 0.6f), UIFactory.Circle).rectTransform;
        UIFactory.Place(lamp, new Vector2(0.5f, 0f), new Vector2(90, 90), new Vector2(0, 330));

        // Boat with a hold ring around it.
        boat = UIFactory.Rect("Boat", Root);
        UIFactory.Place(boat, new Vector2(0.5f, 0f), new Vector2(150, 150), Vector2.zero);
        holdRing = UIFactory.Image("HoldRing", boat, new Color(1f, 0.9f, 0.4f, 0.9f), UIFactory.Circle);
        UIFactory.Place(holdRing.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(190, 190), Vector2.zero);
        holdRing.type = Image.Type.Filled;
        holdRing.fillMethod = Image.FillMethod.Radial360;
        holdRing.fillOrigin = (int)Image.Origin360.Top;
        var ringHole = UIFactory.Image("RingHole", boat, Sea, UIFactory.Circle);
        UIFactory.Place(ringHole.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(160, 160), Vector2.zero);
        boatImage = UIFactory.Image("Hull", boat, new Color(0.85f, 0.55f, 0.25f));
        UIFactory.Place(boatImage.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(110, 36), new Vector2(0, -20));
        var sail = UIFactory.Image("Sail", boat, Color.white);
        UIFactory.Place(sail.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(14, 70), new Vector2(0, 30));

        prompt = UIFactory.Text("Prompt", Root, "", 50);
        UIFactory.Place(prompt.rectTransform, new Vector2(0.5f, 1f), new Vector2(1000, 120), new Vector2(0, -90));
        message = UIFactory.Text("Message", Root, "", 40, TextAlignmentOptions.Center, new Color(1f, 0.85f, 0.6f));
        UIFactory.Place(message.rectTransform, new Vector2(0.5f, 1f), new Vector2(1000, 80), new Vector2(0, -190));
        counter = UIFactory.Text("Counter", Root, "", 40, TextAlignmentOptions.Center, new Color(1, 1, 1, 0.8f));
        UIFactory.Place(counter.rectTransform, new Vector2(0.5f, 0f), new Vector2(1000, 80), new Vector2(0, 70));

        savedLeft = savedRight = smoothReps = shoulderReps = totalReps = 0;
        side = 1;                 // SpawnBoat flips it, so the first boat is on the left
        state = State.BackToMiddle;
        boat.gameObject.SetActive(false);
        UpdateCounter();
    }

    protected override void Tick(float dt)
    {
        float angle = Head.TurnDegrees;
        float target = side * Settings.targetDegrees;
        float tol = Settings.toleranceDegrees;

        // Beam follows the head. UI rotation is counter-clockwise, so turning right = negative z.
        beam.localEulerAngles = new Vector3(0, 0, -angle);
        zone.localEulerAngles = new Vector3(0, 0, -target);
        zone.gameObject.SetActive(state == State.GoToBoat || state == State.Holding);

        if (messageTimer > 0f)
        {
            messageTimer -= dt;
            if (messageTimer <= 0f) message.text = "";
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
                prompt.text = "Look back to the middle";
                if (Mathf.Abs(angle) <= tol) SpawnBoat();
                break;

            case State.GoToBoat:
            case State.Holding:
                bool inZone = Mathf.Abs(angle - target) <= tol;
                if (inZone)
                {
                    state = State.Holding;
                    hold += dt;
                    prompt.text = "Hold it there...";
                }
                else
                {
                    state = State.GoToBoat;
                    hold = Mathf.Max(0f, hold - dt * 0.5f);   // drains gently, never resets
                    prompt.text = side < 0 ? "Turn your head to the left" : "Turn your head to the right";
                }
                holdRing.fillAmount = Settings.holdSeconds <= 0f ? 1f : hold / Settings.holdSeconds;
                if (hold >= Settings.holdSeconds) CompleteRep();
                break;

            case State.Sailing:
                sailTimer += dt;
                float t = Mathf.Clamp01(sailTimer / 1.2f);
                boat.anchoredPosition = Vector2.Lerp(BoatPosition(side), new Vector2(side * 380f, 90f), t);
                boatImage.canvasRenderer.SetAlpha(1f - t);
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
        boatImage.canvasRenderer.SetAlpha(1f);
        holdRing.fillAmount = 0f;
        state = State.GoToBoat;
    }

    void CompleteRep()
    {
        totalReps++;
        if (side < 0) savedLeft++; else savedRight++;
        if (!repTooFast) smoothReps++;
        if (repShoulders) shoulderReps++;

        prompt.text = "Boat home!";
        holdRing.fillAmount = 0f;
        sailTimer = 0f;
        state = State.Sailing;
        UpdateCounter();
    }

    Vector2 BoatPosition(int s)
    {
        float a = s * Settings.targetDegrees * Mathf.Deg2Rad;
        return new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * boatDistance + new Vector2(0f, 330f);
    }

    void ShowMessage(string text)
    {
        message.text = text;
        messageTimer = 2f;
    }

    void UpdateCounter()
    {
        counter.text = $"Boats home   left {savedLeft}/{Settings.repsPerSide}   right {savedRight}/{Settings.repsPerSide}";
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
