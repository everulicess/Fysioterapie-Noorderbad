using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CleaningGame : Minigame
{
    public override string Title => "Cleaning";
    public override string HowToPlay => "Turn your head slowly to wipe the window clean.";

    [Header("Window")]
    public int columns = 12;
    public int rows = 6;
    public Vector2 windowSize = new Vector2(900, 1200);

    [Header("Cleaning")]
    [Tooltip("Dirt removed per degree of slow movement, for the cell right under the sponge.")]
    public float cleanPerDegree = 0.06f;
    [Tooltip("How much a too-fast sweep still cleans (0 = nothing, 1 = full).")]
    [Range(0f, 1f)] public float tooFastFactor = 0.15f;
    [Tooltip("Sponge reach, in cells, to each side.")]
    public float spongeRadiusCells = 1.2f;
    [Tooltip("A row counts as clean at this fraction.")]
    [Range(0.5f, 1f)] public float rowDoneAt = 0.92f;

    float[,] dirt;
    Image[,] cells;
    RectTransform window, sponge;
    Image spongeImage;
    TMP_Text prompt, counter;

    int row;                 // current row, 0 = top
    float spongeY;           // animated y position
    float lastAngle;
    bool hasLastAngle;
    int sweepsLeft, sweepsRight, slipCount;
    bool atLeftEdge, atRightEdge, wasSlipping;

    static readonly Color Dirt = new Color(0.36f, 0.29f, 0.20f);

    protected override void Build()
    {
        UIFactory.Stretch(UIFactory.Image("Wall", Root, new Color(0.78f, 0.74f, 0.66f)).rectTransform);

        var frame = UIFactory.Image("Frame", Root, new Color(0.95f, 0.95f, 0.95f)).rectTransform;
        UIFactory.Place(frame, new Vector2(0.5f, 0.5f), windowSize + new Vector2(40, 40), new Vector2(0, -20));

        window = UIFactory.Image("View", frame, new Color(0.55f, 0.78f, 0.95f)).rectTransform;
        UIFactory.Place(window, new Vector2(0.5f, 0.5f), windowSize, Vector2.zero);
        BuildHiddenPicture(window);

        dirt = new float[columns, rows];
        cells = new Image[columns, rows];
        Vector2 cellSize = new Vector2(windowSize.x / columns, windowSize.y / rows);
        for (int x = 0; x < columns; x++)
            for (int y = 0; y < rows; y++)
            {
                dirt[x, y] = 1f;
                var img = UIFactory.Image($"Dirt_{x}_{y}", window, Dirt);
                var rt = img.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.sizeDelta = cellSize + Vector2.one;   // 1px overlap hides seams
                rt.anchoredPosition = new Vector2(x * cellSize.x, -y * cellSize.y);
                cells[x, y] = img;
            }

        spongeImage = UIFactory.Image("Sponge", window, new Color(1f, 0.85f, 0.25f));
        sponge = spongeImage.rectTransform;
        sponge.anchorMin = sponge.anchorMax = new Vector2(0f, 1f);
        sponge.sizeDelta = new Vector2(cellSize.x * 1.6f, cellSize.y * 0.8f);

        prompt = UIFactory.Text("Prompt", Root, "Wipe slowly from side to side", 46);
        UIFactory.Place(prompt.rectTransform, new Vector2(0.5f, 1f), new Vector2(1000, 100), new Vector2(0, -70));
        counter = UIFactory.Text("Counter", Root, "", 36, TextAlignmentOptions.Center, new Color(0.15f, 0.15f, 0.15f));
        UIFactory.Place(counter.rectTransform, new Vector2(0.5f, 0f), new Vector2(1000, 70), new Vector2(0, 40));

        row = 0;
        spongeY = RowCentre(0);
        hasLastAngle = false;
        sweepsLeft = sweepsRight = slipCount = 0;
        atLeftEdge = atRightEdge = wasSlipping = false;
    }

    /// <summary>A simple landscape behind the dirt, as the reward.</summary>
    void BuildHiddenPicture(RectTransform parent)
    {
        var sun = UIFactory.Image("Sun", parent, new Color(1f, 0.85f, 0.35f), UIFactory.Circle).rectTransform;
        UIFactory.Place(sun, new Vector2(0.75f, 0.78f), new Vector2(200, 200), Vector2.zero);

        var hillBack = UIFactory.Image("HillBack", parent, new Color(0.45f, 0.70f, 0.45f), UIFactory.Circle).rectTransform;
        UIFactory.Place(hillBack, new Vector2(0.25f, 0.15f), new Vector2(1100, 700), Vector2.zero);
        var hillFront = UIFactory.Image("HillFront", parent, new Color(0.30f, 0.58f, 0.35f), UIFactory.Circle).rectTransform;
        UIFactory.Place(hillFront, new Vector2(0.8f, 0.05f), new Vector2(1200, 650), Vector2.zero);

        var water = UIFactory.Image("Water", parent, new Color(0.30f, 0.55f, 0.85f)).rectTransform;
        water.anchorMin = Vector2.zero;
        water.anchorMax = new Vector2(1f, 0.12f);
        water.offsetMin = water.offsetMax = Vector2.zero;
    }

    float RowCentre(int r) => -(r + 0.5f) * windowSize.y / rows;

    protected override void Tick(float dt)
    {
        float angle = Head.TurnDegrees;
        float normalized = Mathf.Clamp(angle / Settings.targetDegrees, -1.1f, 1.1f);

        // Sponge position: -target = left edge, +target = right edge of the window.
        float spongeX = (normalized * 0.5f + 0.5f) * windowSize.x;
        spongeY = Mathf.Lerp(spongeY, RowCentre(row), 1f - Mathf.Exp(-4f * dt));
        sponge.anchoredPosition = new Vector2(spongeX, spongeY);

        bool slipping = Head.TurnSpeed > Settings.maxTurnSpeed;
        if (slipping && !wasSlipping) slipCount++;
        wasSlipping = slipping;
        spongeImage.color = slipping ? new Color(1f, 0.55f, 0.35f) : new Color(1f, 0.85f, 0.25f);

        // Cleaning: proportional to how far the sponge moved (so you must actually wipe).
        float moved = hasLastAngle ? Mathf.Abs(angle - lastAngle) : 0f;
        lastAngle = angle;
        hasLastAngle = true;

        if (row < rows && moved > 0f)
        {
            float cellWidth = windowSize.x / columns;
            float factor = slipping ? tooFastFactor : 1f;
            for (int x = 0; x < columns; x++)
            {
                float cellCentre = (x + 0.5f) * cellWidth;
                float distanceCells = Mathf.Abs(cellCentre - spongeX) / cellWidth;
                if (distanceCells > spongeRadiusCells) continue;
                float weight = 1f - distanceCells / spongeRadiusCells;
                dirt[x, row] = Mathf.Max(0f, dirt[x, row] - cleanPerDegree * moved * weight * factor);
                cells[x, row].color = new Color(Dirt.r, Dirt.g, Dirt.b, dirt[x, row]);
            }
        }

        // Count full sweeps to each edge.
        if (normalized <= -0.9f && !atLeftEdge) { sweepsLeft++; atLeftEdge = true; }
        if (normalized >= 0.9f && !atRightEdge) { sweepsRight++; atRightEdge = true; }
        if (normalized > -0.5f) atLeftEdge = false;
        if (normalized < 0.5f) atRightEdge = false;

        if (Head.ShouldersTurning) prompt.text = "Keep your shoulders still";
        else if (slipping) prompt.text = "Too fast, the sponge slips. Slowly...";
        else prompt.text = "Wipe slowly from side to side";

        if (row < rows && RowCleanliness(row) >= rowDoneAt)
        {
            ClearRow(row);
            row++;
        }

        int percent = Mathf.RoundToInt(100f * TotalCleanliness());
        counter.text = $"Clean {percent}%   row {Mathf.Min(row + 1, rows)} of {rows}";

        if (row >= rows || Elapsed >= Settings.gameSeconds)
        {
            Finish(new MinigameResult(row >= rows ? "Sparkling clean!" : "Time's up")
                .Add($"Window clean: {percent}%")
                .Add($"Full sweeps to the left: {sweepsLeft}")
                .Add($"Full sweeps to the right: {sweepsRight}")
                .Add($"Sponge slipped (too fast): {slipCount} times")
                .Add($"Time: {Elapsed:0} s"));
        }
    }

    float RowCleanliness(int r)
    {
        float sum = 0f;
        for (int x = 0; x < columns; x++) sum += 1f - dirt[x, r];
        return sum / columns;
    }

    float TotalCleanliness()
    {
        float sum = 0f;
        for (int x = 0; x < columns; x++)
            for (int y = 0; y < rows; y++) sum += 1f - dirt[x, y];
        return sum / (columns * rows);
    }

    /// <summary>Finish off the last specks so a 'done' row looks fully clean.</summary>
    void ClearRow(int r)
    {
        for (int x = 0; x < columns; x++)
        {
            dirt[x, r] = 0f;
            cells[x, r].color = new Color(Dirt.r, Dirt.g, Dirt.b, 0f);
        }
    }

}
