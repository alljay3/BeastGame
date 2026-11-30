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

        public string Label { get { return Count + " уровней " + Level; } }
    }

    public class ArenaLevel
    {
        public int Index; // 0..9
        public List<ArenaBattle> Battles = new List<ArenaBattle>();

        public string Summary
        {
            get
            {
                string s = Battles.Count + " " + Plural(Battles.Count, "бой", "боя", "боёв") + ": ";
                for (int i = 0; i < Battles.Count; i++)
                {
                    if (i > 0) s += ", ";
                    s += Battles[i].Label;
                }
                return s + ".";
            }
        }

        static string Plural(int n, string one, string few, string many)
        {
            int mod10 = n % 10;
            int mod100 = n % 100;
            if (mod10 == 1 && mod100 != 11) return one;
            if (mod10 >= 2 && mod10 <= 4 && (mod100 < 12 || mod100 > 14)) return few;
            return many;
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
            Add(new ArenaBattle(1, 1));
            Add(new ArenaBattle(2, 1));
            Add(new ArenaBattle(2, 1), new ArenaBattle(2, 1));
            Add(new ArenaBattle(2, 2), new ArenaBattle(2, 1), new ArenaBattle(1, 1));
            Add(new ArenaBattle(3, 3), new ArenaBattle(3, 2), new ArenaBattle(3, 2));
            Add(new ArenaBattle(5, 3));
            Add(new ArenaBattle(4, 3), new ArenaBattle(3, 3), new ArenaBattle(3, 3));
            Add(new ArenaBattle(3, 4), new ArenaBattle(3, 3));
            Add(new ArenaBattle(5, 4), new ArenaBattle(3, 4));
            Add(new ArenaBattle(5, 5));
            Add(new ArenaBattle(4, 6), new ArenaBattle(4, 5));
            Add(new ArenaBattle(5, 6), new ArenaBattle(4, 7), new ArenaBattle(4, 6));
            Add(new ArenaBattle(5, 8), new ArenaBattle(4, 8), new ArenaBattle(3, 9));
            Add(new ArenaBattle(5, 9), new ArenaBattle(4, 9));
            Add(new ArenaBattle(5, 10));
        }

        static void Add(params ArenaBattle[] battles)
        {
            var level = new ArenaLevel { Index = _levels.Count };
            level.Battles.AddRange(battles);
            _levels.Add(level);
        }
    }
}
