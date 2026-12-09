using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Yarn.Unity;

/// День 20: сейв текущего узла Yarn, флагов, рассудка и инвентаря.
/// Файл лежит в Saves/логин/ и называется по дате и времени записи.
public class SaveSystem : MonoBehaviour
{
    private const string FilePrefix = "save_";
    private const string SceneName = "GameplayScene";

    private static GameSave pending;
    private static string currentNode;

    private DialogueRunner runner;

    public static string CurrentNode => currentNode;

    private void Awake()
    {
        runner = GetComponent<DialogueRunner>();
        if (runner == null) runner = FindFirstObjectByType<DialogueRunner>();
        if (pending != null && runner != null)
            runner.autoStart = false;
    }

    private void OnEnable()
    {
        if (runner != null)
            runner.onNodeStart.AddListener(RememberNode);
    }

    private void OnDisable()
    {
        if (runner != null)
            runner.onNodeStart.RemoveListener(RememberNode);
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.f5Key.wasPressedThisFrame)
            Save();
    }

    private void Start()
    {
        if (pending != null)
            StartCoroutine(RestorePending());
    }

    private static void RememberNode(string nodeName)
    {
        if (!string.IsNullOrEmpty(nodeName))
            currentNode = nodeName;
    }

    public static bool HasSave()
    {
        string folder = UserFolder();
        if (folder == null || !Directory.Exists(folder)) return false;
        return Directory.GetFiles(folder, FilePrefix + "*.json").Length > 0;
    }

    public static void StartNewGame()
    {
        pending = null;
        currentNode = null;
        if (PlayerStats.Instance != null) PlayerStats.Instance.ResetSanity();
        if (Inventory.Instance != null)
        {
            Inventory.Instance.Clear();
            Inventory.Instance.ClearSelection();
        }

        if (GameManager.Instance != null) GameManager.Instance.SetState(GameState.DIALOGUE);
        SceneManager.LoadScene(SceneName);
    }

    public static bool LoadLatest()
    {
        GameSave save = ReadLatest();
        if (save == null)
        {
            Debug.LogWarning("[Save] Сохранений нет.");
            return false;
        }

        pending = save;
        currentNode = save.node;
        if (GameManager.Instance != null) GameManager.Instance.SetState(GameState.DIALOGUE);
        SceneManager.LoadScene(SceneName);
        Debug.Log("[Save] Загрузка " + save.savedAt + ", узел " + save.node + ".");
        return true;
    }

    public static bool Save()
    {
        string folder = UserFolder();
        if (folder == null)
        {
            Debug.LogWarning("[Save] Нет авторизованного пользователя.");
            return false;
        }

        var runner = FindFirstObjectByType<DialogueRunner>();
        if (runner == null || runner.VariableStorage == null)
        {
            Debug.LogWarning("[Save] Нет диалога, сохранять нечего.");
            return false;
        }

        string node = currentNode;
        if (string.IsNullOrEmpty(node)) node = runner.startNode;

        var data = Capture(runner, node);
        Directory.CreateDirectory(folder);

        string stamp = DateTime.Now.ToString("dd.MM.yyyy_HH-mm-ss");
        string path = Path.Combine(folder, FilePrefix + stamp + ".json");
        if (File.Exists(path))
            path = Path.Combine(folder, FilePrefix + stamp + "_" + DateTime.Now.ToString("fff") + ".json");

        File.WriteAllText(path, JsonUtility.ToJson(data, true));
        Debug.Log("[Save] Записано: " + path);
        return true;
    }

    private IEnumerator RestorePending()
    {
        GameSave save = pending;
        pending = null;
        yield return null;

        if (save == null || runner == null) yield break;

        if (PlayerStats.Instance != null)
            PlayerStats.Instance.SetSanity(save.sanity);

        if (Inventory.Instance != null)
        {
            Inventory.Instance.FromIds(save.inventory);
            Inventory.Instance.ClearSelection();
            if (!string.IsNullOrEmpty(save.selectedItem) && Inventory.Instance.Has(save.selectedItem))
                Inventory.Instance.Select(save.selectedItem);
        }

        ApplyVariables(runner.VariableStorage, save);

        string node = string.IsNullOrEmpty(save.node) ? runner.startNode : save.node;
        if (!NodeExists(runner, node))
        {
            Debug.LogWarning("[Save] Узел «" + node + "» не найден, запускаю " + runner.startNode + ".");
            node = runner.startNode;
        }

        runner.StartDialogue(node);
        Debug.Log("[Save] Продолжение с узла " + node + ", рассудок " + save.sanity + ".");
    }

    private static GameSave Capture(DialogueRunner runner, string node)
    {
        var dump = runner.VariableStorage.GetAllVariables();
        var data = new GameSave
        {
            savedAt = DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss"),
            node = node,
            sanity = PlayerStats.Instance != null ? PlayerStats.Instance.CurrentSanity : 100f,
            inventory = Inventory.Instance != null ? Inventory.Instance.ToIds() : new string[Inventory.Capacity],
            selectedItem = Inventory.Instance != null ? Inventory.Instance.SelectedId : "",
            numbers = PackNumbers(dump.FloatVariables),
            flags = PackFlags(dump.BoolVariables),
            texts = PackTexts(dump.StringVariables)
        };
        return data;
    }

    private static void ApplyVariables(VariableStorageBehaviour storage, GameSave save)
    {
        if (storage == null || save == null) return;

        var numbers = new Dictionary<string, float>();
        var flags = new Dictionary<string, bool>();
        var texts = new Dictionary<string, string>();

        if (save.numbers != null)
            foreach (var item in save.numbers)
                if (IsVariable(item.name)) numbers[item.name] = item.value;
        if (save.flags != null)
            foreach (var item in save.flags)
                if (IsVariable(item.name)) flags[item.name] = item.value;
        if (save.texts != null)
            foreach (var item in save.texts)
                if (IsVariable(item.name)) texts[item.name] = item.text ?? "";

        storage.SetAllVariables(numbers, texts, flags, true);
    }

    private static bool NodeExists(DialogueRunner runner, string node)
    {
        if (runner.YarnProject == null || runner.YarnProject.NodeNames == null) return true;
        foreach (var name in runner.YarnProject.NodeNames)
            if (name == node) return true;
        return false;
    }

    private static GameSave ReadLatest()
    {
        string folder = UserFolder();
        if (folder == null || !Directory.Exists(folder)) return null;

        string[] files = Directory.GetFiles(folder, FilePrefix + "*.json");
        string newest = null;
        DateTime newestTime = DateTime.MinValue;
        foreach (var file in files)
        {
            DateTime time = File.GetLastWriteTimeUtc(file);
            if (newest == null || time > newestTime)
            {
                newest = file;
                newestTime = time;
            }
        }

        if (newest == null) return null;

        try
        {
            return JsonUtility.FromJson<GameSave>(File.ReadAllText(newest));
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Save] Не прочитан файл " + newest + ": " + e.Message);
            return null;
        }
    }

    private static string UserFolder()
    {
        var user = AuthManager.Instance != null ? AuthManager.Instance.CurrentUser : null;
        if (user == null || string.IsNullOrWhiteSpace(user.username)) return null;
        return Path.Combine(Application.persistentDataPath, "Saves", user.username);
    }

    private static bool IsVariable(string name) => !string.IsNullOrEmpty(name) && name.StartsWith("$");

    private static SaveNumber[] PackNumbers(Dictionary<string, float> source)
    {
        if (source == null || source.Count == 0) return new SaveNumber[0];
        var list = new List<SaveNumber>(source.Count);
        foreach (var pair in source)
            if (IsVariable(pair.Key)) list.Add(new SaveNumber { name = pair.Key, value = pair.Value });
        return list.ToArray();
    }

    private static SaveFlag[] PackFlags(Dictionary<string, bool> source)
    {
        if (source == null || source.Count == 0) return new SaveFlag[0];
        var list = new List<SaveFlag>(source.Count);
        foreach (var pair in source)
            if (IsVariable(pair.Key)) list.Add(new SaveFlag { name = pair.Key, value = pair.Value });
        return list.ToArray();
    }

    private static SaveText[] PackTexts(Dictionary<string, string> source)
    {
        if (source == null || source.Count == 0) return new SaveText[0];
        var list = new List<SaveText>(source.Count);
        foreach (var pair in source)
            if (IsVariable(pair.Key)) list.Add(new SaveText { name = pair.Key, text = pair.Value });
        return list.ToArray();
    }
}

[Serializable]
public class GameSave
{
    public string savedAt;
    public string node;
    public float sanity;
    public string[] inventory;
    public string selectedItem;
    public SaveNumber[] numbers;
    public SaveFlag[] flags;
    public SaveText[] texts;
}

[Serializable]
public class SaveNumber
{
    public string name;
    public float value;
}

[Serializable]
public class SaveFlag
{
    public string name;
    public bool value;
}

[Serializable]
public class SaveText
{
    public string name;
    public string text;
}
