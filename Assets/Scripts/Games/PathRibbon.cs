using UnityEngine;
using UnityEngine.UI;

public class PathRibbon : MonoBehaviour
{
    public Color color = new Color(0.93f, 0.86f, 0.70f);
    public float amplitude = 0.36f;    // swing from the centre (fraction of width)
    public float wavelength = 1.2f;    // height of one full swing (1 = whole rect height)
    public float width = 0.15f;        // path width (fraction of width)
    public float scrollSpeed = 0.12f;  // rect heights per second
    [Tooltip("More strips = smoother edges.")]
    public int segments = 120;

    float scroll;
    Image[] strips;

    public float HalfWidth => 0.5f * width;

    /// <summary>How far the path has moved since StartAt(), in rect heights.</summary>
    public float Travelled { get; private set; }

    /// <summary>Restart so that the path is exactly in the middle at height y (where the ball is).</summary>
    public void StartAt(float y)
    {
        scroll = -y;   // sin(0) = 0 -> centre 0.5 at that height
        Travelled = 0f;
        Redraw();
    }

    /// <summary>Centre of the path (0..1 across) at height y (0..1 up).</summary>
    public float CenterAt(float y)
    {
        float a = Mathf.Min(amplitude, 0.5f - HalfWidth);
        return 0.5f + a * Mathf.Sin(2f * Mathf.PI * (y + scroll) / Mathf.Max(0.05f, wavelength));
    }

    /// <summary>Move the pattern down and redraw. Called by the game, so it stops when the game pauses.</summary>
    public void Advance(float dt)
    {
        scroll += scrollSpeed * dt;
        Travelled += scrollSpeed * dt;
        Redraw();
    }

    void Start()
    {
        Redraw();   // show the path straight away, before the first Advance
    }

    void Redraw()
    {
        if (strips == null || strips.Length != segments) CreateStrips();

        for (int i = 0; i < segments; i++)
        {
            float y = (i + 0.5f) / segments;
            float centre = CenterAt(y);
            var r = strips[i].rectTransform;
            // Anchors are fractions of this rect, so the strips follow its size automatically.
            r.anchorMin = new Vector2(centre - HalfWidth, (float)i / segments);
            r.anchorMax = new Vector2(centre + HalfWidth, (float)(i + 1) / segments);
            r.offsetMin = new Vector2(0f, -1f);   // 1 pixel overlap so no gaps show between strips
            r.offsetMax = new Vector2(0f, 1f);
            strips[i].color = color;
        }
    }

    void CreateStrips()
    {
        if (strips != null)
            foreach (var s in strips)
                if (s != null) Destroy(s.gameObject);

        strips = new Image[segments];
        for (int i = 0; i < segments; i++)
        {
            var go = new GameObject("Strip_" + i, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            var img = go.GetComponent<Image>();
            img.raycastTarget = false;
            strips[i] = img;
        }
    }
}
