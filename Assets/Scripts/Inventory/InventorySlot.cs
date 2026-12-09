using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// Одна ячейка: ловит наведение и показывает иконку предмета.
public class InventorySlot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    public int Index;
    public Image Icon;
    public System.Action<int, bool> Hovered;
    public System.Action<int> Clicked;

    private static readonly Color FoundPink = new Color(1f, 0.45f, 0.74f, 1f);
    private static readonly Color GlowPink = new Color(1f, 0.55f, 0.8f, 1f);
    private Item current;
    private Image glow;
    private float flash;
    private float hoverBlend;
    private bool pointerOver;
    private bool selected;

    public void FitIcon(float fraction)
    {
        if (Icon == null) return;
        var slot = (RectTransform)transform;
        float side = Mathf.Min(slot.sizeDelta.x, slot.sizeDelta.y) * fraction;
        Icon.rectTransform.sizeDelta = new Vector2(side, side);
        EnsureGlow(side * 1.35f);
    }

    public void SetItem(Item item)
    {
        current = item;
        if (Icon == null) return;
        Icon.sprite = item != null ? item.icon : null;
        Icon.enabled = Icon.sprite != null;
        if (flash <= 0f) Icon.color = Color.white;
        if (item == null) pointerOver = false;
    }

    public void FlashFound()
    {
        flash = 1f;
        if (Icon != null) Icon.color = FoundPink;
    }

    public void Tick(float dt)
    {
        if (Icon != null && flash > 0f)
        {
            flash = Mathf.MoveTowards(flash, 0f, dt * 0.85f);
            Icon.color = Color.Lerp(Color.white, FoundPink, flash);
        }

        bool lift = (pointerOver || selected) && current != null;
        hoverBlend = Mathf.MoveTowards(hoverBlend, lift ? 1f : 0f, dt * 8f);
        float scale = Mathf.Lerp(1f, 1.08f, hoverBlend);
        if (Icon != null) Icon.rectTransform.localScale = Vector3.one * scale;
        if (glow != null)
        {
            var color = GlowPink;
            color.a = hoverBlend * 0.62f;
            glow.color = color;
            glow.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.92f, 1.08f, hoverBlend);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        pointerOver = current != null;
        Hovered?.Invoke(Index, true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        pointerOver = false;
        Hovered?.Invoke(Index, false);
    }

    public void OnPointerClick(PointerEventData eventData) => Clicked?.Invoke(Index);

    public void SetSelected(bool value) => selected = value && current != null;

    private void EnsureGlow(float size)
    {
        if (glow != null)
        {
            glow.rectTransform.sizeDelta = new Vector2(size, size);
            return;
        }

        var rt = UIStyleKit.Child(transform, "Glow");
        rt.SetAsFirstSibling();
        UIStyleKit.Place(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size));
        glow = UIStyleKit.AddImage(rt, UIStyleKit.SoftCircle(), new Color(GlowPink.r, GlowPink.g, GlowPink.b, 0f));
        glow.raycastTarget = false;
    }
}
