using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CleaningGame : Minigame
{
    public override string Title => "Cleaning";
    public override string HowToPlay => "Turn your head slowly to wipe the window clean.";

    [Header("Parts")]
    [Tooltip("The glass area. Dirt cells are spread over it.")]
    public RectTransform window;
    [Tooltip("One dirt cell: an Image, child of the window, switched off. Its colour is the dirt colour.")]
    public Image dirtTemplate;
    [Tooltip("The sponge, child of the window.")]
    public RectTransform sponge;
    [Tooltip("The part of the sponge that changes colour when it slips.")]
    public Image spongeImage;

    [Header("Texts")]
    public TMP_Text prompt;
    public TMP_Text counter;

    [Header("Colours")]
    [Tooltip("Sponge colour while slipping (too fast). The normal colour is the one set on the sponge Image.")]
    public Color slipColor = new Color32(0xEE, 0x7A, 0x0D, 0xFF);   // Accent orange

    [Header("Window")]
    public int columns = 12;
    public int rows = 6;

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
    Color dirtColor, spongeColor;

    int row;                 // current row, 0 = top
    float spongeY;           // animated y position
    float lastAngle;
    bool hasLastAngle;
    int sweepsLeft, sweepsRight, slipCount;
    bool atLeftEdge, atRightEdge, wasSlipping;

    protected override void OnBegin()
    {
        dirtColor = dirtTemplate.color;
        spongeColor = spongeImage != null ? spongeImage.color : Color.white;
        dirtTemplate.gameObject.SetActive(false);

        // Copy the designed dirt cell into a grid. Anchors are fractions of the window,
        // so the grid always covers the window, whatever its size.
        dirt = new float[columns, rows];
        cells = new Image[columns, rows];
        for (int x = 0; x < columns; x++)
            for (int y = 0; y < rows; y++)
            {
                dirt[x, y] = 1f;
                var cell = Instantiate(dirtTemplate, window);
                cell.name = $"Dirt_{x}_{y}";
                cell.raycastTarget = false;
                var rt = cell.rectTransform;
                rt.anchorMin = new Vector2((float)x / columns, 1f - (float)(y + 1) / rows);
                rt.anchorMax = new Vector2((float)(x + 1) / columns, 1f - (float)y / rows);
                rt.offsetMin = new Vector2(-0.5f, -0.5f);   // tiny overlap hides seams
                rt.offsetMax = new Vector2(0.5f, 0.5f);
                cell.gameObject.SetActive(true);
                cells[x, y] = cell;
            }
        sponge.SetAsLastSibling();   // drawn above the dirt

        row = 0;
        spongeY = RowCentre(0);
        hasLastAngle = false;
        sweepsLeft = sweepsRight = slipCount = 0;
        atLeftEdge = atRightEdge = wasSlipping = false;

    }

    float RowCentre(int r) => 1f - (r + 0.5f) / rows;

    protected override void Tick(float dt)
    {
        float angle = Head.TurnDegrees;
        float normalized = Mathf.Clamp(angle / Settings.targetDegrees, -1.1f, 1.1f);

        float spongeX = normalized * 0.5f + 0.5f;   // 0..1 across
        spongeY = Mathf.Lerp(spongeY, RowCentre(Mathf.Min(row, rows - 1)), 1f - Mathf.Exp(-4f * dt));
        sponge.anchorMin = sponge.anchorMax = new Vector2(spongeX, spongeY);
        sponge.anchoredPosition = Vector2.zero;

        bool slipping = Head.TurnSpeed > Settings.maxTurnSpeed;
        if (slipping && !wasSlipping) slipCount++;
        wasSlipping = slipping;
        if (spongeImage != null) 
            spongeImage.color = slipping ? slipColor : spongeColor;

        // Cleaning: proportional to how far the sponge moved (so you must actually wipe).
        float moved = hasLastAngle ? Mathf.Abs(angle - lastAngle) : 0f;
        lastAngle = angle;
        hasLastAngle = true;

        if (row < rows && moved > 0f)
        {
            float factor = slipping ? tooFastFactor : 1f;
            for (int x = 0; x < columns; x++)
            {
                float cellCentre = (x + 0.5f) / columns;
                float distanceCells = Mathf.Abs(cellCentre - spongeX) * columns;
                if (distanceCells > spongeRadiusCells) continue;
                float weight = 1f - distanceCells / spongeRadiusCells;
                dirt[x, row] = Mathf.Max(0f, dirt[x, row] - cleanPerDegree * moved * weight * factor);
                SetDirt(x, row);
            }
        }

        // Count full sweeps to each edge.
        if (normalized <= -0.9f && !atLeftEdge) { sweepsLeft++; atLeftEdge = true; }
        if (normalized >= 0.9f && !atRightEdge) { sweepsRight++; atRightEdge = true; }
        if (normalized > -0.5f) atLeftEdge = false;
        if (normalized < 0.5f) atRightEdge = false;

        if (prompt != null)
        {if (Head.ShouldersTurning) prompt.text = "Keep your shoulders still";
            else if (slipping) prompt.text = "Too fast, the sponge slips. Slowly...";
            else prompt.text = "Wipe slowly from side to side";
        }

        if (row < rows && RowCleanliness(row) >= rowDoneAt)
        {
            ClearRow(row);
            row++;
        }

        int percent = Mathf.RoundToInt(100f * TotalCleanliness());
        if (counter != null)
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
    void SetDirt(int x, int y)
    {
        cells[x, y].color = new Color(dirtColor.r, dirtColor.g, dirtColor.b, dirtColor.a * dirt[x, y]);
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
            SetDirt(x, r);
        }
    }

}
