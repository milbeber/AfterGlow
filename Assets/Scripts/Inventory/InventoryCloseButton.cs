using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// Крестик без заливки. При наведении за ним проявляется мягкий розовый круг.
public class InventoryCloseButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private static readonly Color GlowTint = new Color(1f, 42f / 255f, 133f / 255f, 1f);

    private Image glow;
    private float blend;
    private bool hovered;

    private void Awake()
    {
        var self = GetComponent<Image>();
        if (self != null)
        {
            self.sprite = null;
            self.type = Image.Type.Simple;
            self.color = new Color(1f, 1f, 1f, 0f);
        }

        var old = transform.Find("HoverGlow");
        if (old != null) Destroy(old.gameObject);

        var frame = transform.parent as RectTransform;
        var rt = (RectTransform)transform;
        if (frame == null) return;

        var glowRt = frame.Find("CloseGlow") as RectTransform;
        if (glowRt == null)
        {
            glowRt = UIStyleKit.Child(frame, "CloseGlow");
            glow = UIStyleKit.AddImage(glowRt, SoftDisc(), GlowTint);
            glow.raycastTarget = false;
        }
        else
        {
            glow = glowRt.GetComponent<Image>();
        }

        UIStyleKit.Place(glowRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), rt.anchoredPosition, rt.sizeDelta + new Vector2(72f, 72f));
        glowRt.SetAsFirstSibling();
        var color = GlowTint;
        color.a = 0f;
        glow.color = color;
    }

    private void Update()
    {
        if (glow == null) return;
        blend = Mathf.MoveTowards(blend, hovered ? 1f : 0f, Time.unscaledDeltaTime / 0.25f);
        var color = GlowTint;
        color.a = blend;
        glow.color = color;
    }

    /// Круг: в центре розовый, к 70% радиуса сходит в ноль, края ещё размыты.
    private static Sprite SoftDisc()
    {
        const int n = 128;
        var px = new float[n * n];
        float cx = (n - 1) * 0.5f;
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float dx = (x - cx) / cx;
                float dy = (y - cx) / cx;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - r / 0.70f);
                px[y * n + x] = a * 0.85f;
            }
        }

        const int blur = 6;
        var blurred = new float[n * n];
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float sum = 0f;
                int count = 0;
                for (int oy = -blur; oy <= blur; oy++)
                {
                    int yy = y + oy;
                    if (yy < 0 || yy >= n) continue;
                    for (int ox = -blur; ox <= blur; ox++)
                    {
                        int xx = x + ox;
                        if (xx < 0 || xx >= n) continue;
                        sum += px[yy * n + xx];
                        count++;
                    }
                }
                blurred[y * n + x] = count > 0 ? sum / count : 0f;
            }
        }

        var colors = new Color32[n * n];
        for (int i = 0; i < colors.Length; i++)
            colors[i] = new Color32(255, 42, 133, (byte)(Mathf.Clamp01(blurred[i]) * 255f));

        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        tex.SetPixels32(colors);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
    }

    public void OnPointerEnter(PointerEventData eventData) => hovered = true;
    public void OnPointerExit(PointerEventData eventData) => hovered = false;
}
