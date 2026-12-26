using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

public class SessionContext
{
    public string participant = "P01";     // a code, never a name
    public bool recordRawAngles = false;   // also save the angle of every frame (bigger files)
}
public static class SessionLogger
{
    public static string Folder => Path.Combine(Application.persistentDataPath, "EverVacaData");

    public const string SessionsHeader =
        "session_id,participant,date,start_time,game,end_reason,completed,input,played_s,tracking_lost_s," +
        "target_deg,tolerance_deg,hold_s,reps_per_side,max_speed_deg_s,cycle_s,game_s," +
        "attempts_left,attempts_right,reached_left,reached_right,held_left,held_right," +
        "mean_peak_left_deg,mean_peak_right_deg,max_peak_left_deg,max_peak_right_deg," +
        "reps_too_fast,reps_shoulders,mean_hold_sd_deg,game_summary";

    public const string RepsHeader =
        "session_id,participant,game,rep,side,start_s,duration_s,reached_target,time_to_target_s," +
        "peak_deg,hold_s,held_long_enough,hold_sd_deg,max_speed_deg_s,too_fast,shoulders";

    public const string AnglesHeader = "session_id,t_s,tracking,turn_deg,speed_deg_s,shoulders";

    public static string NewSessionId(string participant) =>
        $"{DateTime.Now:yyyyMMdd-HHmmss}-{participant}";

    public static void WriteRep(string sessionId, SessionContext context, string game, RepRecord r)
    {
        string line = string.Join(",",
            sessionId, context.participant, Quote(game), r.index, r.side < 0 ? "L" : "R",
            F(r.startTime), F(r.duration), B(r.reachedTarget), F(r.timeToTarget),
            F(r.peakDegrees), F(r.holdSeconds), B(r.heldLongEnough), F(r.holdSteadiness),
            F(r.maxSpeed), B(r.tooFast), B(r.shoulders));
        Append("reps.csv", RepsHeader, line);
    }

    public static void WriteSession(string sessionId, SessionContext context, string game, DateTime startedAt,
                                    bool completed, string input, float playedSeconds, float lostSeconds,
                                    ExerciseSettings s, RepTracker reps, string gameSummary)
    {
        string line = string.Join(",",
            sessionId, context.participant, startedAt.ToString("yyyy-MM-dd"), startedAt.ToString("HH:mm:ss"),
            Quote(game), completed ? "finished" : "quit", B(completed), input, F(playedSeconds), F(lostSeconds),
            F(s.targetDegrees), F(s.toleranceDegrees), F(s.holdSeconds), s.repsPerSide, F(s.maxTurnSpeed),
            F(s.cycleSeconds), F(s.gameSeconds),
            reps.Attempts(-1), reps.Attempts(1), reps.Reached(-1), reps.Reached(1), reps.Held(-1), reps.Held(1),
            F(reps.MeanPeak(-1)), F(reps.MeanPeak(1)), F(reps.MaxPeak(-1)), F(reps.MaxPeak(1)),
            reps.TooFastCount, reps.ShoulderCount, F(reps.MeanHoldSteadiness()),
            Quote(gameSummary ?? ""));
        Append("sessions.csv", SessionsHeader, line);
    }

    /// <summary>Raw angle rows collected during a session, written in one go at the end.</summary>
    public static void WriteAngles(StringBuilder rows)
    {
        if (rows == null || rows.Length == 0) return;
        Append("angles.csv", AnglesHeader, rows.ToString().TrimEnd('\n'));
    }

    public static string AngleRow(string sessionId, float t, bool tracking, float turn, float speed, bool shoulders) =>
        string.Join(",", sessionId, F(t), B(tracking), F(turn), F(speed), B(shoulders)) + "\n";

    /// <summary>How many sessions are saved (rows in sessions.csv).</summary>
    public static int CountSessions()
    {
        try
        {
            string path = Path.Combine(Folder, "sessions.csv");
            if (!File.Exists(path)) return 0;
            return Mathf.Max(0, File.ReadAllLines(path).Length - 1);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[SessionLogger] " + e.Message);
            return 0;
        }
    }

    // ---------------------------------------------------------------- helpers

    static void Append(string fileName, string header, string text)
    {
        try
        {
            Directory.CreateDirectory(Folder);
            string path = Path.Combine(Folder, fileName);
            bool isNew = !File.Exists(path);
            using (var writer = new StreamWriter(path, true, new UTF8Encoding(false)))
            {
                if (isNew) writer.WriteLine(header);
                writer.WriteLine(text);
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"[SessionLogger] Could not write {fileName}: {e.Message}");
        }
    }

    /// <summary>Number with a dot as decimal separator, whatever the phone's language.</summary>
    static string F(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);

    static string B(bool v) => v ? "1" : "0";

    /// <summary>Wrap text in quotes so commas inside it don't break the columns.</summary>
    static string Quote(string s) => "\"" + s.Replace("\"", "\"\"") + "\"";
}
