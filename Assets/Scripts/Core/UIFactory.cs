using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class UIFactory
{
    static Sprite circle;
    /// <summary>A soft-edged white circle, generated once.</summary>
    public static Sprite Circle
    {
        get
        {
            if (circle == null) circle = MakeCircle(128);
            return circle;
        }
    }

    public static RectTransform Rect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    /// <summary>Make the rect fill its parent.</summary>
    public static RectTransform Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;
        return r;
    }

    /// <summary>Anchor at a point of the parent (0..1), with a size and an offset in pixels.</summary>
    public static RectTransform Place(RectTransform r, Vector2 anchor, Vector2 size, Vector2 offset)
    {
        r.anchorMin = r.anchorMax = anchor;
        r.sizeDelta = size;
        r.anchoredPosition = offset;
        return r;
    }

    public static Image Image(string name, Transform parent, Color color, Sprite sprite = null)
    {
        var r = Rect(name, parent);
        var img = r.gameObject.AddComponent<Image>();
        img.color = color;
        img.sprite = sprite;
        img.raycastTarget = false;
        return img;
    }

    /// <summary>A TextMeshPro text. Uses the default font from TMP Settings (needs TMP Essentials).</summary>
    public static TMP_Text Text(string name, Transform parent, string text, float size,
                                TextAlignmentOptions alignment = TextAlignmentOptions.Center, Color? color = null)
    {
        var r = Rect(name, parent);
        var t = r.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.alignment = alignment;
        t.color = color ?? Color.white;
        t.raycastTarget = false;
        t.richText = false;                         // so "< Menu" is shown as plain text
        t.overflowMode = TextOverflowModes.Overflow;
        return t;
    }

    public static Button Button(string name, Transform parent, string label, Action onClick,
                                Color? background = null, int fontSize = 44)
    {
        var img = Image(name, parent, background ?? new Color(0.16f, 0.42f, 0.55f));
        img.raycastTarget = true;
        var button = img.gameObject.AddComponent<Button>();
        button.targetGraphic = img;
        if (onClick != null) button.onClick.AddListener(() => onClick());

        var text = Text("Label", img.transform, label, fontSize);
        Stretch(text.rectTransform);
        return button;
    }

    public static void SetLabel(Button button, string label)
    {
        var t = button.GetComponentInChildren<TMP_Text>();
        if (t != null) t.text = label;
    }

    static Sprite MakeCircle(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        float r = size * 0.5f;
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                byte a = (byte)(Mathf.Clamp01(r - d) * 255f);   // 1-pixel soft edge
                pixels[y * size + x] = new Color32(255, 255, 255, a);
            }
        tex.SetPixels32(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }
}
