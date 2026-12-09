using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// Панель инвентаря: плашка на 8 ячеек, открывается и закрывается по клавише I.
public class InventoryPanel : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    // Центры ячеек в пикселях новой плашки 1024×576, от левого верхнего угла.
    private static readonly Vector2[] SlotCenters =
    {
        new Vector2(272.5f, 222f),
        new Vector2(431.5f, 222f),
        new Vector2(591f, 222f),
        new Vector2(750.5f, 222f),
        new Vector2(272.5f, 385f),
        new Vector2(431.5f, 385f),
        new Vector2(591f, 385f),
        new Vector2(750.5f, 385f),
    };

    private static readonly Vector2 CloseCenter = new Vector2(847f, 97f);
    private static readonly Vector2 TitleCenter = new Vector2(512f, 78f);

    private const float FrameScale = 1.24f;
    private const float HitSize = 116f;
    private const float IconSize = 87f;

    [SerializeField] private CanvasGroup group;
    [SerializeField] private InventorySlot[] slots = new InventorySlot[ItemCatalog.SlotCount];
    [SerializeField] private TextMeshProUGUI caption;
    [SerializeField] private Button dimmerButton;

    private InputAction toggleAction;
    private InputAction closeAction;
    private int hovered = -1;
    private TextMeshProUGUI itemName;
    private CanvasGroup itemNameGroup;
    private bool showItemName;

    private void Awake()
    {
        // Ячейки не должны строить второе окно. Рамку создаёт только корень панели.
        if (name != "InventoryPanel")
        {
            Destroy(this);
            return;
        }

        if (transform.Find("Frame") == null)
            Build(Resources.Load<ItemCatalog>(ItemCatalog.ResourcePath));

        if (group == null) group = GetComponent<CanvasGroup>();
        HideImmediate();
        Wire();
        PrepareChrome();

        toggleAction = new InputAction("InventoryToggle", InputActionType.Button, "<Keyboard>/i");
        toggleAction.performed += OnToggle;
        closeAction = new InputAction("InventoryClose", InputActionType.Button, "<Keyboard>/escape");
        closeAction.performed += OnClose;
    }

    private void OnEnable()
    {
        toggleAction?.Enable();
        closeAction?.Enable();
        Bind();
    }

    private void Start()
    {
        Bind();
        Refresh();
    }

    private void OnDisable()
    {
        toggleAction?.Disable();
        closeAction?.Disable();
        if (Inventory.Instance != null)
        {
            Inventory.Instance.OnChanged -= Refresh;
            Inventory.Instance.OnSelectionChanged -= RefreshSelection;
        }
        if (IsOpen) HideImmediate();
    }

    private void OnDestroy()
    {
        if (toggleAction != null) toggleAction.performed -= OnToggle;
        if (closeAction != null) closeAction.performed -= OnClose;
        if (IsOpen) IsOpen = false;
    }

    private void Update()
    {
        if (group == null) return;
        float target = IsOpen ? 1f : 0f;
        if (!Mathf.Approximately(group.alpha, target))
            group.alpha = Mathf.MoveTowards(group.alpha, target, Time.unscaledDeltaTime * 8f);

        float dt = Time.unscaledDeltaTime;
        if (slots != null)
        {
            for (int i = 0; i < slots.Length; i++)
                if (slots[i] != null) slots[i].Tick(dt);
        }

        if (itemNameGroup != null)
        {
            float nameTarget = showItemName ? 1f : 0f;
            if (!Mathf.Approximately(itemNameGroup.alpha, nameTarget))
                itemNameGroup.alpha = Mathf.MoveTowards(itemNameGroup.alpha, nameTarget, dt * 6f);
        }

        if (!IsOpen && group.alpha <= 0.01f)
        {
            group.blocksRaycasts = false;
            group.interactable = false;
        }
    }

    public void Toggle()
    {
        if (IsTyping()) return;
        if (IsOpen) Hide();
        else Show();
    }

    public void Show()
    {
        IsOpen = true;
        transform.SetAsLastSibling();
        if (group != null)
        {
            group.blocksRaycasts = true;
            group.interactable = true;
        }
        hovered = -1;
        Refresh();
    }

    public void Hide()
    {
        IsOpen = false;
        hovered = -1;
    }

    public void Build(ItemCatalog catalog)
    {
        if (transform.Find("Frame") != null) return;

        var root = (RectTransform)transform;
        UIStyleKit.Stretch(root);
        group = gameObject.GetComponent<CanvasGroup>();
        if (group == null) group = gameObject.AddComponent<CanvasGroup>();

        var dimmer = UIStyleKit.Child(root, "Dimmer");
        UIStyleKit.Stretch(dimmer);
        var dimmerImage = UIStyleKit.AddImage(dimmer, UIStyleKit.Rounded(8), new Color(0f, 0f, 0f, 0.4f), Image.Type.Sliced);
        dimmerImage.raycastTarget = true;
        dimmerButton = dimmer.gameObject.AddComponent<Button>();
        dimmerButton.targetGraphic = dimmerImage;
        dimmerButton.transition = Selectable.Transition.None;
        var nav = dimmerButton.navigation;
        nav.mode = Navigation.Mode.None;
        dimmerButton.navigation = nav;

        var frameSprite = Resources.Load<Sprite>("AfterGlowUI/InventoryFrame");
        if (frameSprite == null)
        {
            Debug.LogError("[Inventory] Нет спрайта AfterGlowUI/InventoryFrame");
            return;
        }

        var frame = UIStyleKit.Child(root, "Frame");
        var native = frameSprite.rect.size;
        var frameSize = native * FrameScale;
        // Выше центра, чтобы увеличенная плашка не закрывала реплику.
        const float lift = 150f;
        UIStyleKit.Place(frame, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, lift), frameSize);
        var frameImage = UIStyleKit.AddImage(frame, frameSprite, Color.white);
        frameImage.raycastTarget = true;

        var closeRt = UIStyleKit.Child(frame, "Close");
        UIStyleKit.Place(closeRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), ToLocal(CloseCenter, native) * FrameScale, new Vector2(78f, 78f) * FrameScale);
        var closeImage = UIStyleKit.AddImage(closeRt, UIStyleKit.Rounded(8), new Color(1f, 1f, 1f, 0f), Image.Type.Sliced);
        closeImage.raycastTarget = true;
        dimmerButton = closeRt.gameObject.AddComponent<Button>();
        dimmerButton.targetGraphic = closeImage;
        dimmerButton.transition = Selectable.Transition.None;
        var closeNav = dimmerButton.navigation;
        closeNav.mode = Navigation.Mode.None;
        dimmerButton.navigation = closeNav;

        var titleRt = UIStyleKit.Child(frame, "Title");
        UIStyleKit.Place(titleRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), ToLocal(TitleCenter, native) * FrameScale, new Vector2(460f, 48f) * FrameScale);
        caption = UIStyleKit.MakeText(titleRt, "Caption", "Инвентарь", null, 48f, UIStyleKit.Hex("FFE3F1"), TextAlignmentOptions.Center);
        UIStyleKit.Stretch(caption.rectTransform);

        slots = new InventorySlot[ItemCatalog.SlotCount];
        var hit = new Vector2(HitSize, HitSize) * FrameScale;
        var iconSize = new Vector2(IconSize, IconSize) * FrameScale;
        for (int i = 0; i < SlotCenters.Length && i < ItemCatalog.SlotCount; i++)
        {
            var slotRt = UIStyleKit.Child(frame, "Slot_" + (i + 1));
            UIStyleKit.Place(slotRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), ToLocal(SlotCenters[i], native) * FrameScale, hit);

            var hitImage = UIStyleKit.AddImage(slotRt, UIStyleKit.Rounded(4), new Color(1f, 1f, 1f, 0f), Image.Type.Sliced);
            hitImage.raycastTarget = true;

            var iconRt = UIStyleKit.Child(slotRt, "Icon");
            UIStyleKit.Place(iconRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, iconSize);
            var icon = UIStyleKit.AddImage(iconRt, null, Color.white);
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            var slot = slotRt.gameObject.AddComponent<InventorySlot>();
            slot.Index = i;
            slot.Icon = icon;
            slot.SetItem(null);
            slots[i] = slot;
        }
    }

    private void Wire()
    {
        Hook(transform.Find("Dimmer")?.GetComponent<Button>());
        Hook(transform.Find("Frame/Close")?.GetComponent<Button>());

        if (slots == null) return;
        for (int i = 0; i < slots.Length; i++)
        {
            var slot = slots[i];
            if (slot == null) continue;
            // На префабе ссылка скрипта ячейки когда-то не сохранилась: индекс остался 0, иконка пустая.
            slot.Index = i;
            if (slot.Icon == null)
            {
                var icon = slot.transform.Find("Icon");
                if (icon != null) slot.Icon = icon.GetComponent<Image>();
            }
            slot.FitIcon(0.74f);
            slot.Hovered = OnHover;
            slot.Clicked = OnSlotClick;
        }
    }

    /// Уже собранная плашка: без затемнения экрана, с подписью снизу и свечением крестика.
    private void PrepareChrome()
    {
        var dimmer = transform.Find("Dimmer")?.GetComponent<Image>();
        if (dimmer != null)
        {
            var color = dimmer.color;
            color.r = 0f;
            color.g = 0f;
            color.b = 0f;
            color.a = 0.4f;
            dimmer.color = color;
        }

        if (caption != null)
        {
            caption.text = "Инвентарь";
            StylePlateText(caption, 48f, 4f, FontStyles.Normal, UIStyleKit.HeadingFont);
        }

        var frame = transform.Find("Frame") as RectTransform;
        if (frame == null) return;
        FitFrame(frame);

        var nameRt = frame.Find("ItemName") as RectTransform;
        if (nameRt == null)
        {
            nameRt = UIStyleKit.Child(frame, "ItemName");
            nameRt.anchorMin = nameRt.anchorMax = new Vector2(0.5f, 0f);
            nameRt.pivot = new Vector2(0.5f, 0.5f);
            nameRt.anchoredPosition = new Vector2(0f, 148f);
            nameRt.sizeDelta = new Vector2(620f, 52f);

            itemName = UIStyleKit.MakeText(nameRt, "Label", "", null, 36f, UIStyleKit.Hex("FFE3F1"), TextAlignmentOptions.Center);
            UIStyleKit.Stretch(itemName.rectTransform);
        }
        else if (itemName == null)
        {
            itemName = nameRt.GetComponentInChildren<TextMeshProUGUI>(true);
            nameRt.sizeDelta = new Vector2(Mathf.Max(nameRt.sizeDelta.x, 620f), 52f);
        }

        if (itemName != null)
            StylePlateText(itemName, 36f, 1f, FontStyles.Normal);

        itemNameGroup = nameRt.GetComponent<CanvasGroup>();
        if (itemNameGroup == null) itemNameGroup = nameRt.gameObject.AddComponent<CanvasGroup>();
        itemNameGroup.alpha = 0f;
        itemNameGroup.blocksRaycasts = false;
        itemNameGroup.interactable = false;
        foreach (var image in nameRt.GetComponents<Image>())
            image.enabled = false;

        var close = frame.Find("Close");
        if (close != null && close.GetComponent<InventoryCloseButton>() == null)
            close.gameObject.AddComponent<InventoryCloseButton>();
    }

    /// Высота рамки равна ширине по пропорции картинки, спрайт рисуется один раз.
    private static void FitFrame(RectTransform frame)
    {
        var image = frame.GetComponent<Image>();
        if ((image == null || image.sprite == null) && frame.Find("Plate") != null)
            image = frame.Find("Plate").GetComponent<Image>();
        if (image == null || image.sprite == null) return;

        var sprite = image.sprite;
        if (sprite.texture != null)
            sprite.texture.wrapMode = TextureWrapMode.Clamp;
        image.type = Image.Type.Simple;
        image.preserveAspect = false;

        float aspect = sprite.rect.width / Mathf.Max(1f, sprite.rect.height);
        var size = frame.sizeDelta;
        size.y = size.x / aspect;
        frame.sizeDelta = size;

        if (image.transform == frame)
        {
            var plate = UIStyleKit.Child(frame, "Plate");
            UIStyleKit.Stretch(plate);
            var plateImage = plate.gameObject.AddComponent<Image>();
            plateImage.sprite = sprite;
            plateImage.type = Image.Type.Simple;
            plateImage.preserveAspect = false;
            plateImage.raycastTarget = true;
            plateImage.color = Color.white;
            image.sprite = null;
            image.raycastTarget = false;
            image.enabled = false;
        }

        var glow = frame.Find("CloseGlow");
        var plateRt = frame.Find("Plate");
        int order = 0;
        if (glow != null) glow.SetSiblingIndex(order++);
        if (plateRt != null) plateRt.SetSiblingIndex(order);
    }

    private static void StylePlateText(TextMeshProUGUI text, float size, float spacing, FontStyles style, TMP_FontAsset font = null)
    {
        text.font = font != null ? font : UIStyleKit.PickFont(null);
        text.fontSize = size;
        text.enableAutoSizing = false;
        text.fontStyle = style;
        text.characterSpacing = spacing;
        text.color = UIStyleKit.Hex("FFE3F1");
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        text.raycastTarget = false;
        ApplyNameGlow(text);
    }

    private static void ApplyNameGlow(TextMeshProUGUI text)
    {
        if (text.fontSharedMaterial == null) return;
        var mat = new Material(text.fontSharedMaterial);
        mat.SetFloat("_OutlineWidth", 0.18f);
        mat.SetColor("_OutlineColor", new Color(1f, 0.48f, 0.74f, 1f));
        mat.SetFloat("_FaceDilate", 0.08f);
        text.fontMaterial = mat;
    }

    private static void Hook(Button button)
    {
        if (button == null) return;
        button.onClick.RemoveListener(OnAnyHide);
        button.onClick.AddListener(OnAnyHide);
    }

    private static void OnAnyHide()
    {
        var panel = Object.FindFirstObjectByType<InventoryPanel>();
        if (panel != null) panel.Hide();
    }

    private void Bind()
    {
        if (Inventory.Instance == null) return;
        Inventory.Instance.OnChanged -= Refresh;
        Inventory.Instance.OnChanged += Refresh;
        Inventory.Instance.OnSelectionChanged -= RefreshSelection;
        Inventory.Instance.OnSelectionChanged += RefreshSelection;
    }

    private readonly bool[] wasFilled = new bool[ItemCatalog.SlotCount];

    private void Refresh()
    {
        var inv = Inventory.Instance;
        if (slots == null) return;
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] == null) continue;
            var item = inv != null ? inv.Get(i) : null;
            bool filled = item != null;
            slots[i].SetItem(item);
            if (filled && (i >= wasFilled.Length || !wasFilled[i]))
                slots[i].FlashFound();
            if (i < wasFilled.Length) wasFilled[i] = filled;
        }
        RefreshSelection();
        RefreshCaption();
    }

    private void OnSlotClick(int index)
    {
        var inv = Inventory.Instance;
        if (inv == null) return;
        var item = inv.Get(index);
        if (item == null) inv.ClearSelection();
        else inv.Select(item.id);
    }

    private void RefreshSelection()
    {
        if (slots == null) return;
        string selected = Inventory.Instance != null ? Inventory.Instance.SelectedId : null;
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] == null) continue;
            var item = Inventory.Instance != null ? Inventory.Instance.Get(i) : null;
            slots[i].SetSelected(item != null && item.id == selected);
        }
    }

    private void OnHover(int index, bool enter)
    {
        hovered = enter ? index : (hovered == index ? -1 : hovered);
        RefreshCaption();
    }

    private void RefreshCaption()
    {
        if (caption != null) caption.text = "Инвентарь";

        Item item = null;
        if (hovered >= 0 && Inventory.Instance != null)
            item = Inventory.Instance.Get(hovered);

        showItemName = item != null;
        if (showItemName && itemName != null)
            itemName.text = item.displayName;
    }

    private void HideImmediate()
    {
        IsOpen = false;
        if (group == null) return;
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;
    }

    private void OnToggle(InputAction.CallbackContext _) => Toggle();

    private void OnClose(InputAction.CallbackContext _)
    {
        if (IsOpen) Hide();
    }

    private static bool IsTyping()
    {
        var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        return selected != null && selected.GetComponent<TMP_InputField>() != null;
    }

    private static Vector2 ToLocal(Vector2 topLeft, Vector2 frameSize)
    {
        return new Vector2(topLeft.x - frameSize.x * 0.5f, frameSize.y * 0.5f - topLeft.y);
    }
}
