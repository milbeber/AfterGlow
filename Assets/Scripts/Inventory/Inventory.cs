using System;
using UnityEngine;

/// Инвентарь на ровно 8 ячеек. Живёт между сценами, как рассудок.
/// День 18: предмет берётся в руку кликом по ячейке и проверяется на зоне.
public class Inventory : MonoBehaviour
{
    public const int Capacity = 8;

    public static Inventory Instance { get; private set; }

    public event Action OnChanged;
    public event Action OnSelectionChanged;

    /// Предмет, который игрок выбрал в ячейке, чтобы приложить к месту в комнате.
    public string SelectedId { get; private set; }

    [SerializeField] private ItemCatalog catalog;

    [Tooltip("Разложить все иконки по ячейкам сразу. Для игры выключено: предмет попадает в инвентарь только когда его находят.")]
    [SerializeField] private bool previewAllItems = false;

    private readonly Item[] slots = new Item[Capacity];

    public ItemCatalog Catalog => catalog;
    public bool PreviewAllItems => previewAllItems;

    public int Count
    {
        get
        {
            int n = 0;
            for (int i = 0; i < Capacity; i++)
                if (slots[i] != null) n++;
            return n;
        }
    }

    public Item Get(int index)
    {
        if (index < 0 || index >= Capacity) return null;
        return slots[index];
    }

    public bool Has(string id)
    {
        if (string.IsNullOrEmpty(id)) return false;
        for (int i = 0; i < Capacity; i++)
            if (slots[i] != null && slots[i].id == id) return true;
        return false;
    }

    public bool TryAdd(Item item)
    {
        if (item == null || string.IsNullOrEmpty(item.id)) return false;
        if (Has(item.id)) return false;

        for (int i = 0; i < Capacity; i++)
        {
            if (slots[i] != null) continue;
            slots[i] = item;
            OnChanged?.Invoke();
            return true;
        }

        Debug.Log("[Inventory] Нет свободных ячеек. Лимит — " + Capacity + ".");
        return false;
    }

    /// Повторный выбор того же предмета отпускает его.
    public void Select(string id)
    {
        if (string.IsNullOrEmpty(id) || !Has(id))
        {
            ClearSelection();
            return;
        }

        SelectedId = SelectedId == id ? null : id;
        OnSelectionChanged?.Invoke();
    }

    public void ClearSelection()
    {
        if (string.IsNullOrEmpty(SelectedId)) return;
        SelectedId = null;
        OnSelectionChanged?.Invoke();
    }

    public bool TryAdd(string id)
    {
        if (catalog == null) return false;
        return TryAdd(catalog.Find(id));
    }

    public void Clear()
    {
        for (int i = 0; i < Capacity; i++) slots[i] = null;
        OnChanged?.Invoke();
    }

    /// Идентификаторы ячеек для будущего сохранения. Пустая ячейка — пустая строка.
    public string[] ToIds()
    {
        var ids = new string[Capacity];
        for (int i = 0; i < Capacity; i++)
            ids[i] = slots[i] != null ? slots[i].id : "";
        return ids;
    }

    public void FromIds(string[] ids)
    {
        for (int i = 0; i < Capacity; i++)
        {
            string id = ids != null && i < ids.Length ? ids[i] : null;
            slots[i] = string.IsNullOrEmpty(id) || catalog == null ? null : catalog.Find(id);
        }
        OnChanged?.Invoke();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        if (transform.parent != null) transform.SetParent(null, true);
        DontDestroyOnLoad(gameObject);

        if (catalog == null)
            catalog = Resources.Load<ItemCatalog>(ItemCatalog.ResourcePath);
    }

    private void Start()
    {
        if (!previewAllItems || Count > 0 || catalog == null || catalog.items == null) return;

        foreach (var item in catalog.items)
            TryAdd(item);

        Debug.Log("[Inventory] Превью дня 17: в ячейках иконки каталога (" + Count + " из " + Capacity + ").");
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
