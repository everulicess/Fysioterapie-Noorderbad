using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
#if UNITY_ANDROID
using UnityEngine.Android;
#endif

public class PrototypeApp : MonoBehaviour
{
    [Serializable]
    public class GameEntry
    {
        [Tooltip("The minigame prefab (LighthouseGame, WindingPathGame or CleaningGame on its root).")]
        public Minigame prefab;
        [Tooltip("The menu button that starts this game.")]
        public Button playButton;
    }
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
    [Header("Minigames (prefab + its menu button)")]
    public GameEntry[] games = new GameEntry[0];

    [Header("Screens (children of the Canvas)")]
    public GameObject menuScreen;
    public GameObject calibrationScreen;
    public GameObject gameScreen;
    public GameObject resultScreen;
    public SettingsScreen settingsScreen;

    [Header("Menu screen")]
    public Button settingsButton;
    [Tooltip("Optional: switches between camera and touch input (for testing).")]
    public Button inputButton;
    [Tooltip("Optional: small text with participant, settings and number of saved sessions.")]
    public TMP_Text menuInfo;

    [Header("Calibration screen")]
    [Tooltip("The instruction text (e.g. the text in your Camera check card).")]
    public TMP_Text calibrationText;
    [Tooltip("The camera frame object (hidden in touch mode).")]
    public GameObject calibrationPreviewFrame;
    [Tooltip("The RawImage inside the camera frame, with an Aspect Ratio Fitter.")]
    public RawImage calibrationPreview;
    [Tooltip("Optional: the head-and-shoulders outline on top of the camera picture.")]
    public Image calibrationOutline;
    [Tooltip("Optional: outline picture while searching (dashed).")]
    public Sprite outlineSearching;
    [Tooltip("Optional: outline picture when the patient is in view (solid lime).")]
    public Sprite outlineAligned;

    [Header("Game screen")]
    [Tooltip("Empty, stretched object under the top bar. The minigame prefab is placed inside it.")]
    public RectTransform gameArea;
    [Tooltip("The title in the top bar.")]
    public TMP_Text hudTitle;
    [Tooltip("Optional: the live angle readout (for testing).")]
    public TMP_Text hudReadout;
    [Tooltip("Optional: the small dot in the top bar that shows if tracking works.")]
    public Image trackingDot;
    public Color trackingOnColor = new Color32(0xA0, 0xC4, 0x14, 0xFF);    // Brand lime
    public Color trackingLostColor = new Color32(0xEE, 0x7A, 0x0D, 0xFF);  // Accent orange
    [Tooltip("The 'I can't see you' overlay (its text is set in the Editor).")]
    public GameObject lostOverlay;
    [Tooltip("Optional: the small camera frame in the corner.")]
    public GameObject gamePreviewFrame;
    [Tooltip("Optional: the RawImage inside it, with an Aspect Ratio Fitter.")]
    public RawImage gamePreview;

    [Header("Results screen")]
    public TMP_Text resultTitle;
    public TMP_Text resultBody;
    public Button playAgainButton;

    [Header("Every button that goes back to the menu")]
    [Tooltip("The 'Menu' buttons in the top bars, the results 'Back to menu' button, etc.")]
    public Button[] menuButtons = new Button[0];

    Minigame selected;   // the prefab chosen in the menu (kept for 'Play again')
    Minigame current;    // the running copy, or null
    HeadInput head;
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
        head = (Application.isEditor && touchInputInEditor) || cameraInput == null ? touchInput : cameraInput;
        if (head == null) head = cameraInput;

        defaultSettingsJson = JsonUtility.ToJson(settings);   // the Inspector values, for 'Reset to defaults'
        if (MoveNetInput != null) defaultNoseReach = MoveNetInput.noseReach;
        LoadPrefs();

        ConnectButtons();
        DefineSettings();
        UpdateInputLabel();
        ShowMenu();
    }

    // ---------------------------------------------------------------- screens
    void ConnectButtons()
    {
        foreach (var entry in games)
        {
            if (entry == null || entry.playButton == null) continue;
            if (entry.prefab == null)
            {
                entry.playButton.interactable = false;   // game not built yet
                continue;
            }
            var prefab = entry.prefab;   // copy for the lambda
            entry.playButton.onClick.AddListener(() => StartGame(prefab));
        }

        OnClick(settingsButton, ShowSettings);
        OnClick(inputButton, ToggleInput);
        OnClick(playAgainButton, () => { if (selected != null) StartGame(selected); });
        foreach (var b in menuButtons) OnClick(b, ShowMenu);
        if (settingsScreen != null) OnClick(settingsScreen.resetButton, ResetToDefaults);
    }
    static void OnClick(Button button, UnityAction action)
    {
        if (button != null) button.onClick.AddListener(action);
    }
    void ShowMenu()
    {
        StopCurrentGame();
        RefreshMenuInfo();
        SetScreen(menuScreen);
    }

    void ShowSettings()
    {
        if (settingsScreen == null) return;
        settingsScreen.Refresh();
        SetScreen(settingsScreen.gameObject);
    }

    void StartGame(Minigame prefab)
    {
        if (head == null)
        {
            Debug.LogError("PrototypeApp: no head input assigned.");
            return;
        }
        StopCurrentGame();
        selected = prefab;
        if (hudTitle != null) hudTitle.text = prefab.Title;
        SetScreen(calibrationScreen);
        head.StartCalibration(calibrationSeconds);
    }

    void BeginSelectedGame()
    {
        SetScreen(gameScreen);   // first, so the game area has its size
        current = Instantiate(selected, gameArea);
        current.name = selected.name;
        var context = new SessionContext { participant = ParticipantCode, recordRawAngles = recordRawAngles };
        current.Begin(head, settings, context, OnGameFinished);
    }

    void OnGameFinished(MinigameResult result)
    {
        if (resultTitle != null) resultTitle.text = result.title;
        if (resultBody != null) resultBody.text = string.Join("\n", result.lines);
        StopCurrentGame();
        SetScreen(resultScreen);
    }

    void StopCurrentGame()
    {
        if (current == null) return;
        current.Stop();
        Destroy(current.gameObject);
        current = null;
    }

    void SetScreen(GameObject screen)
    {
        Show(menuScreen, screen);
        Show(calibrationScreen, screen);
        Show(gameScreen, screen);
        Show(resultScreen, screen);
        if (settingsScreen != null) Show(settingsScreen.gameObject, screen);
    }

    void ToggleInput()
    {
        if (cameraInput == null || touchInput == null) return;
        head = head == cameraInput ? touchInput : cameraInput;
        UpdateInputLabel();
    }
    static void Show(GameObject candidate, GameObject active)
    {
        if (candidate != null) candidate.SetActive(candidate == active);
    }
    void UpdateInputLabel()
    {
        if (inputButton == null) return;
        var label = inputButton.GetComponentInChildren<TMP_Text>();
        if (label != null) label.text = head == touchInput ? "Input: touch (test mode)" : "Input: camera";
    }
    string InputLabel() => head == touchInput ? "Input: touch (test mode)" : "Input: camera";

    // ---------------------------------------------------------------- saved settings
    void DefineSettings()
    {
        var screen = settingsScreen;
        if (screen == null) return;
        var s = settings;
        screen.Changed = SavePrefs;

        screen.Number(SettingId.Participant, () => participant, v => participant = Mathf.RoundToInt(v),
                      1f, 1f, 99f, v => "P" + Mathf.RoundToInt(v).ToString("00"));
        screen.Number(SettingId.TargetAngle, () => s.targetDegrees, v => s.targetDegrees = v, 5f, 10f, 90f, v => $"{v:0}°");
        screen.Number(SettingId.Tolerance, () => s.toleranceDegrees, v => s.toleranceDegrees = v, 1f, 2f, 25f, v => $"{v:0}°");
        screen.Number(SettingId.HoldTime, () => s.holdSeconds, v => s.holdSeconds = v, 0.5f, 0f, 10f, v => $"{v:0.0} s");
        screen.Number(SettingId.RepsPerSide, () => s.repsPerSide, v => s.repsPerSide = Mathf.RoundToInt(v), 1f, 1f, 20f, v => $"{v:0}");
        screen.Number(SettingId.MaxTurnSpeed, () => s.maxTurnSpeed, v => s.maxTurnSpeed = v, 10f, 20f, 300f, v => $"{v:0}°/s");
        screen.Number(SettingId.PathSwing, () => s.cycleSeconds, v => s.cycleSeconds = v, 1f, 4f, 20f, v => $"{v:0} s");
        screen.Number(SettingId.CleaningTime, () => s.gameSeconds, v => s.gameSeconds = v, 10f, 20f, 300f, v => $"{v:0} s");

        screen.Toggle(SettingId.CameraInGame, () => showCameraInGame, v => showCameraInGame = v);
        screen.Toggle(SettingId.AngleReadout, () => showDebugReadout, v => showDebugReadout = v);
        screen.Toggle(SettingId.RecordEveryFrame, () => recordRawAngles, v => recordRawAngles = v);
        if (MoveNetInput != null)
        {
            var m = MoveNetInput;
            screen.Number(SettingId.NoseReach, () => m.noseReach, v => m.noseReach = v, 0.01f, 0.10f, 0.60f, v => $"{v:0.00}");
            screen.Toggle(SettingId.InvertDirection, () => m.invert, v => m.invert = v);
        }

        screen.Info(() => $"{SessionLogger.CountSessions()} sessions saved on this phone. Files:\n{SessionLogger.Folder}");
        screen.Bind();
    }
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
        if (settingsScreen != null) 
            settingsScreen.Refresh();
    }

    void RefreshMenuInfo()
    {
        if (menuInfo == null) return;
        var s = settings;
        menuInfo.text =
            $"Participant {ParticipantCode}   ·   target {s.targetDegrees:0}° each side   ·   tolerance {s.toleranceDegrees:0}°\n" +
            $"hold {s.holdSeconds:0.#} s   ·   {s.repsPerSide} reps per side   ·   {SessionLogger.CountSessions()} sessions saved";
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

        if (calibrationScreen != null && calibrationScreen.activeSelf) UpdateCalibration();
        if (gameScreen != null && gameScreen.activeSelf) UpdateGameScreen();
    }
    void UpdateCalibration()
    {
        if (head.IsCalibrating)
        {
            if (calibrationText != null)
                calibrationText.text = head.IsTracking
                    ? "Look straight at the phone for 3 seconds"
                    : "Sit so I can see your head and shoulders";
            if (calibrationOutline != null)
            {
                var sprite = head.IsTracking ? outlineAligned : outlineSearching;
                if (sprite != null) calibrationOutline.sprite = sprite;
            }
        }
        else if (head.LastCalibrationOk)
        {
            BeginSelectedGame();
        }
        else
        {
            head.StartCalibration(calibrationSeconds);   // nothing seen: try again
        }
    }
    void UpdateGameScreen()
    {
        bool tracking = head.IsTracking;
        if (lostOverlay != null) lostOverlay.SetActive(!tracking);
        if (trackingDot != null) trackingDot.color = tracking ? trackingOnColor : trackingLostColor;

        if (hudReadout != null)
        {
            hudReadout.gameObject.SetActive(showDebugReadout);
            if (showDebugReadout)
                hudReadout.text = tracking
                    ? $"turn {head.TurnDegrees:+0;-0;0}°  speed {head.TurnSpeed:0}°/s" + (head.ShouldersTurning ? "  SHOULDERS" : "")
                    : "no tracking";
        }
    }
    /// <summary>Shows the live camera picture: large while calibrating, small in a corner while playing.</summary>
    void UpdateCameraPreviews()
    {
        bool cameraMode = head == cameraInput && cameraFeed != null && cameraFeed.Upright != null;
        if (calibrationPreviewFrame != null) calibrationPreviewFrame.SetActive(cameraMode);
        if (gamePreviewFrame != null) gamePreviewFrame.SetActive(cameraMode && showCameraInGame);
        if (!cameraMode) return;

        // The upright texture can be recreated (e.g. when its size changes), so assign it every frame.
        var tex = cameraFeed.Upright;
        float aspect = (float)tex.width / tex.height;
        ShowPicture(calibrationPreview, tex, aspect);
        ShowPicture(gamePreview, tex, aspect);
    }
    static void ShowPicture(RawImage preview, Texture tex, float aspect)
    {
        if (preview == null) return;
        preview.texture = tex;
        var fitter = preview.GetComponent<AspectRatioFitter>();
        if (fitter != null) fitter.aspectRatio = aspect;
    }
}
