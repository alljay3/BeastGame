using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace AnimalArena
{
    public class RewardInfo
    {
        public int Xp;
        public int Gold;
        public float XpMultiplier = 1f;
        public readonly List<string> LevelUps = new List<string>();
    }

    /// <summary>
    /// Общая математика боя: награды, генерация противников, настройки Подполья.
    /// Используется и игрой (GameRoot), и автотестами/симулятором баланса,
    /// чтобы цифры в отчётах совпадали с реальной игрой.
    /// </summary>
    public static class BattleMath
    {
        public static float TotalXp(List<AnimalInstance> enemies, float multiplier)
        {
            int sumLevels = 0;
            for (int i = 0; i < enemies.Count; i++) sumLevels += enemies[i].Level;
            return GameConfig.XpRewardBase * sumLevels * multiplier;
        }

        public static int GoldFor(float xp)
        {
            return Mathf.RoundToInt(xp * GameConfig.GoldFromXpFactor);
        }

        /// <summary>Начисляет золото в профиль и опыт участникам. Возвращает сводку для попапа.</summary>
        public static RewardInfo Award(PlayerProfile profile, List<AnimalInstance> participants,
                                       List<AnimalInstance> enemies, float multiplier, float xpBoost = 1f)
        {
            // Бонус Школы применяется к итоговому опыту после всех множителей режима.
            float baseXp = TotalXp(enemies, multiplier) * (1f + profile.XpBonus);
            float boost = Mathf.Max(1f, xpBoost);
            float totalXp = baseXp * boost;
            int gold = GoldFor(baseXp);

            profile.Gold += gold;

            var info = new RewardInfo { Xp = Mathf.RoundToInt(totalXp), Gold = gold, XpMultiplier = boost };
            float perAnimal = totalXp / Mathf.Max(1, participants.Count);
            for (int i = 0; i < participants.Count; i++)
            {
                int levels = participants[i].AddXp(perAnimal);
                if (levels > 0) info.LevelUps.Add(Loc.F("reward.levelup", participants[i].Def.Name, participants[i].Level));
            }
            return info;
        }

        /// <summary>Уникальные гости в составе Арены (уровни 5, 10, 15).</summary>
        public static string[] ArenaGuestUniques(int arenaLevelIndex)
        {
            switch (arenaLevelIndex)
            {
                case 4: return new[] { "shadow_cat" };
                case 9: return new[] { "ancient_turtle", "mammoth" };
                case 14: return new[] { "kraken" };
                default: return new string[0];
            }
        }

        public static bool IsUniqueArenaLevel(int arenaLevelIndex)
        {
            return ArenaGuestUniques(arenaLevelIndex).Length > 0;
        }

        /// <summary>Уровень врагов: не ниже табличного, но подтягивается к средней команде.</summary>
        public static int ArenaEffectiveLevel(int tableLevel, float teamAverageLevel)
        {
            int catchUp = GameConfig.ArenaEnemyLevelCatchUp;
            if (catchUp <= 0) return Mathf.Clamp(tableLevel, 1, GameConfig.MaxAnimalLevel);

            int target = Mathf.RoundToInt(teamAverageLevel) - catchUp;
            return Mathf.Clamp(Mathf.Max(tableLevel, target), 1, GameConfig.MaxAnimalLevel);
        }

        /// <summary>
        /// Первые три уровня Арены — обучающие: слабый предсказуемый состав,
        /// чтобы новичок проходил их с 1–2 попыток, а не ловил случайного танка.
        /// </summary>
        static readonly string[] EarlyArenaPool = { "frog", "snake" };

        /// <summary>Состав Арены: случайные животные + уникальные гости на своих уровнях.</summary>
        public static List<AnimalInstance> CreateArenaEnemies(int arenaLevelIndex, int count, int tableLevel,
                                                              float teamAverageLevel)
        {
            int level = ArenaEffectiveLevel(tableLevel, teamAverageLevel);
            float statMultiplier = 1f;
            var levels = ArenaDatabase.Levels;
            if (arenaLevelIndex >= 0 && arenaLevelIndex < levels.Count)
            {
                statMultiplier = levels[arenaLevelIndex].EnemyStatMultiplier;
            }

            List<AnimalInstance> list;
            if (arenaLevelIndex >= 0 && arenaLevelIndex <= 2)
            {
                // Первые бои — учебные: слабый состав и ослабленные статы.
                statMultiplier *= GameConfig.EarlyArenaEnemyMultiplier;
                list = new List<AnimalInstance>();
                for (int i = 0; i < count; i++)
                {
                    var def = AnimalDatabase.Get(EarlyArenaPool[(arenaLevelIndex + i) % EarlyArenaPool.Length]);
                    list.Add(AnimalInstance.CreateEnemy(def, level, statMultiplier));
                }
            }
            else
            {
                list = CreateRandomEnemies(count, level, statMultiplier);
            }

            var guests = ArenaGuestUniques(arenaLevelIndex);
            for (int i = 0; i < guests.Length && i < list.Count; i++)
            {
                var def = AnimalDatabase.Get(guests[i]);
                if (def != null) list[i] = AnimalInstance.CreateEnemy(def, level, statMultiplier);
            }
            return list;
        }

        /// <summary>
        /// Случайный состав противника из 16 базовых животных (могут повторяться).
        /// Уникальные не попадают в случайные отряды: они появляются только как гости Арены,
        /// иначе случайный Тень-Кот на 2 уровне ломает раннюю сложность.
        /// </summary>
        public static List<AnimalInstance> CreateRandomEnemies(int count, int level, float statMultiplier = 1f)
        {
            var pool = AnimalDatabase.Shop;
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                var tmp = pool[i];
                pool[i] = pool[j];
                pool[j] = tmp;
            }

            var result = new List<AnimalInstance>();
            for (int i = 0; i < count; i++)
            {
                result.Add(AnimalInstance.CreateEnemy(pool[i % pool.Count], level, statMultiplier));
            }
            return result;
        }

        /// <summary>Сложность Подполья считается от размера и среднего уровня команды.</summary>
        public static void GetUndergroundSetup(PlayerProfile profile, int difficulty,
                                               out int count, out int level, out float multiplier, out string name)
        {
            int teamCount = Mathf.Max(1, profile.TeamCount);
            int averageLevel = Mathf.Clamp(Mathf.RoundToInt(profile.TeamAverageLevel), 1, GameConfig.MaxAnimalLevel);

            switch (difficulty)
            {
                case 0:
                    count = Mathf.Max(1, teamCount - 1);
                    level = Mathf.Max(1, averageLevel - 1);
                    multiplier = 0.8f;
                    name = Loc.T("underground.diff_easy");
                    break;
                case 2:
                    count = Mathf.Min(6, teamCount + 1);
                    level = Mathf.Min(GameConfig.MaxAnimalLevel, averageLevel + 1);
                    multiplier = 1.3f;
                    name = Loc.T("underground.diff_hard");
                    break;
                default:
                    count = teamCount;
                    level = averageLevel;
                    multiplier = 1.0f;
                    name = Loc.T("underground.diff_normal");
                    break;
            }
        }

        /// <summary>Ожидаемое время боя в секундах при скорости ×1 (по таймингам BattleScreen).</summary>
        public static float MeasureBattleSeconds(BattleEngine engine)
        {
            float seconds = 0.35f; // стартовая пауза
            var iterator = engine.Run();
            while (iterator.MoveNext())
            {
                switch (iterator.Current.Type)
                {
                    case BattleEventType.RoundStart: seconds += 0.2f; break;
                    case BattleEventType.Defend: seconds += 0.35f; break;
                    case BattleEventType.AttackStart: seconds += 0.16f; break;
                    case BattleEventType.Hit: seconds += 0.22f + 0.12f; break;
                    case BattleEventType.Miss: seconds += 0.15f + 0.12f; break;
                    case BattleEventType.Death: seconds += 0.25f; break;
                    case BattleEventType.RoundEnd: seconds += 0.12f; break;
                    case BattleEventType.Finished: seconds += 0.3f; break;
                }
            }
            return (seconds + 0.5f) * GameConfig.BattlePaceScale; // финальная пауза + общий темп
        }
    }
}
