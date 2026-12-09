using System;
using UnityEngine;
using Yarn.Unity;

/// День 18: наличие предметов видно в Yarn, а клик выбранным предметом ставит квестовый флаг.
/// Вешается на объект с DialogueRunner.
///
///   <<if has_item("heart_key")>>
///   <<if $has_heart_key>>
///   <<if item_count() >= 1>>
public class InventoryYarnBridge : MonoBehaviour
{
    private static readonly string[] ItemIds =
    {
        "bunny_box", "mourning_bow", "heart_key", "music_player",
        "id_badge", "butterfly_diary", "warning_vial", "glow_phial"
    };

    [SerializeField] private DialogueRunner dialogueRunner;

    private VariableStorageBehaviour storage;

    private void Awake()
    {
        if (dialogueRunner == null) dialogueRunner = GetComponent<DialogueRunner>();
        if (dialogueRunner == null) dialogueRunner = FindFirstObjectByType<DialogueRunner>();
    }

    private void Start()
    {
        if (dialogueRunner == null || Inventory.Instance == null)
        {
            Debug.LogWarning("[InventoryYarnBridge] Нет DialogueRunner или Inventory.");
            enabled = false;
            return;
        }

        storage = dialogueRunner.VariableStorage;
        Inventory.Instance.OnChanged += Sync;
        Sync();
    }

    private void OnDestroy()
    {
        if (Inventory.Instance != null)
            Inventory.Instance.OnChanged -= Sync;
    }

    private void Sync()
    {
        var inv = Inventory.Instance;
        if (storage == null || inv == null) return;

        foreach (var id in ItemIds)
        {
            bool has = inv.Has(id);
            string flag = "$has_" + id;
            try
            {
                if (storage.TryGetValue<bool>(flag, out var current) && current == has) continue;
                storage.SetValue(flag, has);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[InventoryYarnBridge] Не записан флаг " + flag + ": " + e.Message);
            }
        }
    }

    [YarnFunction("has_item")]
    public static bool HasItem(string id)
        => Inventory.Instance != null && Inventory.Instance.Has(id);

    [YarnFunction("item_count")]
    public static float ItemCount()
        => Inventory.Instance != null ? Inventory.Instance.Count : 0f;
}
