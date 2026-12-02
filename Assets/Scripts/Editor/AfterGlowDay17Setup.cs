using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// Меню AfterGlow → «День 17: инвентарь».
/// Импортирует плашку и 8 иконок как Sprite, собирает каталог предметов
/// и префаб панели на 8 ячеек. Повторный запуск пересобирает панель.
public static class AfterGlowDay17Setup
{
    private const string ScenePath = "Assets/Scenes/GameplayScene.unity";
    private const string FramePath = "Assets/Prefabs/Resources/AfterGlowUI/InventoryFrame.png";
    private const string ItemsFolder = "Assets/Prefabs/Resources/AfterGlowUI/Items";
    private const string CatalogPath = "Assets/Prefabs/Resources/AfterGlowUI/ItemCatalog.asset";
    private const string PrefabPath = "Assets/Prefabs/Resources/InventoryPanel.prefab";

    [MenuItem("AfterGlow/День 17: инвентарь")]
    public static void Run()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("[AfterGlow] День 17: сначала остановите Play.");
            return;
        }

        var log = new StringBuilder();
        ImportSprites(log);

        var catalog = CreateCatalog(log);
        if (catalog == null)
        {
            Debug.LogError("[AfterGlow] День 17:\n" + log);
            return;
        }

        if (EditorSceneManager.GetActiveScene().path != ScenePath)
        {
            EditorSceneManager.OpenScene(ScenePath);
            log.AppendLine("• Открыта GameplayScene");
        }

        var canvas = FindCanvas();
        if (canvas == null)
        {
            log.AppendLine("✗ На сцене нет Canvas");
            Debug.LogError("[AfterGlow] День 17:\n" + log);
            return;
        }

        foreach (var old in Object.FindObjectsByType<InventoryPanel>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Object.DestroyImmediate(old.gameObject);
        foreach (var old in Object.FindObjectsByType<Inventory>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            Object.DestroyImmediate(old.gameObject);

        var inventoryGo = new GameObject("Inventory");
        var inventory = inventoryGo.AddComponent<Inventory>();
        var invSo = new SerializedObject(inventory);
        invSo.FindProperty("catalog").objectReferenceValue = catalog;
        invSo.FindProperty("previewAllItems").boolValue = false;
        invSo.ApplyModifiedPropertiesWithoutUndo();

        var panelGo = new GameObject("InventoryPanel", typeof(RectTransform));
        panelGo.transform.SetParent(canvas.transform, false);
        var panel = panelGo.AddComponent<InventoryPanel>();
        panel.Build(catalog);

        Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(Directory.GetCurrentDirectory(), PrefabPath)) ?? ".");
        PrefabUtility.SaveAsPrefabAssetAndConnect(panelGo, PrefabPath, InteractionMode.AutomatedAction);

        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());

        log.AppendLine("✓ Каталог из 8 предметов с иконками");
        log.AppendLine("✓ Префаб " + PrefabPath);
        log.AppendLine("✓ Панель на сцене, клавиша I открывает и закрывает");
        Debug.Log("[AfterGlow] День 17:\n" + log);
    }

    private static void ImportSprites(StringBuilder log)
    {
        ForceSprite(FramePath);
        if (AssetDatabase.IsValidFolder(ItemsFolder))
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ItemsFolder }))
                ForceSprite(AssetDatabase.GUIDToAssetPath(guid));
        }
        log.AppendLine("✓ Плашка и иконки импортированы как Sprite");
    }

    private static void ForceSprite(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.spritePixelsPerUnit = 100f;
        importer.SaveAndReimport();
    }

    private static ItemCatalog CreateCatalog(StringBuilder log)
    {
        var catalog = AssetDatabase.LoadAssetAtPath<ItemCatalog>(CatalogPath);
        if (catalog == null)
        {
            catalog = ScriptableObject.CreateInstance<ItemCatalog>();
            AssetDatabase.CreateAsset(catalog, CatalogPath);
        }

        catalog.ApplyDefaults();
        int withIcons = 0;
        if (catalog.items != null)
        {
            foreach (var item in catalog.items)
                if (item != null && item.icon != null) withIcons++;
        }

        EditorUtility.SetDirty(catalog);
        log.AppendLine("✓ ItemCatalog, иконок на месте: " + withIcons + " / " + ItemCatalog.SlotCount);
        if (withIcons != ItemCatalog.SlotCount)
            log.AppendLine("✗ Не у всех предметов подхватилась иконка");
        return catalog;
    }

    private static Canvas FindCanvas()
    {
        var typewriter = Object.FindFirstObjectByType<CustomTypewriter>();
        if (typewriter != null)
        {
            var canvas = typewriter.GetComponentInParent<Canvas>(true);
            if (canvas != null) return canvas.rootCanvas;
        }

        return Object.FindFirstObjectByType<Canvas>();
    }
}
