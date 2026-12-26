using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public class MinigameResult
{
    public string title;
    public readonly List<string> lines = new List<string>();

    public MinigameResult(string title) { this.title = title; }
    public MinigameResult Add(string line) { lines.Add(line); return this; }
}
public abstract class Minigame : MonoBehaviour
{
    public abstract string Title { get; }
    public abstract string HowToPlay { get; }

    protected HeadInput Head { get; private set; }
    protected ExerciseSettings Settings { get; private set; }
    protected RectTransform Root { get; private set; }

    /// <summary>Seconds played (paused time not counted).</summary>
    protected float Elapsed { get; private set; }

    /// <summary>Shared rep measurement; games may read it, e.g. for their own feedback.</summary>
    protected RepTracker Reps { get; private set; }

    public bool IsRunning { get; private set; }

    Action<MinigameResult> onFinished;
    SessionContext context;
    string sessionId;
    DateTime startedAt;
    float lostSeconds;
    float wallTime;             // seconds since Begin, including pauses (for the angle log)
    StringBuilder angleRows;

    public void Begin(RectTransform root, HeadInput head, ExerciseSettings settings,
                      SessionContext sessionContext, Action<MinigameResult> finished)
    {
        Root = root;
        Head = head;
        Settings = settings;
        onFinished = finished;
        context = sessionContext ?? new SessionContext();
        Elapsed = 0f;
        lostSeconds = 0f;
        wallTime = 0f;
        startedAt = DateTime.Now;
        sessionId = SessionLogger.NewSessionId(context.participant);
        angleRows = context.recordRawAngles ? new StringBuilder() : null;

        Reps = new RepTracker(settings);
        Reps.RepFinished += r => SessionLogger.WriteRep(sessionId, context, Title, r);

        Build();
        IsRunning = true;
    }

    /// <summary>Stop and remove this game's visuals (called by the app). A running game is logged as 'quit'.</summary>
    public void Stop()
    {
        if (IsRunning)
        {
            IsRunning = false;
            LogSession(false, null);
        }
        onFinished = null;
        if (Root != null)
            for (int i = Root.childCount - 1; i >= 0; i--)
                Destroy(Root.GetChild(i).gameObject);
    }

    protected abstract void Build();
    protected abstract void Tick(float dt);

    protected void Finish(MinigameResult result)
    {
        if (!IsRunning) return;
        IsRunning = false;
        LogSession(true, result);
        var callback = onFinished;
        onFinished = null;
        callback?.Invoke(result);
    }

    void Update()
    {
        if (!IsRunning || Head == null) return;
        float dt = Time.deltaTime;
        wallTime += dt;

        if (angleRows != null)
            angleRows.Append(SessionLogger.AngleRow(sessionId, wallTime, Head.IsTracking,
                                                    Head.TurnDegrees, Head.TurnSpeed, Head.ShouldersTurning));

        if (!Head.IsTracking)
        {
            lostSeconds += dt;
            return;   // paused: no game logic, no rep measurement
        }

        Elapsed += dt;
        Reps.Update(Head.TurnDegrees, Head.TurnSpeed, Head.ShouldersTurning, dt, Elapsed);
        Tick(dt);
    }

    void LogSession(bool completed, MinigameResult result)
    {
        Reps.Finish(Elapsed);
        string input = Head is TouchHeadInput ? "touch" : "camera";
        string summary = result != null ? string.Join(" | ", result.lines) : "";
        SessionLogger.WriteSession(sessionId, context, Title, startedAt, completed, input,
                                   Elapsed, lostSeconds, Settings, Reps, summary);
        SessionLogger.WriteAngles(angleRows);
        angleRows = null;
    }
}
