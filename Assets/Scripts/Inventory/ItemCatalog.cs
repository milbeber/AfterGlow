using UnityEngine;

/// Восемь ключевых предметов и их иконки.
/// Ассет создаёт меню AfterGlow → «День 17: инвентарь».
[CreateAssetMenu(fileName = "ItemCatalog", menuName = "AfterGlow/Каталог предметов")]
public class ItemCatalog : ScriptableObject
{
    public const int SlotCount = 8;
    public const string ResourcePath = "AfterGlowUI/ItemCatalog";

    public Item[] items = new Item[SlotCount];

    public Item Find(string id)
    {
        if (string.IsNullOrEmpty(id) || items == null) return null;
        foreach (var item in items)
            if (item != null && item.id == id) return item;
        return null;
    }

    /// Подставляет имена и иконки из Assets/Prefabs/Resources/AfterGlowUI/Items.
    public void ApplyDefaults()
    {
        items = new Item[SlotCount];
        for (int i = 0; i < Definitions.Length && i < SlotCount; i++)
        {
            var d = Definitions[i];
            items[i] = new Item
            {
                id = d.Id,
                displayName = d.Name,
                description = d.Description,
                icon = Resources.Load<Sprite>("AfterGlowUI/Items/" + d.Id)
            };
        }
    }

    public readonly struct Definition
    {
        public readonly string Id;
        public readonly string Name;
        public readonly string Description;

        public Definition(string id, string name, string description)
        {
            Id = id;
            Name = name;
            Description = description;
        }
    }

    public static readonly Definition[] Definitions =
    {
        new Definition("bunny_box", "Бенто Минори", "Коробочка Минори. Лента ещё тёплая."),
        new Definition("mourning_bow", "Заколочка Лины", "Заколка Лины. На шёлке чужой волос."),
        new Definition("heart_key", "Ключ от Клубного кабинета", "Ключ от клубного кабинета."),
        new Definition("music_player", "Плеер с милой мелодией", "В наушниках тихая мелодия."),
        new Definition("id_badge", "Электронный пропуск Юми", "Пропуск Юми. Фото смотрит в сторону."),
        new Definition("butterfly_diary", "Дневник экспериментов", "Чужие записи. Чернила не высохли."),
        new Definition("warning_vial", "Предохранитель для генератора", "Без него генератор молчит."),
        new Definition("glow_phial", "Стеклянная ампула с флуоресцентным гелем", "Гель светится сам по себе."),
    };
}
