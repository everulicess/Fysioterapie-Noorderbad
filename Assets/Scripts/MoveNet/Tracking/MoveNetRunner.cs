using UnityEngine;
using Unity.InferenceEngine;

public class MoveNetRunner : MonoBehaviour
{
    public struct Keypoint
    {
        public Vector2 position;
        public float visibility;
    }
    public static readonly string[] KeypointNames =
    {
        "nose", "left_eye", "right_eye", "left_ear", "right_ear",                                       //Head
        "left_shoulder", "right_shoulder", "left_elbow", "right_elbow", "left_wrist", "right_wrist",    //upper body
        "left_hip", "right_hip", "left_knee", "right_knee", "left_ankle", "right_ankle"                 //lower bosy
    };

    [Header("Needed")]
    [SerializeField] FrontCamera source;
    [SerializeField] ModelAsset modelAsset;

    [Header("Settings")]
    [SerializeField] BackendType backend = BackendType.GPUCompute;
    [SerializeField] int inputSize = 192;
    [SerializeField] bool flipInputVertically = false; //this is for testing

    public Keypoint[] LatestKeypoints { get; private set; }
    public bool HasDetection { get; private set; }
    //to be able to sort new results from previous ones
    public int ResultCounter { get; private set; }

    public float LastInferenceMs { get; private set; }
    public float AverageInferenceMs { get; private set; }
    public float ResultsPerSecond { get; private set; }

    int resultsThisSecond;
    float secondTimer;


    Worker worker;
    bool modelWantsInts;
    RenderTexture square;
    Texture2D readback;
    int[] intPixels;
    float[] floatPixels;
    readonly System.Diagnostics.Stopwatch stopwatch = new System.Diagnostics.Stopwatch();

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (modelAsset == null || source == null)
        {
            Debug.LogError("[MoveNetRunner] Assign the camera source and the model asset.");
            enabled = false;
            return;
        }

        Model model = ModelLoader.Load(modelAsset);
        var input = model.inputs[0];
        modelWantsInts = input.dataType == DataType.Int;
        Debug.Log($"[MoveNetRunner] input '{input.name}' shape {input.shape} type {input.dataType}; backend {backend}");

        worker = new Worker(model, backend);

        square = new RenderTexture(inputSize, inputSize, 0);
        square.Create();
        readback = new Texture2D(inputSize, inputSize, TextureFormat.RGBA32, false);
        intPixels = new int[inputSize * inputSize * 3];
        floatPixels = new float[inputSize * inputSize * 3];
    }

    // Update is called once per frame
    void Update()
    {
        secondTimer += Time.unscaledDeltaTime;
        if (secondTimer >= 1f)
        {
            ResultsPerSecond = resultsThisSecond / secondTimer;
            resultsThisSecond = 0;
            secondTimer = 0f;
        }
        if (worker == null || source == null || !source.HasNewFrame || source.Upright == null) return;
        Run(source.Upright);
    }
    void Run(RenderTexture image)
    {
        int n = inputSize;

        // 1. Fit the picture into a square with padding (Blit samples source uv = target uv * scale + offset).
        float w = image.width, h = image.height;
        Vector2 scale = w > h ? new Vector2(1f, w / h) : new Vector2(h / w, 1f);
        Vector2 offset = new Vector2((1f - scale.x) * 0.5f, (1f - scale.y) * 0.5f);
        image.wrapMode = TextureWrapMode.Clamp;   // padding repeats the edge pixels instead of wrapping around
        Graphics.Blit(image, square, scale, offset);

        // 2. Copy the square to the CPU. Unity textures start at the BOTTOM row; MoveNet expects the TOP row first.
        var previous = RenderTexture.active;
        RenderTexture.active = square;
        readback.ReadPixels(new Rect(0, 0, n, n), 0, 0, false);
        RenderTexture.active = previous;
        Color32[] pixels = readback.GetPixels32();

        for (int row = 0; row < n; row++)
        {
            int sourceRow = flipInputVertically ? row : n - 1 - row;
            for (int col = 0; col < n; col++)
            {
                Color32 p = pixels[sourceRow * n + col];
                int i = (row * n + col) * 3;
                if (modelWantsInts)
                {
                    intPixels[i] = p.r; intPixels[i + 1] = p.g; intPixels[i + 2] = p.b;
                }
                else
                {
                    floatPixels[i] = p.r; floatPixels[i + 1] = p.g; floatPixels[i + 2] = p.b;
                }
            }
        }

        // 3. Run the model and read the result back (simple, synchronous version).
        var shape = new TensorShape(1, n, n, 3);
        stopwatch.Restart();
        float[] result;
        if (modelWantsInts)
        {
            using (var input = new Tensor<int>(shape, intPixels))
                result = RunModel(input);
        }
        else
        {
            using (var input = new Tensor<float>(shape, floatPixels))
                result = RunModel(input);
        }
        stopwatch.Stop();
        LastInferenceMs = (float)stopwatch.Elapsed.TotalMilliseconds;
        AverageInferenceMs = AverageInferenceMs <= 0f
            ? LastInferenceMs
            : Mathf.Lerp(AverageInferenceMs, LastInferenceMs, 0.05f);   // slow running average
        resultsThisSecond++;
        if (result == null || result.Length < 17 * 3) return;

        // 4. Back to upright-picture coordinates.
        var keypoints = new Keypoint[17];
        for (int k = 0; k < 17; k++)
        {
            float ySquare = result[k * 3];       // MoveNet order: y, x, score
            float xSquare = result[k * 3 + 1];
            float score = result[k * 3 + 2];

            float u = xSquare * scale.x + offset.x;                 // 0..1 left->right
            float vFromBottom = (1f - ySquare) * scale.y + offset.y;
            float yFromTop = 1f - vFromBottom;

            bool inside = u >= 0f && u <= 1f && yFromTop >= 0f && yFromTop <= 1f;
            keypoints[k] = new Keypoint
            {
                position = new Vector2(u, yFromTop),
                visibility = inside ? score : 0f    // a point in the padding is not real
            };
        }
        LatestKeypoints = keypoints;
        HasDetection = true;
        ResultCounter++;   // only after LatestKeypoints is filled
    }
    float[] RunModel(Tensor input)
    {
        worker.Schedule(input);
        var output = worker.PeekOutput() as Tensor<float>;
        if (output == null) return null;
        using (var cpuCopy = output.ReadbackAndClone())   // waits for the result
            return cpuCopy.DownloadToArray();
    }
    void OnDestroy()
    {
        worker?.Dispose();
        if (square != null) square.Release();
        if (readback != null) Destroy(readback);
    }
}
