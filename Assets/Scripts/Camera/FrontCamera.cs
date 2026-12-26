using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_ANDROID
using UnityEngine.Android;
#endif

public class FrontCamera : MonoBehaviour
{
    [Header("Needed")]
    [Tooltip("Drag the RotateFlip shader here (Assets/Shaders/RotateFlip).")]
    public Shader rotateFlipShader;

    [Header("Optional")]
    [Tooltip("A RawImage to show the camera on screen. It needs an Aspect Ratio Fitter.")]
    public RawImage preview;
    [Tooltip("A Text to show camera details (handy on the phone).")]
    public TextMeshProUGUI info;

    [Header("Camera request (the phone picks the closest it supports)")]
    public int requestedWidth = 640;
    public int requestedHeight = 480;
    public int requestedFPS = 30;

    [Header("Orientation fixes")]
    [Tooltip("Mirror left-right, like a selfie. Turning your head right then moves things right on screen.")]
    public bool mirror = true;
    [Tooltip("Extra rotation if the picture is still sideways or upside down: 0, 90, 180 or 270.")]
    public int extraRotation = 0;
    [Tooltip("Tick if the picture is upside down after everything else.")]
    public bool flipVertical = false;

    /// <summary>The camera picture, upright and (optionally) mirrored.</summary>
    public RenderTexture Upright { get; private set; }

    /// <summary>True only on frames where a new camera picture arrived.</summary>
    public bool HasNewFrame { get; private set; }

    /// <summary>Counts new camera pictures since the start.</summary>
    public int FrameCount { get; private set; }

    public string DeviceName { get; private set; } = "";

    WebCamTexture webcam;
    Material material;
    AspectRatioFitter fitter;
    string status = "Starting camera...";

    IEnumerator Start()
    {
        if (rotateFlipShader == null)
        {
            Fail("No RotateFlip shader assigned on FrontCamera.");
            yield break;
        }
        material = new Material(rotateFlipShader);
        if (preview != null) fitter = preview.GetComponent<AspectRatioFitter>();

#if UNITY_ANDROID
        // 1. Ask for camera permission and wait for the answer (max 30 s).
        if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
        {
            status = "Waiting for camera permission...";
            Permission.RequestUserPermission(Permission.Camera);
            float waited = 0f;
            while (!Permission.HasUserAuthorizedPermission(Permission.Camera))
            {
                waited += Time.unscaledDeltaTime;
                if (waited > 30f)
                {
                    Fail("No camera permission. Allow it in the phone's app settings and restart.");
                    yield break;
                }
                yield return null;   // wait one frame, then check again
            }
        }
#endif

        // 2. Pick the front camera. If there is none (e.g. a PC webcam), use the first one.
        WebCamDevice[] devices = WebCamTexture.devices;
        if (devices.Length == 0)
        {
            Fail("No camera found.");
            yield break;
        }
        DeviceName = devices[0].name;
        foreach (var d in devices)
        {
            if (d.isFrontFacing)
            {
                DeviceName = d.name;
                break;
            }
        }

        // 3. Start it.
        webcam = new WebCamTexture(DeviceName, requestedWidth, requestedHeight, requestedFPS);
        webcam.Play();

        // 4. A new WebCamTexture reports a tiny placeholder size until the camera really runs.
        while (webcam.width < 32) yield return null;
        status = "Camera running";
    }

    void Update()
    {
        HasNewFrame = false;
        if (webcam == null || !webcam.isPlaying || webcam.width < 32) { UpdateInfo(0); return; }
        if (!webcam.didUpdateThisFrame) return;   // same picture as last frame: nothing to do

        int angle = Normalize(webcam.videoRotationAngle + extraRotation);
        bool sideways = angle == 90 || angle == 270;
        int width = sideways ? webcam.height : webcam.width;
        int height = sideways ? webcam.width : webcam.height;

        // (Re)create the upright texture when the size changes.
        if (Upright == null || Upright.width != width || Upright.height != height)
        {
            if (Upright != null) Upright.Release();
            Upright = new RenderTexture(width, height, 0);
            Upright.Create();
            if (preview != null) preview.texture = Upright;
            if (fitter != null) fitter.aspectRatio = (float)width / height;
        }

        material.SetFloat("_Angle", angle * Mathf.Deg2Rad);
        material.SetFloat("_FlipV", (webcam.videoVerticallyMirrored ^ flipVertical) ? 1f : 0f);
        material.SetFloat("_Mirror", mirror ? 1f : 0f);
        Graphics.Blit(webcam, Upright, material);

        HasNewFrame = true;
        FrameCount++;
        UpdateInfo(angle);
    }

    static int Normalize(int degrees)
    {
        int a = ((degrees % 360) + 360) % 360;
        return Mathf.RoundToInt(a / 90f) * 90 % 360;   // snap to 0, 90, 180, 270
    }

    void UpdateInfo(int angle)
    {
        if (info == null) return;
        info.text = webcam == null
            ? status
            : $"{status}\n{DeviceName}\ncamera {webcam.width}x{webcam.height}, rotation {webcam.videoRotationAngle}, " +
              $"vertically mirrored {webcam.videoVerticallyMirrored}\nused rotation {angle}, frames {FrameCount}";
    }

    void Fail(string message)
    {
        status = message;
        Debug.LogError("[FrontCamera] " + message);
        UpdateInfo(0);
    }

    void OnDestroy()
    {
        if (webcam != null && webcam.isPlaying) webcam.Stop();   // turns the camera (and its light) off
        if (Upright != null) Upright.Release();
        if (material != null) Destroy(material);
    }
}
