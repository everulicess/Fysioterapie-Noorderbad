using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class SettingsScreen
{
    public RectTransform Root { get; }

    /// <summary>Called after any value changes (the app saves here).</summary>
    public Action Changed;

    readonly List<Action> refreshers = new List<Action>();
    float y;                                   // next row position, from the top
    const float RowHeight = 90f;
    static readonly Color RowColor = new Color(1f, 1f, 1f, 0.06f);
    static readonly Color ButtonColor = new Color(0.16f, 0.42f, 0.55f);

    public SettingsScreen(RectTransform parent, string title)
    {
        Root = UIFactory.Stretch(UIFactory.Rect("Settings", parent));
        var t = UIFactory.Text("Title", Root, title, 56);
        UIFactory.Place(t.rectTransform, new Vector2(0.5f, 1f), new Vector2(1000, 100), new Vector2(0, -90));
        y = -190f;
    }

    public void Header(string text)
    {
        var t = UIFactory.Text("Header", Root, text, 34, TextAlignmentOptions.Left, new Color(1f, 0.85f, 0.5f));
        UIFactory.Place(t.rectTransform, new Vector2(0.5f, 1f), new Vector2(980, 60), new Vector2(0, y - 25));
        y -= 65f;
    }

    /// <summary>A number with - and + buttons. 'format' turns the value into display text.</summary>
    public void Number(string label, Func<float> get, Action<float> set, float step, float min, float max,
                       Func<float, string> format)
    {
        var row = Row(label);
        var valueText = UIFactory.Text("Value", row, "", 38);
        UIFactory.Place(valueText.rectTransform, new Vector2(1f, 0.5f), new Vector2(200, 80), new Vector2(-190, 0));

        Action<float> change = delta =>
        {
            float v = Mathf.Round((get() + delta) / step) * step;   // round to the step, so no 0.30000001
            set(Mathf.Clamp(v, min, max));
            Refresh();
            Changed?.Invoke();
        };
        var minus = UIFactory.Button("Minus", row, "-", () => change(-step), ButtonColor, 52);
        UIFactory.Place((RectTransform)minus.transform, new Vector2(1f, 0.5f), new Vector2(90, 80), new Vector2(-340, 0));
        var plus = UIFactory.Button("Plus", row, "+", () => change(step), ButtonColor, 52);
        UIFactory.Place((RectTransform)plus.transform, new Vector2(1f, 0.5f), new Vector2(90, 80), new Vector2(-50, 0));

        refreshers.Add(() => valueText.text = format(get()));
    }

    /// <summary>An on/off option shown as one button.</summary>
    public void Toggle(string label, Func<bool> get, Action<bool> set)
    {
        var row = Row(label);
        var button = UIFactory.Button("Toggle", row, "", null, ButtonColor, 38);
        UIFactory.Place((RectTransform)button.transform, new Vector2(1f, 0.5f), new Vector2(380, 80), new Vector2(-195, 0));
        button.onClick.AddListener(() =>
        {
            set(!get());
            Refresh();
            Changed?.Invoke();
        });
        refreshers.Add(() => UIFactory.SetLabel(button, get() ? "On" : "Off"));
    }

    /// <summary>A line of text that is recalculated on every refresh (e.g. data info).</summary>
    public void Info(Func<string> text, float height = 130f)
    {
        var t = UIFactory.Text("Info", Root, "", 28, TextAlignmentOptions.TopLeft, new Color(1f, 1f, 1f, 0.7f));
        UIFactory.Place(t.rectTransform, new Vector2(0.5f, 1f), new Vector2(980, height), new Vector2(0, y - height * 0.5f));
        y -= height + 10f;
        refreshers.Add(() => t.text = text());
    }

    /// <summary>A full-width button.</summary>
    public void Button(string label, Action onClick, Color? color = null)
    {
        var b = UIFactory.Button(label, Root, label, onClick, color ?? ButtonColor, 40);
        UIFactory.Place((RectTransform)b.transform, new Vector2(0.5f, 1f), new Vector2(980, 100), new Vector2(0, y - 55));
        y -= 120f;
    }

    public void Refresh()
    {
        foreach (var r in refreshers) r();
    }

    RectTransform Row(string label)
    {
        var bg = UIFactory.Image("Row " + label, Root, RowColor).rectTransform;
        UIFactory.Place(bg, new Vector2(0.5f, 1f), new Vector2(1000, RowHeight - 10f), new Vector2(0, y - RowHeight * 0.5f));
        var t = UIFactory.Text("Label", bg, label, 36, TextAlignmentOptions.Left);
        t.rectTransform.anchorMin = new Vector2(0f, 0f);
        t.rectTransform.anchorMax = new Vector2(0.55f, 1f);
        t.rectTransform.offsetMin = new Vector2(30f, 0f);
        t.rectTransform.offsetMax = Vector2.zero;
        y -= RowHeight;
        return bg;
    }
}
