using TMPro;
using UnityEngine;
using Yarn.Unity;

/// <summary>
/// Интерактивная зона на фоне локации (день 16).
/// Повесьте на пустой GameObject вместе с Collider2D (Box/Polygon),
/// расположенный поверх нужного места на ИИ-фоне.
/// По клику запускает Yarn-узел с текстовым комментарием.
/// На зоне только сердечко. Розовый свет вокруг него бьётся всё время, как сердце.
/// </summary>
[RequireComponent(typeof(Collider2D))]
[DefaultExecutionOrder(50)]
public class InteractiveObject : MonoBehaviour
{
    [Header("Yarn Spinner")]
    [Tooltip("Имя узла (title:) в .yarn файле, например Obj_Window")]
    [SerializeField] private string yarnNode = "Obj_Example";

    [Header("Подсветка")]
    [SerializeField] private SpriteRenderer highlightSprite;
    [SerializeField] private TMP_Text hoverLabel;

    [Header("Отладка")]
    [SerializeField] private bool drawGizmo = false;

    private static readonly Color GlowPink = new Color(0.85f, 0.54f, 0.64f, 1f);
    private static Sprite optionHeart;

    private SpriteRenderer halo;
    private SpriteRenderer heart;
    private bool hovered;
    private float hoverBlend;
    private float presence;
    private float beatPhase;
    private float shownBeat;
    private string dropping;

    public string YarnNode => yarnNode;

    private void Awake()
    {
        beatPhase = (name.GetHashCode() & 1023) / 1023f;
        EnsureVisuals();
    }

    /// <summary>Курсор наведён / ушёл (вызывает InteractionRaycaster).</summary>
    public void SetHover(bool isHovered) => hovered = isHovered;

    private void LateUpdate()
    {
        var col = GetComponent<BoxCollider2D>();
        Vector2 size = col != null ? col.size : Vector2.one;
        if (size.x < 0.05f || size.y < 0.05f) return;

        bool show = InteractionRaycaster.HeartsVisible;
        if (!show) hovered = false;

        float dt = Time.unscaledDeltaTime;
        presence = Mathf.MoveTowards(presence, show ? 1f : 0f, dt * 3.2f);
        hoverBlend = Mathf.MoveTowards(hoverBlend, hovered ? 1f : 0f, dt * 4.5f);

        // Мягкий двойной удар. Свет нарастает и гаснет без резкого скачка.
        beatPhase = (beatPhase + dt * 64f / 60f) % 1f;
        float beat = Heartbeat(beatPhase);
        shownBeat = Mathf.Lerp(shownBeat, beat, 1f - Mathf.Exp(-dt * 5f));
        // С предметом сердечко яркое, после того как вещь забрали — тусклое.
        float life = HoldsItem() ? 1f : 0.38f;
        float heartSize = Mathf.Lerp(0.40f, 0.46f, hoverBlend) * presence * (1f + 0.06f * shownBeat);
        float reach = heartSize * Mathf.Lerp(2.4f, 3.8f, shownBeat) * Mathf.Lerp(1f, 1.2f, hoverBlend);

        Paint(halo, Vector2.one * reach, GlowPink, presence * life * (0.34f + 0.46f * shownBeat));
        Paint(highlightSprite, Vector2.one * heartSize * Mathf.Lerp(1.35f, 1.9f, shownBeat), GlowPink, presence * life * (0.42f + 0.38f * shownBeat));

        if (heart != null)
        {
            float unit = heart.sprite != null ? heart.sprite.bounds.size.x : 1f;
            float s = heartSize / Mathf.Max(0.01f, unit);
            heart.transform.localScale = new Vector3(s, s, 1f);
            var c = Color.Lerp(Color.white, new Color(1f, 0.9f, 0.94f, 1f), shownBeat * 0.35f + hoverBlend * 0.2f);
            c.a = presence * life;
            heart.color = c;
        }
    }

    /// Тук и тихий второй удар. Каждый холм начинается и кончается с нулевой скоростью.
    private static float Heartbeat(float cycle)
        => EasePulse(cycle, 0f, 0.46f) + 0.4f * EasePulse(cycle, 0.5f, 0.32f);

    private static float EasePulse(float cycle, float at, float width)
    {
        float d = cycle - at;
        if (d < 0f) d += 1f;
        if (d > width) return 0f;
        return 0.5f - 0.5f * Mathf.Cos(d / width * Mathf.PI * 2f);
    }

    private static void Paint(SpriteRenderer renderer, Vector2 scale, Color color, float alpha)
    {
        if (renderer == null) return;
        renderer.transform.localScale = new Vector3(Mathf.Max(scale.x, 0.05f), Mathf.Max(scale.y, 0.05f), 1f);
        color.a = alpha;
        renderer.color = color;
    }

    private void EnsureVisuals()
    {
        var glow = GlowSprite();

        if (highlightSprite == null)
        {
            var existing = transform.Find("Highlight");
            if (existing != null) highlightSprite = existing.GetComponent<SpriteRenderer>();
        }
        if (highlightSprite == null)
            highlightSprite = CreateLayer("Highlight", glow, 6);
        else
        {
            highlightSprite.sprite = glow;
            highlightSprite.sortingOrder = 6;
        }

        var haloTransform = transform.Find("Halo");
        halo = haloTransform != null ? haloTransform.GetComponent<SpriteRenderer>() : CreateLayer("Halo", glow, 5);
        halo.sprite = glow;
        halo.sortingOrder = 5;

        var heartSprite = OptionHeartSprite();
        var heartTransform = transform.Find("Heart");
        heart = heartTransform != null ? heartTransform.GetComponent<SpriteRenderer>() : CreateLayer("Heart", heartSprite, 7);
        heart.sprite = heartSprite;
        heart.sortingOrder = 7;
        var hidden = heart.color;
        hidden.a = 0f;
        heart.color = hidden;
        if (highlightSprite != null) highlightSprite.color = hidden;
        if (halo != null) halo.color = hidden;

        if (hoverLabel != null)
            hoverLabel.gameObject.SetActive(false);
        var leftoverLabel = transform.Find("Label");
        if (leftoverLabel != null)
            leftoverLabel.gameObject.SetActive(false);
    }

    private SpriteRenderer CreateLayer(string layerName, Sprite sprite, int order)
    {
        var go = new GameObject(layerName);
        go.transform.SetParent(transform, false);
        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = order;
        return renderer;
    }

    private static Sprite OptionHeartSprite()
    {
        if (optionHeart == null)
            optionHeart = Resources.Load<Sprite>("AfterGlowUI/OptionHeart");
        return optionHeart != null ? optionHeart : UIStyleKit.Heart();
    }

    private static Sprite glowSprite;

    /// Мягкое пятно: в центре плотнее, к краю гаснет по гауссиане — свет, а не прямоугольник.
    private static Sprite GlowSprite()
    {
        if (glowSprite != null) return glowSprite;

        const int n = 128;
        var px = new Color32[n * n];
        const float sigma = 0.38f;
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f;
                float dy = (y + 0.5f) / n * 2f - 1f;
                float r2 = dx * dx + dy * dy;
                float a = r2 >= 1f ? 0f : Mathf.Exp(-r2 / (2f * sigma * sigma));
                px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255f));
            }
        }

        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        tex.SetPixels32(px);
        tex.Apply();
        glowSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
        return glowSprite;
    }

    /// <summary>Клик по зоне: запускаем комментарий через Yarn Spinner.</summary>
    public void Interact(DialogueRunner runner)
    {
        if (runner == null)
        {
            Debug.LogError($"[InteractiveObject] DialogueRunner не назначен ({name}).", this);
            return;
        }
        if (string.IsNullOrWhiteSpace(yarnNode))
        {
            Debug.LogWarning($"[InteractiveObject] Не указан узел Yarn ({name}).", this);
            return;
        }

        var held = Inventory.Instance != null ? Inventory.Instance.SelectedId : null;
        if (!string.IsNullOrEmpty(held))
        {
            bool fits = Fits(name, held, out var useNode);
            Debug.Log(fits
                ? $"[Inventory] '{held}' подходит к '{name}'."
                : "[Inventory] Это здесь не поможет.");
            if (fits) Inventory.Instance.ClearSelection();
            runner.StartDialogue(useNode);
            return;
        }

        DropItem();
        Debug.Log($"[InteractiveObject] Клик по '{name}' -> узел '{yarnNode}'");
        runner.StartDialogue(yarnNode);
    }

    /// В сердечке ещё есть вещь: она выпадает, и только потом попадает в инвентарь.
    private bool HoldsItem()
    {
        if (Inventory.Instance == null) return true;
        if (!string.IsNullOrEmpty(dropping)) return true;
        return !string.IsNullOrEmpty(NextItemId());
    }

    /// Ключ от клубного кабинета подходит только к двери. Остальное здесь не помогает.
    private static bool Fits(string zone, string itemId, out string yarnNode)
    {
        if (zone == "Zone_Door" && itemId == "heart_key")
        {
            yarnNode = "UseKeyOnDoor";
            return true;
        }

        yarnNode = "ItemNoHelp";
        return false;
    }

    /// По клику на сердечко вещь вылетает из него и после падения оказывается в инвентаре.
    private void DropItem()
    {
        if (!string.IsNullOrEmpty(dropping)) return;
        string id = NextItemId();
        if (string.IsNullOrEmpty(id) || Inventory.Instance == null) return;

        dropping = id;
        var origin = heart != null ? heart.transform.position : transform.position;
        ItemDrop.Play(origin, id, () =>
        {
            if (Inventory.Instance != null) Inventory.Instance.TryAdd(id);
            if (dropping == id) dropping = null;
        });
    }

    private string NextItemId()
    {
        string[] ids;
        switch (name)
        {
            case "Zone_Wall": ids = new[] { "bunny_box", "mourning_bow" }; break;
            case "Zone_Door": ids = new[] { "heart_key", "music_player" }; break;
            case "Zone_Lamp": ids = new[] { "glow_phial" }; break;
            case "Zone_DarkHall": ids = new[] { "id_badge", "warning_vial" }; break;
            case "Zone_Continue": ids = new[] { "butterfly_diary" }; break;
            default: return null;
        }

        var inv = Inventory.Instance;
        if (inv == null) return null;
        foreach (var id in ids)
        {
            if (id == dropping) continue;
            if (!inv.Has(id)) return id;
        }
        return null;
    }

    private void OnDrawGizmos()
    {
        if (!drawGizmo) return;
        var col = GetComponent<Collider2D>();
        if (col == null) return;
        Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.6f);
        Gizmos.DrawWireCube(col.bounds.center, col.bounds.size);
    }
}
