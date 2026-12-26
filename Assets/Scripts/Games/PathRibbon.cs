using UnityEngine;
using UnityEngine.UI;

public class PathRibbon : MonoBehaviour
{
    [Tooltip("One strip of the path that will be used for the whole path.")]
    public Image stripTemplate;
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
        if (strips == null) return;   // no template assigned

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
        }
    }

    void CreateStrips()
    {
        if (stripTemplate == null)
        {
            Debug.LogError("PathRibbon: assign a Strip Template (an Image child of the Path object).");
            return;
        }
        if (strips != null)
            foreach (var s in strips)
                if (s != null) Destroy(s.gameObject);

        stripTemplate.gameObject.SetActive(false);
        strips = new Image[segments];
        for (int i = 0; i < segments; i++)
        {
            var copy = Instantiate(stripTemplate, transform);
            copy.name = "Strip_" + i;
            copy.raycastTarget = false;
            copy.gameObject.SetActive(true);
            strips[i] = copy;
        }
    }
}
