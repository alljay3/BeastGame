using System.Collections.Generic;
using UnityEngine;

namespace AnimalArena
{
    /// <summary>
    /// Каталог всех 20 животных (16 базовых + 4 уникальных) — раздел 4 GDD.
    /// Базовые животные разбиты на 4 статуса: обычный, серебряный, золотой, алмазный.
    /// В каждой категории ровно один зверь на статус, поэтому в магазине
    /// строка = статус (цена), столбец = категория.
    /// </summary>
    public static class AnimalDatabase
    {
        static List<AnimalDefinition> _all;
        static Dictionary<string, AnimalDefinition> _byId;

        // Профили категорий на обычном статусе. Остальные статусы получаются
        // умножением всех статов на TierStatMultiplier — так разница в силе
        // всегда ровно та, что заявлена в цене.
        const float TankHp = 210f, TankStamina = 165f, TankStrength = 25f, TankAgility = 8f, TankAggression = 40f;
        const float FastHp = 160f, FastStamina = 135f, FastStrength = 30f, FastAgility = 34f, FastAggression = 62f;
        const float HeavyHp = 235f, HeavyStamina = 155f, HeavyStrength = 39f, HeavyAgility = 8f, HeavyAggression = 62f;
        const float SlimyHp = 176f, SlimyStamina = 140f, SlimyStrength = 30f, SlimyAgility = 24f, SlimyAggression = 52f;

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

        /// <summary>4 базовых животного одного статуса (по одному на категорию).</summary>
        public static List<AnimalDefinition> ShopByTier(AnimalTier tier)
        {
            EnsureBuilt();
            var list = new List<AnimalDefinition>();
            for (int i = 0; i < _all.Count; i++)
            {
                if (!_all[i].IsUnique && _all[i].Tier == tier) list.Add(_all[i]);
            }
            return list;
        }

        /// <summary>Базовое животное нужной категории и статуса (для магазина и симулятора).</summary>
        public static AnimalDefinition Get(AnimalCategory category, AnimalTier tier)
        {
            EnsureBuilt();
            for (int i = 0; i < _all.Count; i++)
            {
                var def = _all[i];
                if (!def.IsUnique && def.Category == category && def.Tier == tier) return def;
            }
            return null;
        }

        static void EnsureBuilt()
        {
            if (_all != null) return;
            _all = new List<AnimalDefinition>();
            _byId = new Dictionary<string, AnimalDefinition>();

            // Строки — статусы, столбцы — категории. Порядок совпадает с сеткой магазина 4×4.
            AddBase("turtle", "Черепаха", AnimalCategory.Tank, AnimalTier.Normal);
            AddBase("cheetah", "Гепард", AnimalCategory.Fast, AnimalTier.Normal);
            AddBase("gorilla", "Горилла", AnimalCategory.Heavy, AnimalTier.Normal);
            AddBase("frog", "Лягушка", AnimalCategory.Slimy, AnimalTier.Normal);

            AddBase("beaver", "Бобр", AnimalCategory.Tank, AnimalTier.Silver);
            AddBase("lynx", "Рысь", AnimalCategory.Fast, AnimalTier.Silver);
            AddBase("rhino", "Носорог", AnimalCategory.Heavy, AnimalTier.Silver);
            AddBase("salamander", "Саламандра", AnimalCategory.Slimy, AnimalTier.Silver);

            AddBase("armadillo", "Броненосец", AnimalCategory.Tank, AnimalTier.Gold);
            AddBase("puma", "Пума", AnimalCategory.Fast, AnimalTier.Gold);
            AddBase("elephant", "Слон", AnimalCategory.Heavy, AnimalTier.Gold);
            AddBase("eel", "Угорь", AnimalCategory.Slimy, AnimalTier.Gold);

            AddBase("porcupine", "Дикобраз", AnimalCategory.Tank, AnimalTier.Diamond);
            AddBase("panther", "Пантера", AnimalCategory.Fast, AnimalTier.Diamond);
            AddBase("bear", "Бурый медведь", AnimalCategory.Heavy, AnimalTier.Diamond);
            AddBase("snake", "Змея", AnimalCategory.Slimy, AnimalTier.Diamond);

            // Уникальные: на 44% сильнее алмазных, свои способности.
            AddBase("shadow_cat", "Тень-Кот", AnimalCategory.Fast, AnimalTier.Unique);
            AddBase("ancient_turtle", "Древняя Черепаха", AnimalCategory.Tank, AnimalTier.Unique);
            AddBase("mammoth", "Мамонт", AnimalCategory.Heavy, AnimalTier.Unique);
            AddBase("kraken", "Кракен", AnimalCategory.Slimy, AnimalTier.Unique);
        }

        static void AddBase(string id, string name, AnimalCategory category, AnimalTier tier)
        {
            float m = GameConfig.TierStatMultiplier(tier);
            AnimalStats profile = CategoryProfile(category);
            var stats = new AnimalStats(
                profile.health * m,
                profile.stamina * m,
                profile.strength * m,
                profile.agility * m,
                profile.aggression * m);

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
                Tier = tier,
                IsUnique = tier == AnimalTier.Unique,
                BaseStats = stats,
                Price = GameConfig.TierPrice(tier)
            };
            _all.Add(def);
            _byId[id] = def;
        }

        static AnimalStats CategoryProfile(AnimalCategory category)
        {
            switch (category)
            {
                case AnimalCategory.Tank:
                    return new AnimalStats(TankHp, TankStamina, TankStrength, TankAgility, TankAggression);
                case AnimalCategory.Fast:
                    return new AnimalStats(FastHp, FastStamina, FastStrength, FastAgility, FastAggression);
                case AnimalCategory.Heavy:
                    return new AnimalStats(HeavyHp, HeavyStamina, HeavyStrength, HeavyAgility, HeavyAggression);
                default:
                    return new AnimalStats(SlimyHp, SlimyStamina, SlimyStrength, SlimyAgility, SlimyAggression);
            }
        }
    }
}
