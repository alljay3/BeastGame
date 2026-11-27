using System.Collections.Generic;
using UnityEngine;

namespace AnimalArena
{
    /// <summary>
    /// Каталог всех 20 животных (16 базовых + 4 уникальных) — раздел 4 GDD.
    /// Животные заданы кодом, чтобы прототип не зависел от .asset файлов.
    /// </summary>
    public static class AnimalDatabase
    {
        static List<AnimalDefinition> _all;
        static Dictionary<string, AnimalDefinition> _byId;

        public static IReadOnlyList<AnimalDefinition> All
        {
            get
            {
                EnsureBuilt();
                return _all;
            }
        }

        public static AnimalDefinition Get(string id)
        {
            EnsureBuilt();
            AnimalDefinition def;
            return _byId.TryGetValue(id, out def) ? def : null;
        }

        /// <summary>Ассортимент магазина: только 16 базовых животных (уникальные — награда за Арену).</summary>
        public static List<AnimalDefinition> Shop
        {
            get
            {
                EnsureBuilt();
                var list = new List<AnimalDefinition>();
                for (int i = 0; i < _all.Count; i++)
                {
                    if (!_all[i].IsUnique) list.Add(_all[i]);
                }
                return list;
            }
        }

        static void EnsureBuilt()
        {
            if (_all != null) return;
            _all = new List<AnimalDefinition>();
            _byId = new Dictionary<string, AnimalDefinition>();

            // --- Танки ---
            Add("turtle", "Черепаха", AnimalCategory.Tank, false, 220, 170, 22, 7, 38);
            Add("armadillo", "Броненосец", AnimalCategory.Tank, false, 200, 160, 24, 8, 42);
            Add("porcupine", "Дикобраз", AnimalCategory.Tank, false, 180, 150, 26, 9, 45);
            Add("beaver", "Бобр", AnimalCategory.Tank, false, 190, 165, 23, 8, 38);

            // --- Быстрые ---
            Add("panther", "Пантера", AnimalCategory.Fast, false, 150, 130, 30, 30, 65);
            Add("puma", "Пума", AnimalCategory.Fast, false, 145, 125, 28, 32, 62);
            Add("lynx", "Рысь", AnimalCategory.Fast, false, 140, 120, 27, 34, 60);
            Add("cheetah", "Гепард", AnimalCategory.Fast, false, 130, 115, 26, 36, 70);

            // --- Тяжёлые ---
            Add("rhino", "Носорог", AnimalCategory.Heavy, false, 230, 150, 36, 8, 60);
            Add("elephant", "Слон", AnimalCategory.Heavy, false, 250, 160, 38, 6, 55);
            Add("gorilla", "Горилла", AnimalCategory.Heavy, false, 210, 145, 40, 10, 65);
            Add("bear", "Бурый медведь", AnimalCategory.Heavy, false, 240, 155, 42, 9, 68);

            // --- Склизкие ---
            Add("snake", "Змея", AnimalCategory.Slimy, false, 150, 130, 26, 20, 48);
            Add("frog", "Лягушка", AnimalCategory.Slimy, false, 145, 125, 24, 18, 45);
            Add("eel", "Угорь", AnimalCategory.Slimy, false, 140, 120, 25, 22, 50);
            Add("salamander", "Саламандра", AnimalCategory.Slimy, false, 155, 135, 25, 19, 46);

            // --- Уникальные (сильнее базовых, статы выровнены между собой) ---
            Add("ancient_turtle", "Древняя Черепаха", AnimalCategory.Tank, true, 257, 204, 24, 7, 41);
            Add("shadow_cat", "Тень-Кот", AnimalCategory.Fast, true, 143, 125, 24, 28, 56);
            Add("mammoth", "Мамонт", AnimalCategory.Heavy, true, 236, 160, 33, 6, 50);
            Add("kraken", "Кракен", AnimalCategory.Slimy, true, 157, 120, 29, 22, 54);
        }

        static void Add(string id, string name, AnimalCategory category, bool unique,
                        float hp, float stamina, float strength, float agility, float aggression)
        {
            var stats = new AnimalStats(hp, stamina, strength, agility, aggression);
            if (unique) stats = stats.Scaled(GameConfig.UniqueStatMultiplier);

            // Округляем до целых, чтобы статы в UI выглядели аккуратно.
            stats = new AnimalStats(
                Mathf.Round(stats.health),
                Mathf.Round(stats.stamina),
                Mathf.Round(stats.strength),
                Mathf.Round(stats.agility),
                Mathf.Round(stats.aggression));

            var def = new AnimalDefinition
            {
                Id = id,
                Name = name,
                Category = category,
                IsUnique = unique,
                BaseStats = stats,
                Price = AnimalDefinition.ComputePrice(stats, unique)
            };
            _all.Add(def);
            _byId[id] = def;
        }
    }
}
