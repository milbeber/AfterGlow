using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// День 19: плашка настроек. Громкость, разрешение и режим окна пишутся в PlayerPrefs по кнопке «Применить».
public class SettingsPanel : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    private const float FrameScale = 1.62f;
    private const float TextSize = 32f;
    private static readonly Vector2 Native = new Vector2(1024f, 576f);
    private static readonly Vector2 CloseCenter = new Vector2(938f, 62f);
    private static readonly Color PinkText = new Color(1f, 0.86f, 0.92f, 1f);
    private static readonly Color FillPink = new Color(0.9f, 0.28f, 0.52f, 1f);

    private CanvasGroup group;
    private Slider musicSlider;
    private Slider effectsSlider;
    private Slider voiceSlider;
    private TextMeshProUGUI musicPercent;
    private TextMeshProUGUI effectsPercent;
    private TextMeshProUGUI voicePercent;
    private TextMeshProUGUI resolutionLabel;
    private TextMeshProUGUI windowLabel;
    private readonly List<Vector2Int> resolutions = new List<Vector2Int>();
    private int resolutionIndex;
    private int windowMode;
    private InputAction closeAction;

    public static void Open(Canvas canvas)
    {
        if (canvas == null)
        {
            Debug.LogWarning("[Settings] Нет канваса для панели настроек.");
            return;
        }

        var panel = Object.FindFirstObjectByType<SettingsPanel>(FindObjectsInactive.Include);
        if (panel == null)
        {
            var go = new GameObject("SettingsPanel", typeof(RectTransform));
            go.transform.SetParent(canvas.rootCanvas.transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            panel = go.AddComponent<SettingsPanel>();
        }

        panel.transform.SetAsLastSibling();
        panel.Show();
    }

    private void Awake()
    {
        if (name != "SettingsPanel")
        {
            Destroy(this);
            return;
        }

        Build();
        closeAction = new InputAction("SettingsClose", InputActionType.Button, "<Keyboard>/escape");
        closeAction.performed += OnEscape;
        HideImmediate();
    }

    private void OnEnable() => closeAction?.Enable();

    private void OnDisable() => closeAction?.Disable();

    private void OnDestroy()
    {
        if (closeAction != null)
        {
            closeAction.performed -= OnEscape;
            closeAction.Dispose();
        }
    }

    private void OnEscape(InputAction.CallbackContext ctx)
    {
        if (IsOpen) Hide();
    }

    public void Show()
    {
        GameSettings.Load();
        ReadSaved();
        IsOpen = true;
        if (group != null)
        {
            group.alpha = 1f;
            group.interactable = true;
            group.blocksRaycasts = true;
        }
    }

    public void Hide()
    {
        AudioListener.volume = GameSettings.MusicVolume;
        HideImmediate();
    }

    private void HideImmediate()
    {
        IsOpen = false;
        if (group == null) return;
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;
    }

    private void ReadSaved()
    {
        RebuildResolutions();
        resolutionIndex = 0;
        for (int i = 0; i < resolutions.Count; i++)
        {
            if (resolutions[i].x == GameSettings.Width && resolutions[i].y == GameSettings.Height)
                resolutionIndex = i;
        }

        windowMode = GameSettings.WindowMode;
        if (musicSlider != null) musicSlider.SetValueWithoutNotify(GameSettings.MusicVolume);
        if (effectsSlider != null) effectsSlider.SetValueWithoutNotify(GameSettings.EffectsVolume);
        if (voiceSlider != null) voiceSlider.SetValueWithoutNotify(GameSettings.VoiceVolume);
        RefreshCaptions();
    }

    private void RebuildResolutions()
    {
        resolutions.Clear();
        int maxW = Display.main.systemWidth;
        int maxH = Display.main.systemHeight;
        if (maxW < 1280 || maxH < 720)
        {
            maxW = 2560;
            maxH = 1440;
        }
        foreach (var size in GameSettings.Resolutions)
        {
            if (size.x <= maxW + 16 && size.y <= maxH + 16)
                resolutions.Add(size);
        }

        if (resolutions.Count == 0)
            resolutions.Add(new Vector2Int(1920, 1080));
    }

    private void Apply()
    {
        var size = resolutions[Mathf.Clamp(resolutionIndex, 0, resolutions.Count - 1)];
        GameSettings.Save(musicSlider.value, effectsSlider.value, voiceSlider.value, size.x, size.y, windowMode);
    }

    private void ResetDefaults()
    {
        musicSlider.value = GameSettings.DefaultVolume;
        effectsSlider.value = GameSettings.DefaultVolume;
        voiceSlider.value = GameSettings.DefaultVolume;
        windowMode = 1;
        resolutionIndex = 0;
        for (int i = 0; i < resolutions.Count; i++)
        {
            if (resolutions[i].x == 1920 && resolutions[i].y == 1080)
                resolutionIndex = i;
        }

        RefreshCaptions();
        Apply();
    }

    private void StepResolution(int dir)
    {
        if (resolutions.Count == 0) return;
        resolutionIndex = (resolutionIndex + dir + resolutions.Count) % resolutions.Count;
        RefreshCaptions();
    }

    private void StepWindow(int dir)
    {
        windowMode = (windowMode + dir + 3) % 3;
        RefreshCaptions();
    }

    private void RefreshCaptions()
    {
        SetPercent(musicPercent, musicSlider);
        SetPercent(effectsPercent, effectsSlider);
        SetPercent(voicePercent, voiceSlider);
        if (resolutionLabel != null && resolutions.Count > 0)
        {
            var size = resolutions[Mathf.Clamp(resolutionIndex, 0, resolutions.Count - 1)];
            resolutionLabel.text = size.x + "×" + size.y;
        }

        if (windowLabel != null)
            windowLabel.text = GameSettings.WindowModeName(windowMode);
    }

    private static void SetPercent(TextMeshProUGUI label, Slider slider)
    {
        if (label == null || slider == null) return;
        label.text = Mathf.RoundToInt(slider.value * 100f) + "%";
    }

    private void Build()
    {
        group = gameObject.AddComponent<CanvasGroup>();

        var dimmerRt = UIStyleKit.Child(transform, "Dimmer");
        UIStyleKit.Stretch(dimmerRt);
        var dimmerImage = UIStyleKit.AddImage(dimmerRt, UIStyleKit.Rounded(4), new Color(0f, 0f, 0f, 0.45f));
        dimmerImage.raycastTarget = true;
        var dimmerButton = dimmerRt.gameObject.AddComponent<Button>();
        dimmerButton.targetGraphic = dimmerImage;
        dimmerButton.transition = Selectable.Transition.None;
        dimmerButton.onClick.AddListener(Hide);

        var frame = UIStyleKit.Child(transform, "Frame");
        var frameSprite = Load("SettingsFrame");
        var frameSize = Native * FrameScale;
        UIStyleKit.Place(frame, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, frameSize);
        var frameImage = UIStyleKit.AddImage(frame, frameSprite, Color.white);
        frameImage.preserveAspect = true;
        frameImage.raycastTarget = true;

        var title = Bold(UIStyleKit.MakeText(frame, "Title", "Настройки", UIStyleKit.HeadingFont, 66f, PinkText, TextAlignmentOptions.Center));
        title.alignment = TextAlignmentOptions.Center;
        UIStyleKit.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), ToLocal(new Vector2(512f, 77f)), new Vector2(360f, 52f) * FrameScale);
        Picture(frame, "TitleSparkL", Sparkle(), new Vector2(368f, 77f), new Vector2(40f, 40f));
        Picture(frame, "TitleSparkR", Sparkle(), new Vector2(656f, 77f), new Vector2(40f, 40f));

        musicSlider = VolumeRow(frame, "Music", "Громкость музыки", Load("IconSpeaker"), 166f, out musicPercent);
        effectsSlider = VolumeRow(frame, "Effects", "Громкость эффектов", Load("IconMusic"), 214f, out effectsPercent);
        voiceSlider = VolumeRow(frame, "Voice", "Громкость голоса", Load("IconMic"), 262f, out voicePercent);

        Rule(frame, 298f);

        Picture(frame, "Monitor", Load("IconMonitor"), new Vector2(164f, 346f), new Vector2(36f, 36f));
        Caption(frame, "ResolutionCaption", "Разрешение экрана", new Vector2(194f, 346f), new Vector2(250f, 36f));
        resolutionLabel = DropdownField(frame, "Resolution", Load("Dropdown"), new Vector2(658f, 346f), new Vector2(284f, 36f), () => StepResolution(1));

        Picture(frame, "WindowIcon", Load("IconWindow"), new Vector2(164f, 394f), new Vector2(36f, 36f));
        Caption(frame, "WindowCaption", "Оконный режим", new Vector2(194f, 394f), new Vector2(250f, 36f));
        windowLabel = ChoiceRow(frame, "Window", Load("BarWindow"), new Vector2(658f, 394f), new Vector2(284f, 36f), StepWindow);

        PlateButton(frame, "Apply", "Применить", new Vector2(374f, 446f), new Vector2(236f, 52f), Apply);
        PlateButton(frame, "Default", "По умолчанию", new Vector2(650f, 446f), new Vector2(236f, 52f), ResetDefaults);
        CloseButton(frame);
    }

    private Slider VolumeRow(Transform frame, string id, string caption, Sprite icon, float y, out TextMeshProUGUI percent)
    {
        Picture(frame, id + "Icon", icon, new Vector2(164f, y), new Vector2(36f, 36f));
        Caption(frame, id + "Label", caption, new Vector2(194f, y), new Vector2(250f, 36f));
        var slider = MakeSlider(frame, id + "Slider", new Vector2(616f, y), new Vector2(200f, 28f));
        percent = Bold(UIStyleKit.MakeText(frame, id + "Percent", "70%", UiFont, TextSize, PinkText, TextAlignmentOptions.MidlineRight));
        UIStyleKit.Place(percent.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), ToLocal(new Vector2(728f, y)), new Vector2(72f, 36f) * FrameScale);
        slider.onValueChanged.AddListener(_ =>
        {
            RefreshCaptions();
            if (id == "Music") AudioListener.volume = musicSlider.value;
        });
        return slider;
    }

    private void Caption(Transform parent, string name, string text, Vector2 leftCenter, Vector2 size)
    {
        var label = Bold(UIStyleKit.MakeText(parent, name, text, UiFont, TextSize, PinkText, TextAlignmentOptions.MidlineLeft));
        UIStyleKit.Place(label.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), ToLocal(leftCenter), size * FrameScale);
    }

    private void Rule(Transform frame, float y)
    {
        var line = UIStyleKit.Child(frame, "Rule");
        UIStyleKit.Place(line, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), ToLocal(new Vector2(490f, y)), new Vector2(620f, 2f) * FrameScale);
        var image = UIStyleKit.AddImage(line, UIStyleKit.Rounded(1), new Color(1f, 0.62f, 0.78f, 0.9f));
        image.raycastTarget = false;
        Picture(frame, "Spark", Load("Spark"), new Vector2(512f, y), new Vector2(22f, 22f));
    }

    private Slider MakeSlider(Transform parent, string name, Vector2 center, Vector2 size)
    {
        var root = UIStyleKit.Child(parent, name);
        UIStyleKit.Place(root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), ToLocal(center), size * FrameScale);

        var track = UIStyleKit.Child(root, "Track");
        UIStyleKit.Stretch(track, 0f);
        var trackImage = UIStyleKit.AddImage(track, Load("SliderTrack"), Color.white, Image.Type.Sliced);
        trackImage.raycastTarget = false;

        var fillArea = UIStyleKit.Child(root, "FillArea");
        float cap = 16f * FrameScale;
        fillArea.anchorMin = Vector2.zero;
        fillArea.anchorMax = Vector2.one;
        fillArea.offsetMin = new Vector2(cap, size.y * 0.22f * FrameScale);
        fillArea.offsetMax = new Vector2(-cap, -size.y * 0.22f * FrameScale);
        var fill = UIStyleKit.Child(fillArea, "Fill");
        fill.anchorMin = new Vector2(0f, 0f);
        fill.anchorMax = new Vector2(0f, 1f);
        fill.pivot = new Vector2(0f, 0.5f);
        fill.offsetMin = Vector2.zero;
        fill.offsetMax = Vector2.zero;
        var fillImage = UIStyleKit.AddImage(fill, UIStyleKit.Rounded(10), FillPink, Image.Type.Sliced);
        fillImage.raycastTarget = false;

        var handleArea = UIStyleKit.Child(root, "HandleArea");
        UIStyleKit.Stretch(handleArea);
        var handle = UIStyleKit.Child(handleArea, "Handle");
        handle.anchorMin = handle.anchorMax = new Vector2(0f, 0.5f);
        handle.sizeDelta = new Vector2(34f, 34f) * FrameScale;
        var heart = Resources.Load<Sprite>("AfterGlowUI/OptionHeart");
        var handleImage = UIStyleKit.AddImage(handle, heart != null ? heart : Load("SliderHandle"), Color.white);
        handleImage.preserveAspect = true;
        handleImage.raycastTarget = true;

        var hit = root.gameObject.AddComponent<Image>();
        hit.color = new Color(1f, 1f, 1f, 0f);
        hit.raycastTarget = true;

        var slider = root.gameObject.AddComponent<Slider>();
        slider.fillRect = fill;
        slider.handleRect = handle;
        slider.targetGraphic = hit;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = GameSettings.DefaultVolume;
        slider.transition = Selectable.Transition.None;
        var nav = slider.navigation;
        nav.mode = Navigation.Mode.None;
        slider.navigation = nav;
        return slider;
    }

    private TextMeshProUGUI DropdownField(Transform parent, string name, Sprite bar, Vector2 center, Vector2 size, UnityEngine.Events.UnityAction click)
    {
        var root = UIStyleKit.Child(parent, name);
        UIStyleKit.Place(root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), ToLocal(center), size * FrameScale);
        var image = UIStyleKit.AddImage(root, bar, Color.white, Image.Type.Sliced);
        image.raycastTarget = true;
        var button = root.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(click);

        var label = Bold(UIStyleKit.MakeText(root, "Value", "", UiFont, TextSize, PinkText, TextAlignmentOptions.Center));
        UIStyleKit.Stretch(label.rectTransform);
        return label;
    }

    private TextMeshProUGUI ChoiceRow(Transform parent, string name, Sprite bar, Vector2 center, Vector2 size, System.Action<int> step)
    {
        var root = UIStyleKit.Child(parent, name);
        UIStyleKit.Place(root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), ToLocal(center), size * FrameScale);
        var image = UIStyleKit.AddImage(root, bar, Color.white, Image.Type.Sliced);
        image.raycastTarget = true;

        var label = Bold(UIStyleKit.MakeText(root, "Value", "", UiFont, TextSize, PinkText, TextAlignmentOptions.Center));
        UIStyleKit.Stretch(label.rectTransform, 8f);

        Arrow(root, "Prev", true, () => step(-1));
        Arrow(root, "Next", false, () => step(1));
        return label;
    }

    private static void Arrow(Transform parent, string name, bool left, UnityEngine.Events.UnityAction click)
    {
        var rt = UIStyleKit.Child(parent, name);
        rt.anchorMin = new Vector2(left ? 0f : 0.84f, 0f);
        rt.anchorMax = new Vector2(left ? 0.16f : 1f, 1f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        var image = UIStyleKit.AddImage(rt, UIStyleKit.Rounded(4), new Color(1f, 1f, 1f, 0f));
        image.raycastTarget = true;
        var button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(click);
    }

    private static TMP_FontAsset UiFont => TMP_Settings.defaultFontAsset;

    private static TextMeshProUGUI Bold(TextMeshProUGUI text)
    {
        text.fontStyle = FontStyles.Bold;
        return text;
    }

    private void PlateButton(Transform parent, string name, string caption, Vector2 center, Vector2 size, UnityEngine.Events.UnityAction click)
    {
        var rt = UIStyleKit.Child(parent, name);
        UIStyleKit.Place(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), ToLocal(center), size * FrameScale);
        var plate = Resources.Load<Sprite>("AfterGlowUI/OptionPlate");
        var image = UIStyleKit.AddImage(rt, plate, Color.white, Image.Type.Sliced);
        image.raycastTarget = true;
        var button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.86f, 0.92f, 1f);
        colors.pressedColor = new Color(0.85f, 0.55f, 0.7f, 1f);
        colors.selectedColor = Color.white;
        button.colors = colors;
        button.onClick.AddListener(click);

        var label = Bold(UIStyleKit.MakeText(rt, "Label", caption, UiFont, TextSize, PinkText, TextAlignmentOptions.Center));
        UIStyleKit.Stretch(label.rectTransform, 36f);
    }

    private void CloseButton(Transform frame)
    {
        var rt = UIStyleKit.Child(frame, "Close");
        UIStyleKit.Place(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), ToLocal(CloseCenter), new Vector2(84f, 84f) * FrameScale);
        var image = UIStyleKit.AddImage(rt, UIStyleKit.Rounded(8), new Color(1f, 1f, 1f, 0f));
        image.raycastTarget = true;
        var button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(Hide);
    }

    private void Picture(Transform parent, string name, Sprite sprite, Vector2 center, Vector2 size, Color tint = default)
    {
        if (tint.a <= 0f) tint = Color.white;
        var rt = UIStyleKit.Child(parent, name);
        UIStyleKit.Place(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), ToLocal(center), size * FrameScale);
        var image = UIStyleKit.AddImage(rt, sprite, tint);
        image.preserveAspect = true;
        image.raycastTarget = false;
    }

    private static Vector2 ToLocal(Vector2 topLeft)
        => new Vector2(topLeft.x - Native.x * 0.5f, Native.y * 0.5f - topLeft.y) * FrameScale;

    private static Sprite Load(string name) => Resources.Load<Sprite>("AfterGlowUI/Settings/" + name);

    private static Sprite Sparkle()
    {
        var spark = Resources.Load<Sprite>("AfterGlowUI/OptionSparkle");
        return spark != null ? spark : Load("Spark");
    }
}
