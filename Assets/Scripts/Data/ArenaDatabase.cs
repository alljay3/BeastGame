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

    /// <summary>10 уровней Арены (раздел 8 GDD). Противоречия сглажены, см. GDD.</summary>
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

            // 1–3: разминка. Игрок должен проходить эти уровни с 1–2 попыток.
            Add(new ArenaBattle(1, 1));
            Add(new ArenaBattle(2, 1));
            Add(new ArenaBattle(2, 1), new ArenaBattle(2, 2));

            // 4: первая стена. Здесь уже нужен полный отряд и опыт из Подполья.
            Add(1.00f, new ArenaBattle(3, 2), new ArenaBattle(3, 2), new ArenaBattle(2, 2));

            // 5: ещё умеренно, но уже 3 боя (на 5, 10 и 15 — уникальные гости).
            Add(1.00f, new ArenaBattle(4, 3), new ArenaBattle(3, 3), new ArenaBattle(3, 3));

            // 6–15: сложность растёт ускоряющеся. Серии удлиняются до 4 боёв,
            // множитель статов врагов — с 1.01 до 1.05, плюс уникальные гости.
            Add(1.01f, new ArenaBattle(4, 3), new ArenaBattle(4, 4), new ArenaBattle(3, 4));
            Add(1.02f, new ArenaBattle(4, 4), new ArenaBattle(4, 4), new ArenaBattle(3, 5), new ArenaBattle(3, 5));
            Add(1.03f, new ArenaBattle(4, 5), new ArenaBattle(4, 5), new ArenaBattle(3, 6), new ArenaBattle(3, 6));
            Add(1.03f, new ArenaBattle(4, 5), new ArenaBattle(4, 6), new ArenaBattle(4, 6), new ArenaBattle(4, 6));
            Add(1.04f, new ArenaBattle(4, 6), new ArenaBattle(4, 6), new ArenaBattle(4, 7));

            Add(1.04f, new ArenaBattle(4, 7), new ArenaBattle(4, 7), new ArenaBattle(4, 8));
            Add(1.05f, new ArenaBattle(4, 8), new ArenaBattle(4, 8), new ArenaBattle(4, 9), new ArenaBattle(4, 9));
            Add(1.05f, new ArenaBattle(4, 9), new ArenaBattle(4, 9), new ArenaBattle(4, 10), new ArenaBattle(4, 10));
            Add(1.05f, new ArenaBattle(4, 10), new ArenaBattle(4, 10), new ArenaBattle(4, 10), new ArenaBattle(4, 10));
            Add(1.05f, new ArenaBattle(4, 10), new ArenaBattle(4, 10), new ArenaBattle(4, 10), new ArenaBattle(4, 10));
        }

        static void Add(params ArenaBattle[] battles)
        {
            Add(1f, battles);
        }

        static void Add(float enemyStatMultiplier, params ArenaBattle[] battles)
        {
            var level = new ArenaLevel
            {
                Index = _levels.Count,
                EnemyStatMultiplier = enemyStatMultiplier
            };
            level.Battles.AddRange(battles);
            _levels.Add(level);
        }
    }
}
