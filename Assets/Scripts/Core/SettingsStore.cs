using UnityEngine;

public static class SettingsStore
{
    const string ExerciseKey = "exercise_settings";

    public static void LoadExercise(ExerciseSettings target)
    {
        if (PlayerPrefs.HasKey(ExerciseKey))
            JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(ExerciseKey), target);
    }

    public static void SaveExercise(ExerciseSettings source)
    {
        PlayerPrefs.SetString(ExerciseKey, JsonUtility.ToJson(source));
        PlayerPrefs.Save();
    }

    public static int GetInt(string key, int fallback) => PlayerPrefs.GetInt(key, fallback);
    public static float GetFloat(string key, float fallback) => PlayerPrefs.GetFloat(key, fallback);
    public static bool GetBool(string key, bool fallback) => PlayerPrefs.GetInt(key, fallback ? 1 : 0) == 1;

    public static void SetInt(string key, int value) { PlayerPrefs.SetInt(key, value); PlayerPrefs.Save(); }
    public static void SetFloat(string key, float value) { PlayerPrefs.SetFloat(key, value); PlayerPrefs.Save(); }
    public static void SetBool(string key, bool value) { PlayerPrefs.SetInt(key, value ? 1 : 0); PlayerPrefs.Save(); }
}
