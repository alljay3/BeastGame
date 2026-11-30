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
        /// <summary>Сырой опыт до округления — чтобы делить его между участниками без потерь.</summary>
        public float XpRaw;
        /// <summary>Кому начислять опыт. Заполняется при расчёте и используется при выдаче.</summary>
        public List<AnimalInstance> Participants = new List<AnimalInstance>();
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

        /// <summary>Считает награду, но не начисляет её. Нужно для Арены: награда выдаётся после серии.</summary>
        public static RewardInfo CalculateReward(PlayerProfile profile, List<AnimalInstance> participants,
                                                 List<AnimalInstance> enemies, float multiplier, float xpBoost = 1f)
        {
            // Бонус Школы применяется к итоговому опыту после всех множителей режима.
            float baseXp = TotalXp(enemies, multiplier) * (1f + profile.XpBonus);
            float boost = Mathf.Max(1f, xpBoost);
            float totalXp = baseXp * boost;

            return new RewardInfo
            {
                Xp = Mathf.RoundToInt(totalXp),
                Gold = GoldFor(baseXp),
                XpMultiplier = boost,
                XpRaw = totalXp,
                Participants = new List<AnimalInstance>(participants)
            };
        }

        /// <summary>Начисляет золото и опыт из рассчитанной награды.</summary>
        public static void ApplyReward(PlayerProfile profile, RewardInfo info)
        {
            if (info == null) return;

            profile.Gold += info.Gold;
            if (info.Participants == null || info.Participants.Count == 0) return;

            float perAnimal = info.XpRaw / info.Participants.Count;
            for (int i = 0; i < info.Participants.Count; i++)
            {
                int levels = info.Participants[i].AddXp(perAnimal);
                if (levels > 0)
                    info.LevelUps.Add(Loc.F("reward.levelup", info.Participants[i].Def.Name, info.Participants[i].Level));
            }
        }

        /// <summary>Начисляет золото в профиль и опыт участникам. Возвращает сводку для попапа.</summary>
        public static RewardInfo Award(PlayerProfile profile, List<AnimalInstance> participants,
                                       List<AnimalInstance> enemies, float multiplier, float xpBoost = 1f)
        {
            var info = CalculateReward(profile, participants, enemies, multiplier, xpBoost);
            ApplyReward(profile, info);
            return info;
        }

        // --- Статусы и Арена ---

        /// <summary>
        /// Статус, к которому подталкивает текущий прогресс Арены:
        /// 1–4 — обычные, 5–9 — серебряные, 10–13 — золотые, 14–15 — алмазные.
        /// Уникальные не продаются: они награда за 13/14/15 уровни.
        /// </summary>
        public static AnimalTier TierForArenaLevel(int arenaLevelIndex)
        {
            if (arenaLevelIndex < 4) return AnimalTier.Normal;
            if (arenaLevelIndex < 9) return AnimalTier.Silver;
            if (arenaLevelIndex < 13) return AnimalTier.Gold;
            return AnimalTier.Diamond;
        }

        /// <summary>Уникальные гости/награды: 5 уровень — Тень-Кот, 10 — Черепаха и Мамонт, 15 — Кракен.</summary>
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
        static readonly string[] EarlyArenaPool = { "frog", "cheetah" };

        /// <summary>Состав Арены: случайные животные нужного статуса + уникальные гости на своих уровнях.</summary>
        public static List<AnimalInstance> CreateArenaEnemies(int arenaLevelIndex, int count, int tableLevel,
                                                              float teamAverageLevel)
        {
            int level = ArenaEffectiveLevel(tableLevel, teamAverageLevel);
            var levels = ArenaDatabase.Levels;
            ArenaLevel levelDef = (arenaLevelIndex >= 0 && arenaLevelIndex < levels.Count)
                ? levels[arenaLevelIndex] : null;

            float statMultiplier = levelDef != null ? levelDef.EnemyStatMultiplier : 1f;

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
            else if (levelDef != null)
            {
                list = CreateTieredEnemies(count, level, statMultiplier,
                    levelDef.EnemyTier, levelDef.NextEnemyTier, levelDef.NextTierShare);
            }
            else
            {
                list = CreateTieredEnemies(count, level, statMultiplier, AnimalTier.Normal);
            }

            var guests = ArenaGuestUniques(arenaLevelIndex);
            for (int i = 0; i < guests.Length && i < list.Count; i++)
            {
                var def = AnimalDatabase.Get(guests[i]);
                if (def == null) continue;
                float guestMultiplier = statMultiplier * (levelDef != null ? levelDef.UniqueGuestMultiplier : 1f);
                list[i] = AnimalInstance.CreateEnemy(def, level, guestMultiplier);
            }
            return list;
        }

        /// <summary>Случайный отряд из базовых животных заданного статуса (могут повторяться).</summary>
        public static List<AnimalInstance> CreateTieredEnemies(int count, int level, float statMultiplier,
                                                               AnimalTier tier, AnimalTier nextTier = AnimalTier.Normal,
                                                               float nextTierShare = 0f)
        {
            var basePool = AnimalDatabase.ShopByTier(tier);
            if (basePool.Count == 0) basePool = AnimalDatabase.Shop;

            List<AnimalDefinition> nextPool = null;
            if (nextTier != tier && nextTierShare > 0f)
            {
                var candidate = AnimalDatabase.ShopByTier(nextTier);
                if (candidate.Count > 0) nextPool = candidate;
            }

            var result = new List<AnimalInstance>();
            for (int i = 0; i < count; i++)
            {
                var pool = nextPool != null && Random.value < nextTierShare ? nextPool : basePool;
                result.Add(AnimalInstance.CreateEnemy(pool[Random.Range(0, pool.Count)], level, statMultiplier));
            }
            return result;
        }

        /// <summary>
        /// Случайный состав противника из 16 базовых животных (могут повторяться).
        /// Без указания статуса — обычные: так исторические вызовы и автотесты
        /// получают предсказуемо слабый отряд.
        /// </summary>
        public static List<AnimalInstance> CreateRandomEnemies(int count, int level, float statMultiplier = 1f,
                                                               AnimalTier tier = AnimalTier.Normal)
        {
            return CreateTieredEnemies(count, level, statMultiplier, tier);
        }

        /// <summary>Сложность Подполья считается от размера и среднего уровня команды; статус — от прогресса Арены.</summary>
        public static void GetUndergroundSetup(PlayerProfile profile, int difficulty,
                                               out int count, out int level, out float multiplier, out string name)
        {
            AnimalTier tier;
            GetUndergroundSetup(profile, difficulty, out count, out level, out multiplier, out name, out tier);
        }

        public static void GetUndergroundSetup(PlayerProfile profile, int difficulty,
                                               out int count, out int level, out float multiplier, out string name,
                                               out AnimalTier tier)
        {
            int teamCount = Mathf.Max(1, profile.TeamCount);
            int averageLevel = Mathf.Clamp(Mathf.RoundToInt(profile.TeamAverageLevel), 1, GameConfig.MaxAnimalLevel);
            // Подполье отстаёт от Арены на 2 уровня: там можно спокойно докачаться.
            tier = TierForArenaLevel(Mathf.Max(0, profile.ArenaCleared - 2));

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
