using System;
using UnityEngine;

/// Ключевой предмет инвентаря (день 17).
/// В сохранение позже пишется только id — иконка и тексты живут в каталоге.
[Serializable]
public class Item
{
    public string id;
    public string displayName;
    [TextArea(2, 4)] public string description;
    public Sprite icon;
}
