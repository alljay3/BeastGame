using System.Collections.Generic;

namespace AnimalArena
{
    public class ArenaBattle
    {
        public int Count;
        public int Level;

        public ArenaBattle(int count, int level)
        {
            Count = count;
            Level = level;
        }

        public string Label { get { return Loc.F("arena.battle_label", Count, Level); } }
    }

    public class ArenaLevel
    {
        public int Index;
        public List<ArenaBattle> Battles = new List<ArenaBattle>();
        /// <summary>Множитель статов врагов на поздних уровнях (1 = обычные).</summary>
        public float EnemyStatMultiplier = 1f;
        /// <summary>Основной статус врагов этого уровня.</summary>
        public AnimalTier EnemyTier = AnimalTier.Normal;
        /// <summary>Статус «следующей волны»: часть врагов уже выше статусом (плавный переход).</summary>
        public AnimalTier NextEnemyTier = AnimalTier.Normal;
        /// <summary>Доля врагов следующего статуса (0…1).</summary>
        public float NextTierShare;
        /// <summary>Ослабление уникальных гостей (иначе босс 5-го статуса непроходим).</summary>
        public float UniqueGuestMultiplier = 0.5f;

        public string Summary
        {
            get
            {
                string battles = Loc.Plural(Battles.Count, "arena.battle_one", "arena.battle_few", "arena.battle_many");
                string list = "";
                for (int i = 0; i < Battles.Count; i++)
                {
                    if (i > 0) list += ", ";
                    list += Battles[i].Label;
                }
                return Loc.F("arena.summary", Battles.Count, battles, list);
            }
        }
    }

    /// <summary>
    /// 15 уровней Арены. Статус врагов идёт на 1–2 уровня позже витрины магазина:
    /// 1–6 обычные, 7–11 серебряные, 12–14 золотые, 15 алмазные.
    /// Игрок успевает докупить новый статус и почувствовать преимущество.
    /// Уникальные боссы — на 5, 10 и 15 уровнях.
    /// </summary>
    public static class ArenaDatabase
    {
        static List<ArenaLevel> _levels;

        public static IReadOnlyList<ArenaLevel> Levels
        {
            get
            {
                if (_levels == null) Build();
                return _levels;
            }
        }

        static void Build()
        {
            _levels = new List<ArenaLevel>();

            // 1–4: обычные. Игрок учится собирать отряд и копить на Стойло.
            Add(1.00f, 0.00f, new ArenaBattle(1, 1));
            Add(1.00f, 0.00f, new ArenaBattle(2, 1), new ArenaBattle(2, 1));
            Add(1.00f, 0.10f, new ArenaBattle(2, 2), new ArenaBattle(2, 2));
            Add(1.00f, 0.10f, new ArenaBattle(3, 2), new ArenaBattle(2, 2));

            // 5–6: враги всё ещё обычные (на 5-м — уникальный босс) — у игрока есть
            // два уровня, чтобы спокойно докупить серебро к 7-му.
            Add(1.02f, 0.00f, new ArenaBattle(3, 3), new ArenaBattle(3, 3));
            Add(1.02f, 0.40f, new ArenaBattle(4, 4), new ArenaBattle(4, 4), new ArenaBattle(4, 4), new ArenaBattle(3, 4));

            // 7–11: серебряные. С 10-го игрок начинает докупать золотых.
            Add(1.02f, 0.00f, new ArenaBattle(4, 4), new ArenaBattle(4, 5), new ArenaBattle(4, 5), new ArenaBattle(4, 5));
            Add(1.03f, 0.00f, new ArenaBattle(5, 5), new ArenaBattle(4, 5), new ArenaBattle(4, 5), new ArenaBattle(4, 6));
            Add(1.03f, 0.00f, new ArenaBattle(5, 6), new ArenaBattle(5, 6), new ArenaBattle(4, 6), new ArenaBattle(4, 6));
            Add(1.04f, 0.15f, new ArenaBattle(5, 6), new ArenaBattle(5, 7), new ArenaBattle(4, 7), new ArenaBattle(4, 7));
            Add(1.04f, 0.40f, new ArenaBattle(5, 7), new ArenaBattle(5, 7), new ArenaBattle(5, 8), new ArenaBattle(4, 8));

            // 12–14: золотые. Алмазы появляются последними — к 14–15 уровням.
            Add(1.05f, 0.00f, new ArenaBattle(5, 8), new ArenaBattle(5, 8), new ArenaBattle(5, 8), new ArenaBattle(5, 9));
            Add(1.05f, 0.20f, new ArenaBattle(5, 9), new ArenaBattle(5, 9), new ArenaBattle(4, 9), new ArenaBattle(4, 10));
            Add(1.06f, 0.20f, new ArenaBattle(5, 10), new ArenaBattle(5, 10), new ArenaBattle(4, 10));

            // 15: финал — алмазные + Кракен.
            Add(1.05f, 0.00f, new ArenaBattle(4, 10), new ArenaBattle(4, 10), new ArenaBattle(3, 10));
        }

        static void Add(float enemyStatMultiplier, float nextTierShare, params ArenaBattle[] battles)
        {
            int index = _levels.Count;
            AnimalTier tier = EnemyTierForLevel(index);
            AnimalTier next = tier;
            if (nextTierShare > 0f && tier < AnimalTier.Diamond)
                next = (AnimalTier)((int)tier + 1);

            var level = new ArenaLevel
            {
                Index = index,
                EnemyStatMultiplier = enemyStatMultiplier,
                EnemyTier = tier,
                NextEnemyTier = next,
                NextTierShare = nextTierShare,
                UniqueGuestMultiplier = UniqueGuestMultiplier(index)
            };
            level.Battles.AddRange(battles);
            _levels.Add(level);
        }

        /// <summary>
        /// Статус врагов отстаёт от «витрины» на 1–2 уровня: игрок успевает докупить
        /// новый статус и почувствовать преимущество, прежде чем враги догонят.
        /// </summary>
        static AnimalTier EnemyTierForLevel(int index)
        {
            if (index < 6) return AnimalTier.Normal;   // 1–6
            if (index < 11) return AnimalTier.Silver;  // 7–11
            if (index < 14) return AnimalTier.Gold;    // 12–14
            return AnimalTier.Diamond;                 // 15
        }

        static float UniqueGuestMultiplier(int index)
        {
            switch (index)
            {
                case 4: return 0.22f;  // 5 уровень: Тень-Кот
                case 9: return 0.35f;  // 10 уровень: Древняя Черепаха + Мамонт
                case 14: return 0.40f; // 15 уровень: Кракен
                default: return 0.30f;
            }
        }
    }
}
