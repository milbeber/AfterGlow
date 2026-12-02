using UnityEngine;
using UnityEngine.UI;

/// Короткий вылет иконки из сердечка. В комнате сама иконка не висит.
public class ItemDrop : MonoBehaviour
{
    private static readonly Color Pink = new Color(1f, 0.42f, 0.72f, 1f);

    private Image icon;
    private RectTransform rect;
    private Vector2 start;
    private float t;

    public static void Play(Vector3 world, string itemId)
    {
        var sprite = Resources.Load<Sprite>("AfterGlowUI/Items/" + itemId);
        var canvas = FindRoomCanvas();
        if (sprite == null || canvas == null) return;

        var go = new GameObject("ItemDrop", typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(canvas.transform, false);
        rt.SetAsLastSibling();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(86f, 86f);
        rt.localScale = Vector3.one * 0.2f;

        var cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        if (cam == null && canvas.renderMode != RenderMode.ScreenSpaceOverlay) cam = Camera.main;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                (RectTransform)canvas.transform,
                RectTransformUtility.WorldToScreenPoint(cam, world),
                cam,
                out var local))
            rt.anchoredPosition = local;

        var img = UIStyleKit.AddImage(rt, sprite, Pink);
        img.preserveAspect = true;
        img.raycastTarget = false;

        var drop = go.AddComponent<ItemDrop>();
        drop.icon = img;
        drop.rect = rt;
        drop.start = rt.anchoredPosition;
    }

    private void Update()
    {
        t += Time.unscaledDeltaTime;

        float fall = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.5f));
        rect.anchoredPosition = start + new Vector2(0f, Mathf.Lerp(16f, -78f, fall));

        float s = Mathf.Lerp(0.2f, 1.15f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.26f)));
        if (t > 0.4f) s = Mathf.Lerp(1.15f, 0.75f, Mathf.Clamp01((t - 0.4f) / 0.28f));
        rect.localScale = Vector3.one * s;

        var c = Color.Lerp(Pink, Color.white, Mathf.Clamp01(t / 0.28f));
        c.a = t < 0.42f ? 1f : Mathf.Clamp01(1f - (t - 0.42f) / 0.28f);
        icon.color = c;

        if (t >= 0.72f) Destroy(gameObject);
    }

    private static Canvas FindRoomCanvas()
    {
        var canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (var canvas in canvases)
            if (canvas.transform.Find("BG_Art") != null) return canvas.rootCanvas;
        return canvases.Length > 0 ? canvases[0].rootCanvas : null;
    }
}
