using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SettingsScreen : MonoBehaviour
{
    [Tooltip("Optional: a text that shows how many sessions are saved and where.")]
    public TMP_Text infoText;
    [Tooltip("The 'Reset to defaults' button.")]
    public Button resetButton;
    [Tooltip("Optional: the Scroll View, so the list always opens at the top.")]
    public ScrollRect scroll;

    /// <summary>Called after any value changes (the app saves here).</summary>
    public Action Changed;

    class NumberDef
    {
        public Func<float> get;
        public Action<float> set;
        public float step, min, max;
        public Func<float, string> format;
    }

    class ToggleDef
    {
        public Func<bool> get;
        public Action<bool> set;
    }

    readonly Dictionary<SettingId, NumberDef> numbers = new Dictionary<SettingId, NumberDef>();
    readonly Dictionary<SettingId, ToggleDef> toggles = new Dictionary<SettingId, ToggleDef>();
    readonly List<Action> refreshers = new List<Action>();
    Func<string> info;
    bool bound;

    public void Number(SettingId id, Func<float> get, Action<float> set, float step, float min, float max,
                       Func<float, string> format)
    {
        numbers[id] = new NumberDef { get = get, set = set, step = step, min = min, max = max, format = format };
    }

    /// <summary>An on/off option shown as one button.</summary>
    public void Toggle(SettingId id, Func<bool> get, Action<bool> set)
    {
        toggles[id] = new ToggleDef { get = get, set = set };
    }

    public void Info(Func<string> text)
    {
        info = text;
    }
    public void Bind()
    {
        if (bound) return;
        bound = true;
        var used = new HashSet<SettingId>();

        foreach (var row in GetComponentsInChildren<NumberSettingRow>(true))
        {
            NumberDef def;
            if (!numbers.TryGetValue(row.setting, out def))
            {
                row.gameObject.SetActive(false);   // this build doesn't offer it
                continue;
            }
            used.Add(row.setting);
            var r = row;   // copies for the lambdas
            var d = def;
            if (r.minus != null) r.minus.onClick.AddListener(() => Change(d, -d.step));
            if (r.plus != null) r.plus.onClick.AddListener(() => Change(d, d.step));
            refreshers.Add(() => { if (r.value != null) r.value.text = d.format(d.get()); });
        }

        foreach (var row in GetComponentsInChildren<ToggleSettingRow>(true))
        {
            ToggleDef def;
            if (row.toggle == null || !toggles.TryGetValue(row.setting, out def))
            {
                row.gameObject.SetActive(false);
                continue;
            }
            used.Add(row.setting);
            var r = row;
            var d = def;
            r.toggle.onValueChanged.AddListener(v =>
            {
                d.set(v);
                r.ShowState();
                Changed?.Invoke();
            });
            
            refreshers.Add(() =>
            {
                r.toggle.SetIsOnWithoutNotify(d.get());
                r.ShowState();
            });
        }

        if (infoText != null && info != null) refreshers.Add(() => infoText.text = info());

        // Help while building the screen: say which settings have no row yet.
        foreach (var id in numbers.Keys)
            if (!used.Contains(id)) Debug.LogWarning("SettingsScreen: no NumberSettingRow for " + id);
        foreach (var id in toggles.Keys)
            if (!used.Contains(id)) Debug.LogWarning("SettingsScreen: no ToggleSettingRow for " + id);
    }

    void Change(NumberDef d, float delta)
    {
        float v = Mathf.Round((d.get() + delta) / d.step) * d.step;   // round to the step, so no 0.30000001
        d.set(Mathf.Clamp(v, d.min, d.max));
        Refresh();
        Changed?.Invoke();
    }

    public void Refresh()
    {
        foreach (var r in refreshers) r();
    }
    void OnEnable()
    {
        if (scroll != null) 
            scroll.verticalNormalizedPosition = 1f;   // open at the top
    }
}
