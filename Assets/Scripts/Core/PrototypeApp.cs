using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
using UnityEditor;

#endif
#if UNITY_ANDROID
using UnityEngine.Android;
#endif

public class PrototypeApp : MonoBehaviour
{
    [Header("Head input")]
    [Tooltip("The MoveNetHeadInput (camera).")]
    public HeadInput cameraInput;
    [Tooltip("The TouchHeadInput (finger / mouse), for testing without the camera.")]
    public HeadInput touchInput;
    [Tooltip("Start in touch mode when running in the Unity Editor.")]
    public bool touchInputInEditor = true;

    [Header("Camera picture")]
    [Tooltip("The FrontCamera object. Used to show the patient's live picture (never saved).")]
    public FrontCamera cameraFeed;
    [Tooltip("Show a small live picture in the corner while playing (camera mode only).")]
    public bool showCameraInGame = true;

    [Header("Exercise: rotatie in zit (placeholder values)")]
    public ExerciseSettings settings = new ExerciseSettings();

    [Header("Flow")]
    public float calibrationSeconds = 3f;
    [Tooltip("Shows the live angle at the top while playing.")]
    public bool showDebugReadout = true;

    [Header("Data collection")]
    [Tooltip("Also save the head angle of every frame (angles.csv). Bigger files, more detail.")]
    public bool recordRawAngles = false;

    // Note: values changed in the app's settings screen are saved on the device and
    // override the Inspector values above. 'Reset to defaults' goes back to the Inspector values.

    static readonly Color Background = new Color(0.07f, 0.13f, 0.20f);
    static readonly Color Panel = new Color(0.10f, 0.18f, 0.27f);

    Minigame[] games;
    Minigame current;
    HeadInput head;

    RectTransform menuScreen, calibrationScreen, gameScreen, resultScreen, gameArea;
    TMP_Text hudTitle, hudReadout, calibrationText, resultTitle, resultBody, lostText;
    GameObject lostOverlay;
    Button inputButton;
    RawImage calibrationPreview, gamePreview;
    GameObject calibrationPreviewFrame, gamePreviewFrame;
    SettingsScreen settingsScreen;
    TMP_Text menuInfo;
    int participant = 1;
    string defaultSettingsJson;
    float defaultNoseReach = 0.27f;

    MoveNetHeadInput MoveNetInput => cameraInput as MoveNetHeadInput;
    string ParticipantCode => "P" + participant.ToString("00");

    void Awake()
    {
        Application.targetFrameRate = 60;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;   // the patient is not touching the phone
#if UNITY_ANDROID
        if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
            Permission.RequestUserPermission(Permission.Camera);
#endif
    }

    void Start()
    {
        games = GetComponents<Minigame>();
        head = (Application.isEditor && touchInputInEditor) || cameraInput == null ? touchInput : cameraInput;
        if (head == null) head = cameraInput;

        defaultSettingsJson = JsonUtility.ToJson(settings);   // the Inspector values, for 'Reset to defaults'
        if (MoveNetInput != null) defaultNoseReach = MoveNetInput.noseReach;
        LoadPrefs();

        BuildUI();
        ShowMenu();
    }

    // ---------------------------------------------------------------- screens

    void ShowMenu()
    {
        StopCurrentGame();
        RefreshMenuInfo();
        SetScreen(menuScreen);
    }

    void ShowSettings()
    {
        settingsScreen.Refresh();
        SetScreen(settingsScreen.Root);
    }

    void StartGame(Minigame game)
    {
        if (head == null)
        {
            Debug.LogError("PrototypeApp: no head input assigned.");
            return;
        }
        current = game;
        hudTitle.text = game.Title;
        SetScreen(calibrationScreen);
        head.StartCalibration(calibrationSeconds);
    }

    void BeginCurrentGame()
    {
        SetScreen(gameScreen);
        var context = new SessionContext { participant = ParticipantCode, recordRawAngles = recordRawAngles };
        current.Begin(gameArea, head, settings, context, OnGameFinished);
    }

    void OnGameFinished(MinigameResult result)
    {
        resultTitle.text = result.title;
        resultBody.text = string.Join("\n", result.lines);
        StopCurrentGame(keepSelection: true);
        SetScreen(resultScreen);
    }

    void StopCurrentGame(bool keepSelection = false)
    {
        if (current != null) current.Stop();
        if (!keepSelection) current = null;
    }

    void SetScreen(RectTransform screen)
    {
        menuScreen.gameObject.SetActive(screen == menuScreen);
        calibrationScreen.gameObject.SetActive(screen == calibrationScreen);
        gameScreen.gameObject.SetActive(screen == gameScreen);
        resultScreen.gameObject.SetActive(screen == resultScreen);
        settingsScreen.Root.gameObject.SetActive(screen == settingsScreen.Root);
    }

    void ToggleInput()
    {
        if (cameraInput == null || touchInput == null) return;
        head = head == cameraInput ? touchInput : cameraInput;
        UIFactory.SetLabel(inputButton, InputLabel());
    }

    string InputLabel() => head == touchInput ? "Input: touch (test mode)" : "Input: camera";

    // ---------------------------------------------------------------- saved settings

    void LoadPrefs()
    {
        SettingsStore.LoadExercise(settings);
        participant = SettingsStore.GetInt("participant", participant);
        showCameraInGame = SettingsStore.GetBool("show_camera", showCameraInGame);
        showDebugReadout = SettingsStore.GetBool("show_readout", showDebugReadout);
        recordRawAngles = SettingsStore.GetBool("record_raw", recordRawAngles);
        if (MoveNetInput != null)
        {
            MoveNetInput.noseReach = SettingsStore.GetFloat("nose_reach", MoveNetInput.noseReach);
            MoveNetInput.invert = SettingsStore.GetBool("invert", MoveNetInput.invert);
        }
    }

    void SavePrefs()
    {
        SettingsStore.SaveExercise(settings);
        SettingsStore.SetInt("participant", participant);
        SettingsStore.SetBool("show_camera", showCameraInGame);
        SettingsStore.SetBool("show_readout", showDebugReadout);
        SettingsStore.SetBool("record_raw", recordRawAngles);
        if (MoveNetInput != null)
        {
            SettingsStore.SetFloat("nose_reach", MoveNetInput.noseReach);
            SettingsStore.SetBool("invert", MoveNetInput.invert);
        }
    }

    void ResetToDefaults()
    {
        JsonUtility.FromJsonOverwrite(defaultSettingsJson, settings);
        if (MoveNetInput != null)
        {
            MoveNetInput.noseReach = defaultNoseReach;
            MoveNetInput.invert = false;
        }
        SavePrefs();
        settingsScreen.Refresh();
    }

    void RefreshMenuInfo()
    {
        if (menuInfo == null) return;
        var s = settings;
        menuInfo.text =
            $"Participant {ParticipantCode}   �   target {s.targetDegrees:0}� each side   �   tolerance {s.toleranceDegrees:0}�\n" +
            $"hold {s.holdSeconds:0.#} s   �   {s.repsPerSide} reps per side   �   {SessionLogger.CountSessions()} sessions saved";
    }

    /// <summary>Leaving the app (home button, call) stops a running game; it is logged as 'quit'.</summary>
    void OnApplicationPause(bool paused)
    {
        if (paused && current != null && current.IsRunning) ShowMenu();
    }

    // ---------------------------------------------------------------- per frame

    void Update()
    {
        if (head == null) return;
        UpdateCameraPreviews();

        if (calibrationScreen.gameObject.activeSelf)
        {
            if (head.IsCalibrating)
            {
                calibrationText.text = head.IsTracking
                    ? "Sit up straight and look at the phone.\n\nHold still..."
                    : "I can't see you yet.\nPut the phone so your head and shoulders are in view.";
            }
            else if (head.LastCalibrationOk)
            {
                BeginCurrentGame();
            }
            else
            {
                head.StartCalibration(calibrationSeconds);   // nothing seen: try again
            }
        }

        if (gameScreen.gameObject.activeSelf)
        {
            bool lost = !head.IsTracking;
            lostOverlay.SetActive(lost);
            hudReadout.gameObject.SetActive(showDebugReadout);
            if (showDebugReadout)
            {
                hudReadout.text = head.IsTracking
                    ? $"turn {head.TurnDegrees:+0;-0;0} deg   speed {head.TurnSpeed:0} deg/s" +
                      (head.ShouldersTurning ? "   SHOULDERS" : "")
                    : "no tracking";
            }
        }
    }

    /// <summary>Shows the live camera picture: large while calibrating, small in a corner while playing.</summary>
    void UpdateCameraPreviews()
    {
        bool cameraMode = head == cameraInput && cameraFeed != null && cameraFeed.Upright != null;
        calibrationPreviewFrame.SetActive(cameraMode);
        gamePreviewFrame.SetActive(cameraMode && showCameraInGame);
        if (!cameraMode) return;

        // The upright texture can be recreated (e.g. when its size changes), so assign it every frame.
        var tex = cameraFeed.Upright;
        float aspect = (float)tex.width / tex.height;
        foreach (var preview in new[] { calibrationPreview, gamePreview })
        {
            preview.texture = tex;
            preview.GetComponent<AspectRatioFitter>().aspectRatio = aspect;
        }
    }

    /// <summary>A dark frame with a RawImage inside that keeps the camera's proportions.</summary>
    RawImage CreatePreview(Transform parent, string name, Vector2 anchor, Vector2 size, Vector2 offset, out GameObject frame)
    {
        var frameImage = UIFactory.Image(name, parent, new Color(0f, 0f, 0f, 0.5f));
        UIFactory.Place(frameImage.rectTransform, anchor, size, offset);
        frame = frameImage.gameObject;

        var r = UIFactory.Stretch(UIFactory.Rect("Picture", frame.transform));
        var raw = r.gameObject.AddComponent<RawImage>();
        raw.raycastTarget = false;
        var fitter = r.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fitter.aspectRatio = 0.75f;
        return raw;
    }

    // ---------------------------------------------------------------- UI building

    void BuildUI()
    {
        if (FindFirstObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            es.AddComponent<InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        var canvasGo = new GameObject("AppCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;   // draw above any test canvas in the scene
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0f;   // match width: 1080 units wide on every phone, height varies

        var root = UIFactory.Stretch((RectTransform)canvasGo.transform);
        UIFactory.Stretch(UIFactory.Image("Background", root, Background).rectTransform);

        BuildMenu(root);
        BuildCalibration(root);
        BuildGameScreen(root);
        BuildResults(root);
        BuildSettings(root);
    }

    void BuildMenu(RectTransform root)
    {
        menuScreen = UIFactory.Stretch(UIFactory.Rect("Menu", root));

        var title = UIFactory.Text("Title", menuScreen, "Neck exercises\nRotatie in zit", 72);
        UIFactory.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(1000, 260), new Vector2(0, -220));

        var sub = UIFactory.Text("Subtitle", menuScreen, "Choose a minigame", 40, TextAlignmentOptions.Center,
                                 new Color(1f, 1f, 1f, 0.7f));
        UIFactory.Place(sub.rectTransform, new Vector2(0.5f, 1f), new Vector2(1000, 80), new Vector2(0, -400));

        float y = -560;
        foreach (var game in games)
        {
            var g = game;   // capture for the lambda
            var b = UIFactory.Button("Play " + g.Title, menuScreen, g.Title, () => StartGame(g), null, 52);
            UIFactory.Place((RectTransform)b.transform, new Vector2(0.5f, 1f), new Vector2(800, 170), new Vector2(0, y));
            y -= 210;
        }
        if (games.Length == 0)
        {
            var warn = UIFactory.Text("NoGames", menuScreen,
                "No minigames found.\nAdd LighthouseGame, WindingPathGame and CleaningGame to the App object.", 36);
            UIFactory.Place(warn.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(900, 300), Vector2.zero);
        }

        var settingsButton = UIFactory.Button("PhysioSettings", menuScreen, "Physio settings", ShowSettings, Panel, 36);
        UIFactory.Place((RectTransform)settingsButton.transform, new Vector2(0.5f, 0f), new Vector2(800, 110), new Vector2(0, 400));

        inputButton = UIFactory.Button("InputToggle", menuScreen, InputLabel(), ToggleInput, Panel, 36);
        UIFactory.Place((RectTransform)inputButton.transform, new Vector2(0.5f, 0f), new Vector2(800, 110), new Vector2(0, 260));

        menuInfo = UIFactory.Text("Info", menuScreen, "", 28, TextAlignmentOptions.Center, new Color(1f, 1f, 1f, 0.55f));
        UIFactory.Place(menuInfo.rectTransform, new Vector2(0.5f, 0f), new Vector2(1000, 100), new Vector2(0, 130));
    }

    void BuildSettings(RectTransform root)
    {
        var s = settings;
        settingsScreen = new SettingsScreen(root, "Physio settings");
        settingsScreen.Changed = SavePrefs;

        var back = UIFactory.Button("Back", settingsScreen.Root, "< Menu", ShowMenu, Panel, 38);
        UIFactory.Place((RectTransform)back.transform, new Vector2(0f, 1f), new Vector2(240, 100), new Vector2(150, -90));

        settingsScreen.Header("Participant");
        settingsScreen.Number("Participant code", () => participant, v => participant = Mathf.RoundToInt(v),
                              1f, 1f, 99f, v => "P" + Mathf.RoundToInt(v).ToString("00"));

        settingsScreen.Header("Exercise: rotatie in zit");
        settingsScreen.Number("Target angle", () => s.targetDegrees, v => s.targetDegrees = v, 5f, 10f, 90f, v => $"{v:0}�");
        settingsScreen.Number("Tolerance", () => s.toleranceDegrees, v => s.toleranceDegrees = v, 1f, 2f, 25f, v => $"{v:0}�");
        settingsScreen.Number("Hold time", () => s.holdSeconds, v => s.holdSeconds = v, 0.5f, 0f, 10f, v => $"{v:0.0} s");
        settingsScreen.Number("Reps per side", () => s.repsPerSide, v => s.repsPerSide = Mathf.RoundToInt(v), 1f, 1f, 20f, v => $"{v:0}");
        settingsScreen.Number("Max turn speed", () => s.maxTurnSpeed, v => s.maxTurnSpeed = v, 10f, 20f, 300f, v => $"{v:0}�/s");
        settingsScreen.Number("Path: one swing", () => s.cycleSeconds, v => s.cycleSeconds = v, 1f, 4f, 20f, v => $"{v:0} s");
        settingsScreen.Number("Cleaning: time limit", () => s.gameSeconds, v => s.gameSeconds = v, 10f, 20f, 300f, v => $"{v:0} s");

        settingsScreen.Header("Display, data and tracking");
        settingsScreen.Toggle("Camera picture in game", () => showCameraInGame, v => showCameraInGame = v);
        settingsScreen.Toggle("Angle readout (testing)", () => showDebugReadout, v => showDebugReadout = v);
        settingsScreen.Toggle("Record every frame", () => recordRawAngles, v => recordRawAngles = v);
        if (MoveNetInput != null)
        {
            var m = MoveNetInput;
            settingsScreen.Number("Nose reach (tuning)", () => m.noseReach, v => m.noseReach = v, 0.01f, 0.10f, 0.60f, v => $"{v:0.00}");
            settingsScreen.Toggle("Invert direction", () => m.invert, v => m.invert = v);
        }

        settingsScreen.Info(() =>
            $"{SessionLogger.CountSessions()} sessions saved on this phone. Files:\n{SessionLogger.Folder}");
        settingsScreen.Button("Reset to defaults", ResetToDefaults, new Color(0.45f, 0.20f, 0.20f));

        settingsScreen.Root.gameObject.SetActive(false);
    }

    void BuildCalibration(RectTransform root)
    {
        calibrationScreen = UIFactory.Stretch(UIFactory.Rect("Calibration", root));
        calibrationText = UIFactory.Text("Text", calibrationScreen, "", 46);
        UIFactory.Place(calibrationText.rectTransform, new Vector2(0.5f, 1f), new Vector2(950, 300), new Vector2(0, -330));

        // Large live picture, so the patient can check that head and shoulders are in view.
        calibrationPreview = CreatePreview(calibrationScreen, "CalibrationPreview",
            new Vector2(0.5f, 0.5f), new Vector2(900, 1150), new Vector2(0, -180), out calibrationPreviewFrame);

        var back = UIFactory.Button("Back", calibrationScreen, "< Menu", ShowMenu, Panel, 38);
        UIFactory.Place((RectTransform)back.transform, new Vector2(0f, 1f), new Vector2(240, 100), new Vector2(150, -90));
    }

    void BuildGameScreen(RectTransform root)
    {
        gameScreen = UIFactory.Stretch(UIFactory.Rect("Game", root));

        // The game draws everything below the top bar.
        gameArea = UIFactory.Stretch(UIFactory.Rect("GameArea", gameScreen));
        gameArea.offsetMax = new Vector2(0, -160);

        var bar = UIFactory.Image("TopBar", gameScreen, Panel).rectTransform;
        bar.anchorMin = new Vector2(0, 1);
        bar.anchorMax = new Vector2(1, 1);
        bar.pivot = new Vector2(0.5f, 1f);
        bar.sizeDelta = new Vector2(0, 160);
        bar.anchoredPosition = Vector2.zero;

        var back = UIFactory.Button("Back", bar, "< Menu", ShowMenu, new Color(1, 1, 1, 0.12f), 38);
        UIFactory.Place((RectTransform)back.transform, new Vector2(0f, 0.5f), new Vector2(220, 100), new Vector2(140, 0));

        hudTitle = UIFactory.Text("Title", bar, "", 44);
        UIFactory.Place(hudTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(560, 70), new Vector2(60, 25));

        hudReadout = UIFactory.Text("Readout", bar, "", 26, TextAlignmentOptions.Center, new Color(1, 1, 1, 0.6f));
        UIFactory.Place(hudReadout.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(760, 50), new Vector2(60, -40));

        lostOverlay = UIFactory.Image("LostOverlay", gameScreen, new Color(0, 0, 0, 0.75f)).gameObject;
        UIFactory.Stretch((RectTransform)lostOverlay.transform);
        lostText = UIFactory.Text("Text", lostOverlay.transform,
            "I can't see you.\n\nMake sure your face and both shoulders are in view.\nThe game waits for you.", 48);
        UIFactory.Place(lostText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(950, 500), Vector2.zero);
        lostOverlay.SetActive(false);

        // Small live picture in the top-right corner (drawn above the 'can't see you' overlay,
        // so the patient can see how to get back into view).
        gamePreview = CreatePreview(gameScreen, "GamePreview",
            new Vector2(1f, 1f), new Vector2(240, 320), new Vector2(-140, -350), out gamePreviewFrame);
    }

    void BuildResults(RectTransform root)
    {
        resultScreen = UIFactory.Stretch(UIFactory.Rect("Results", root));

        resultTitle = UIFactory.Text("Title", resultScreen, "", 68);
        UIFactory.Place(resultTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(1000, 160), new Vector2(0, -300));

        resultBody = UIFactory.Text("Body", resultScreen, "", 44, TextAlignmentOptions.Top);
        UIFactory.Place(resultBody.rectTransform, new Vector2(0.5f, 1f), new Vector2(950, 700), new Vector2(0, -750));

        var again = UIFactory.Button("Again", resultScreen, "Play again", () => { if (current != null) StartGame(current); }, null, 48);
        UIFactory.Place((RectTransform)again.transform, new Vector2(0.5f, 0f), new Vector2(700, 150), new Vector2(0, 460));

        var menu = UIFactory.Button("Menu", resultScreen, "Back to menu", ShowMenu, Panel, 48);
        UIFactory.Place((RectTransform)menu.transform, new Vector2(0.5f, 0f), new Vector2(700, 150), new Vector2(0, 270));
    }
}
