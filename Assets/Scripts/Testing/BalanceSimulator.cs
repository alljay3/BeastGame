using System.Collections.Generic;
using System.Text;
using UnityEngine;
using Random = UnityEngine.Random;

namespace AnimalArena
{
    /// <summary>
    /// Симулятор полных прохождений: разные тактики покупки животных, фарм Подполья,
    /// прогресс по Арене, расход времени. Считает теми же формулами, что и игра
    /// (BattleMath + BattleEngine + PlayerProfile), поэтому цифры сопоставимы с реальностью.
    /// </summary>
    public static class BalanceSimulator
    {
        public class Strategy
        {
            public string Name;
            public List<string> BuyOrder = new List<string>();
            public int TargetTeamSize = 5;
            public int GrindDifficulty = 1; // 1 = средний
            public int GrindBattles = 4;
            public bool RandomBuyOrder;
        }

        public class BuildingPurchase
        {
            public FarmBuilding Building;
            public int Level;
            public int BattleIndex;
        }

        public class Result
        {
            public Strategy Strategy;
            public int Seed;
            public bool Cleared;
            public int ClearedLevels;
            public int ArenaBattles;
            public int ArenaWins;
            public int UndergroundBattles;
            public int UndergroundWins;
            public float Seconds;
            public int FinalGold;
            public float AverageTeamLevel;
            public string FinalTeam = "";
            public int StuckLevel; // 1-based, 0 если игра пройдена
            public readonly List<int> AttemptsPerLevel = new List<int>();
            public bool LastBattleWon;
            public int GoldEarned;
            public int GoldSpentBuildings;
            public int GoldSpentAnimals;
            public readonly List<BuildingPurchase> Purchases = new List<BuildingPurchase>();

            public int TotalBattles { get { return ArenaBattles + UndergroundBattles; } }
            public float WinRate
            {
                get { return TotalBattles == 0 ? 0f : (ArenaWins + UndergroundWins) / (float)TotalBattles; }
            }
        }

        const int MaxBattlesPerRun = 900;
        const int MaxAttemptsPerLevel = 80;

        // --- Публичный запуск ---

        public static void RunAll(int seeds)
        {
            var strategies = BuildStrategies();
            var allResults = new List<Result>();

            Debug.Log("=== BALANCE REPORT · Animal Arena ===");
            Debug.Log("Арена: " + ArenaDatabase.Levels.Count + " уровней · сидов на стратегию: " + seeds);

            for (int s = 0; s < strategies.Count; s++)
            {
                var strategy = strategies[s];
                var results = new List<Result>();
                for (int i = 0; i < seeds; i++)
                {
                    int seed = 1000 + i * 97 + s * 13;
                    var result = Run(strategy, seed);
                    results.Add(result);
                    allResults.Add(result);

                    Debug.Log("[RUN " + strategy.Name + " #" + i + "] " +
                              (result.Cleared ? "ПРОЙДЕНО" : "застрял на L" + result.StuckLevel) +
                              " · арена " + result.ArenaBattles + " (" + result.ArenaWins + " побед)" +
                              " · подполье " + result.UndergroundBattles + " (" + result.UndergroundWins + " побед)" +
                              " · всего " + result.TotalBattles + " боёв" +
                              " · " + Minutes(result.Seconds, 1f).ToString("0.0") + " мин (×1)" +
                              " · золото " + result.FinalGold +
                              " · команда: " + result.FinalTeam);
                }
                LogStrategySummary(strategy, results);
            }

            LogRanking(allResults, strategies);
            LogLevelCurve(allResults);
            LogBuildingTimeline(allResults);
            RunMatchups();
            RunUniqueDuels(200);
        }

        // --- Экономика зданий ---

        static void LogBuildingTimeline(List<Result> results)
        {
            Debug.Log("=== ЗДАНИЯ: средний номер боя покупки уровня (и % прогонов, где куплено) ===");
            for (int b = 0; b < FarmBuildingInfo.Count; b++)
            {
                var building = FarmBuildingInfo.All[b];
                var line = new System.Text.StringBuilder(FarmBuildingInfo.Name(building) + ":");
                for (int level = 1; level <= FarmBuildingInfo.MaxLevel; level++)
                {
                    int sum = 0;
                    int count = 0;
                    foreach (var result in results)
                    {
                        foreach (var purchase in result.Purchases)
                        {
                            if (purchase.Building == building && purchase.Level == level)
                            {
                                sum += purchase.BattleIndex;
                                count++;
                            }
                        }
                    }

                    line.Append("  L").Append(level).Append(" ");
                    if (count == 0) line.Append("-");
                    else
                    {
                        line.Append((sum / (float)count).ToString("0"));
                        line.Append(" (").Append(Mathf.RoundToInt(100f * count / Mathf.Max(1, results.Count))).Append("%)");
                    }
                }
                Debug.Log(line.ToString());
            }
        }

        // --- Уникальные: 1×1 между собой ---

        public static void RunUniqueDuels(int fights)
        {
            string[] ids = { "shadow_cat", "ancient_turtle", "mammoth", "kraken" };
            Debug.Log("=== 1×1 УНИКАЛЬНЫЕ, уровень 1 (по " + fights + " боёв на пару) ===");

            for (int i = 0; i < ids.Length; i++)
            {
                for (int j = i + 1; j < ids.Length; j++)
                {
                    Random.InitState(3000 + i * 17 + j);
                    int winsLeft = 0;
                    int rounds = 0;
                    for (int f = 0; f < fights; f++)
                    {
                        var left = new List<AnimalInstance> { AnimalInstance.CreateEnemy(AnimalDatabase.Get(ids[i]), 1) };
                        var right = new List<AnimalInstance> { AnimalInstance.CreateEnemy(AnimalDatabase.Get(ids[j]), 1) };
                        var engine = new BattleEngine(left, right);
                        engine.RunToEnd();
                        if (engine.PlayerWon) winsLeft++;
                        rounds += engine.Round;
                    }

                    Debug.Log("[DUEL " + AnimalDatabase.Get(ids[i]).Name + " vs " +
                              AnimalDatabase.Get(ids[j]).Name + "] " +
                              (100 * winsLeft / fights) + "% / " + (100 - 100 * winsLeft / fights) + "%" +
                              " · раундов " + (rounds / (float)fights).ToString("0.0"));
                }
            }
        }

        // --- Матчапы категорий ---

        public static void RunMatchups()
        {
            const int fights = 300;
            string[] labels = { "Танки", "Быстрые", "Тяжёлые", "Склизкие" };
            var categories = new[]
            {
                AnimalCategory.Tank, AnimalCategory.Fast, AnimalCategory.Heavy, AnimalCategory.Slimy
            };

            Debug.Log("=== МАТЧАПЫ: 5 одинаковых категорий против 5 случайных ===");
            for (int level = 1; level <= 10; level += 9)
            {
                for (int c = 0; c < categories.Length; c++)
                {
                    Random.InitState(500 + level * 31 + c);
                    int wins = 0;
                    int rounds = 0;
                    for (int i = 0; i < fights; i++)
                    {
                        var team = BuildCategoryTeam(categories[c], 5, level);
                        var enemies = BattleMath.CreateRandomEnemies(5, level);
                        var engine = new BattleEngine(team, enemies);
                        engine.RunToEnd();
                        if (engine.PlayerWon) wins++;
                        rounds += engine.Round;
                    }
                    Debug.Log("[MATCHUP " + labels[c] + " ур." + level + " vs random " + fights + "] винрейт " +
                              (100 * wins / fights) + "% · среднее раундов " + (rounds / (float)fights).ToString("0.0"));
                }

                // Сбалансированный состав против случайного
                Random.InitState(900 + level);
                int mixWins = 0;
                int mixRounds = 0;
                for (int i = 0; i < fights; i++)
                {
                    var team = BuildMixedTeam(level);
                    var enemies = BattleMath.CreateRandomEnemies(5, level);
                    var engine = new BattleEngine(team, enemies);
                    engine.RunToEnd();
                    if (engine.PlayerWon) mixWins++;
                    mixRounds += engine.Round;
                }
                Debug.Log("[MATCHUP Микс ур." + level + " vs random " + fights + "] винрейт " +
                          (100 * mixWins / fights) + "% · среднее раундов " +
                          (mixRounds / (float)fights).ToString("0.0"));
            }
        }

        static List<AnimalInstance> BuildCategoryTeam(AnimalCategory category, int count, int level)
        {
            var defs = new List<AnimalDefinition>();
            foreach (var def in AnimalDatabase.All)
            {
                if (!def.IsUnique && def.Category == category) defs.Add(def);
            }
            if (defs.Count == 0) defs.Add(AnimalDatabase.Get("turtle"));

            var team = new List<AnimalInstance>();
            for (int i = 0; i < count; i++)
            {
                team.Add(AnimalInstance.CreateEnemy(defs[i % defs.Count], level));
            }
            return team;
        }

        static List<AnimalInstance> BuildMixedTeam(int level)
        {
            string[] ids = { "turtle", "panther", "rhino", "snake", "bear" };
            var team = new List<AnimalInstance>();
            for (int i = 0; i < ids.Length; i++)
            {
                team.Add(AnimalInstance.CreateEnemy(AnimalDatabase.Get(ids[i]), level));
            }
            return team;
        }

        static void LogStrategySummary(Strategy strategy, List<Result> results)
        {
            int cleared = 0;
            float arena = 0f, underground = 0f, wins = 0f, seconds = 0f, gold = 0f, level = 0f;
            float earned = 0f, spentBuild = 0f, spentAnimals = 0f;
            foreach (var r in results)
            {
                if (r.Cleared) cleared++;
                arena += r.ArenaBattles;
                underground += r.UndergroundBattles;
                wins += r.WinRate;
                seconds += r.Seconds;
                gold += r.FinalGold;
                level += r.AverageTeamLevel;
                earned += r.GoldEarned;
                spentBuild += r.GoldSpentBuildings;
                spentAnimals += r.GoldSpentAnimals;
            }
            int n = Mathf.Max(1, results.Count);

            Debug.Log("[STRATEGY " + strategy.Name + "] пройдено " + cleared + "/" + results.Count +
                      " · арена " + (arena / n).ToString("0.0") +
                      " · подполье " + (underground / n).ToString("0.0") +
                      " · всего " + ((arena + underground) / n).ToString("0.0") + " боёв" +
                      " · винрейт " + (100f * wins / n).ToString("0") + "%" +
                      " · бой-время " + Minutes(seconds / n, 1f).ToString("0.0") + " мин (×1) / " +
                      Minutes(seconds / n, 4f).ToString("0.0") + " мин (×4)" +
                      " · ср. ур. команды " + (level / n).ToString("0.0"));

            Debug.Log("[ECON " + strategy.Name + "] доход " + (earned / n).ToString("0") +
                      " · здания " + (spentBuild / n).ToString("0") +
                      " (" + (earned > 0f ? (100f * spentBuild / earned).ToString("0") : "0") + "%)" +
                      " · животные " + (spentAnimals / n).ToString("0") +
                      " · остаток " + (gold / n).ToString("0"));
        }

        static void LogRanking(List<Result> results, List<Strategy> strategies)
        {
            var rows = new List<string>();
            foreach (var strategy in strategies)
            {
                var list = results.FindAll(r => r.Strategy == strategy);
                float battles = 0f, seconds = 0f;
                int cleared = 0;
                foreach (var r in list)
                {
                    battles += r.TotalBattles;
                    seconds += r.Seconds;
                    if (r.Cleared) cleared++;
                }
                int n = Mathf.Max(1, list.Count);
                rows.Add((battles / n).ToString("0.0").PadLeft(6) + " боёв · " +
                         (cleared == list.Count ? "пройдено" : cleared + "/" + list.Count + " пройдено").PadRight(12) + " · " +
                         Minutes(seconds / n, 1f).ToString("0.0").PadLeft(5) + " мин (×1) · " + strategy.Name);
            }
            rows.Sort();

            Debug.Log("=== РЕЙТИНГ СТРАТЕГИЙ (меньше боёв = лучше) ===");
            for (int i = 0; i < rows.Count; i++) Debug.Log((i + 1) + ") " + rows[i]);
        }

        static void LogLevelCurve(List<Result> results)
        {
            int total = ArenaDatabase.Levels.Count;
            var sb = new StringBuilder("Среднее число попыток на уровень Арены: ");

            for (int level = 0; level < total; level++)
            {
                float sum = 0f;
                int count = 0;
                foreach (var r in results)
                {
                    if (r.AttemptsPerLevel.Count > level)
                    {
                        sum += r.AttemptsPerLevel[level];
                        count++;
                    }
                }
                sb.Append("L").Append(level + 1).Append(":");
                if (count == 0) sb.Append("-");
                else sb.Append((sum / count).ToString("0.0"));
                if (level < total - 1) sb.Append("  ");
            }
            Debug.Log(sb.ToString());
        }

        // --- Один прогон ---

        static Result Run(Strategy strategy, int seed)
        {
            Random.InitState(seed);
            var profile = new PlayerProfile();
            var result = new Result { Strategy = strategy, Seed = seed };

            bool[] bought = null;
            int guard = 0;
            var levels = ArenaDatabase.Levels;

            // Для «случайной» тактики — свой список животных на каждый прогон.
            List<string> buyOrder = strategy.BuyOrder;
            if (strategy.RandomBuyOrder)
            {
                buyOrder = new List<string>();
                var all = AnimalDatabase.All;
                for (int i = 0; i < strategy.TargetTeamSize; i++)
                {
                    buyOrder.Add(all[Random.Range(0, all.Count)].Id);
                }
            }

            for (int level = 0; level < levels.Count; level++)
            {
                int attempts = 0;
                while (profile.ArenaCleared <= level)
                {
                    if (guard >= MaxBattlesPerRun || attempts >= MaxAttemptsPerLevel)
                    {
                        result.StuckLevel = level + 1;
                        goto finish;
                    }
                    attempts++;

                    ShopAndPrepare(profile, strategy, buyOrder, ref bought, result, guard);
                    if (profile.TeamAliveCount == 0)
                    {
                        // Все выбыли (например, победили ценой всей команды) — платное лечение.
                        int healCost = profile.RestHealCost;
                        if (profile.Gold >= healCost)
                        {
                            profile.Gold -= healCost;
                            profile.RestoreTeamFully();
                        }
                    }
                    if (profile.TeamAliveCount == 0)
                    {
                        Debug.Log("[SIM] " + strategy.Name + " застрял L" + (level + 1) +
                                  ": stable=" + profile.StableLevel + " cap=" + profile.TeamCapacity +
                                  " owned=" + profile.OwnedCount + " gold=" + profile.Gold +
                                  " attempts=" + attempts + " guard=" + guard);
                        result.StuckLevel = level + 1;
                        goto finish;
                    }

                    var levelDef = levels[level];
                    bool seriesWon = true;

                    for (int bi = 0; bi < levelDef.Battles.Count; bi++)
                    {
                        var participants = profile.GetTeamAlive();
                        if (participants.Count == 0) { seriesWon = false; break; }

                        var enemies = BattleMath.CreateArenaEnemies(level, levelDef.Battles[bi].Count,
                            levelDef.Battles[bi].Level, profile.TeamAverageLevel);
                        result.Seconds += Fight(profile, participants, enemies, 2f, true, result);
                        guard++;

                        if (result.LastBattleWon)
                        {
                            profile.ApplyVetHeal();
                        }
                        else
                        {
                            profile.RestoreTeamFully();
                            seriesWon = false;
                            break;
                        }
                    }

                    if (seriesWon)
                    {
                        profile.RestoreTeamFully();
                        profile.ArenaCleared = Mathf.Max(profile.ArenaCleared, level + 1);

                        var rewards = BattleMath.ArenaGuestUniques(level);
                        for (int i = 0; i < rewards.Length; i++) profile.GrantUnique(rewards[i]);

                        result.AttemptsPerLevel.Add(attempts);
                        break;
                    }

                    // Проиграли серию — качаемся в Подполье.
                    for (int g = 0; g < strategy.GrindBattles; g++)
                    {
                        if (guard >= MaxBattlesPerRun) break;
                        var participants = profile.GetTeamAlive();
                        if (participants.Count == 0) break;

                        int count;
                        int enemyLevel;
                        float multiplier;
                        string name;
                        BattleMath.GetUndergroundSetup(profile, strategy.GrindDifficulty,
                            out count, out enemyLevel, out multiplier, out name);

                        var enemies = BattleMath.CreateRandomEnemies(count, enemyLevel);
                        result.Seconds += Fight(profile, participants, enemies, multiplier, false, result);
                        guard++;

                        if (result.LastBattleWon) profile.ApplyVetHeal();
                        else profile.RestoreTeamFully();
                    }
                }
            }

            finish:
            result.Cleared = profile.ArenaCleared >= levels.Count;
            result.ClearedLevels = profile.ArenaCleared;
            result.FinalGold = profile.Gold;
            result.AverageTeamLevel = profile.TeamAverageLevel;
            result.FinalTeam = DescribeTeam(profile);
            return result;
        }

        /// <summary>
        /// Один бой: время, учёт статистики, награда. Возвращает длительность в секундах.
        /// </summary>
        static float Fight(PlayerProfile profile, List<AnimalInstance> participants,
                           List<AnimalInstance> enemies, float multiplier, bool arena, Result result)
        {
            var engine = new BattleEngine(participants, enemies);
            float seconds = BattleMath.MeasureBattleSeconds(engine);
            result.LastBattleWon = engine.PlayerWon;

            if (arena)
            {
                result.ArenaBattles++;
                if (engine.PlayerWon) result.ArenaWins++;
            }
            else
            {
                result.UndergroundBattles++;
                if (engine.PlayerWon) result.UndergroundWins++;
            }

            if (engine.PlayerWon)
            {
                var reward = BattleMath.Award(profile, participants, enemies, multiplier);
                if (reward != null) result.GoldEarned += reward.Gold;
            }
            return seconds;
        }

        // --- Экономика и состав ---

        static void ShopAndPrepare(PlayerProfile profile, Strategy strategy, List<string> buyOrder,
                                   ref bool[] bought, Result result, int battleIndex)
        {
            BuyBuilding(profile, FarmBuilding.Stable, 1, 0, result, battleIndex);

            // Первый боец (без отряда драться нельзя).
            if (profile.OwnedCount == 0)
            {
                var cheapest = CheapestAnimal();
                if (cheapest != null && profile.Gold >= cheapest.Price)
                {
                    profile.Gold -= cheapest.Price;
                    profile.AddToStorage(AnimalInstance.CreateForPlayer(cheapest, profile.ShopAnimalLevel));
                    if (result != null) result.GoldSpentAnimals += cheapest.Price;
                }
            }

            // Питомник даёт уровень животным — но сначала пара бойцов и 2–3 слота.
            BuyBuilding(profile, FarmBuilding.Stable, Mathf.Min(3, Mathf.Min(strategy.TargetTeamSize, GameConfig.TeamSlots)),
                100, result, battleIndex);
            BuyBuilding(profile, FarmBuilding.Kennel, FarmBuildingInfo.MaxLevel, 200, result, battleIndex);
            BuyBuilding(profile, FarmBuilding.Stable, Mathf.Min(strategy.TargetTeamSize, GameConfig.TeamSlots),
                200, result, battleIndex);

            if (bought == null || bought.Length != buyOrder.Count)
            {
                bought = new bool[buyOrder.Count];
            }

            // Покупаем всё из списка, как только хватает золота (порядок = приоритет).
            for (int i = 0; i < buyOrder.Count; i++)
            {
                if (bought[i]) continue;

                var def = AnimalDatabase.Get(buyOrder[i]);
                if (def == null) { bought[i] = true; continue; }
                if (profile.Gold < def.Price) continue;

                if (!profile.HasStorageSpace && !SellWeakestSpare(profile)) break;

                profile.Gold -= def.Price;
                profile.AddToStorage(AnimalInstance.CreateForPlayer(def, profile.ShopAnimalLevel));
                if (result != null) result.GoldSpentAnimals += def.Price;
                bought[i] = true;
            }

            BuyBuilding(profile, FarmBuilding.School, FarmBuildingInfo.MaxLevel, 350, result, battleIndex);
            BuyBuilding(profile, FarmBuilding.Vet, FarmBuildingInfo.MaxLevel, 350, result, battleIndex);

            AssignBestTeam(profile, strategy.TargetTeamSize);
        }

        static void BuyBuilding(PlayerProfile profile, FarmBuilding building, int maxLevel, int reserve,
                                Result result, int battleIndex)
        {
            int guard = 0;
            while (profile.GetBuildingLevel(building) < maxLevel && guard++ < 10)
            {
                int cost = FarmBuildingInfo.Cost(building, profile.GetBuildingLevel(building) + 1);
                if (profile.Gold < cost + reserve) break;

                profile.Gold -= cost;
                int nextLevel = profile.GetBuildingLevel(building) + 1;
                profile.SetBuildingLevel(building, nextLevel);

                if (result != null)
                {
                    result.GoldSpentBuildings += cost;
                    result.Purchases.Add(new BuildingPurchase
                    {
                        Building = building,
                        Level = nextLevel,
                        BattleIndex = battleIndex
                    });
                }
            }
        }

        static AnimalDefinition CheapestAnimal()
        {
            AnimalDefinition cheapest = null;
            foreach (var def in AnimalDatabase.All)
            {
                if (!def.IsUnique && (cheapest == null || def.Price < cheapest.Price)) cheapest = def;
            }
            return cheapest;
        }

        static float WeakestOwnedPower(PlayerProfile profile)
        {
            float min = float.MaxValue;
            foreach (var animal in profile.AllOwned)
            {
                float power = EffectivePower(animal);
                if (power < min) min = power;
            }
            return min == float.MaxValue ? 0f : min;
        }

        static float EffectivePower(AnimalInstance animal)
        {
            return animal.Stats.Power;
        }

        static bool SellWeakestSpare(PlayerProfile profile)
        {
            AnimalInstance weakest = null;
            SlotRef slot = default(SlotRef);

            for (int i = 0; i < profile.Storage.Length; i++)
            {
                if (profile.Storage[i] == null) continue;
                if (weakest == null || EffectivePower(profile.Storage[i]) < EffectivePower(weakest))
                {
                    weakest = profile.Storage[i];
                    slot = new SlotRef(SlotKind.Storage, i);
                }
            }

            if (weakest == null) return false;
            profile.SellAnimal(slot);
            return true;
        }

        /// <summary>Ставит в команду лучших по текущей силе (с учётом уровня).</summary>
        static void AssignBestTeam(PlayerProfile profile, int teamSize)
        {
            var all = new List<AnimalInstance>(profile.AllOwned);
            all.Sort(delegate(AnimalInstance a, AnimalInstance b)
            {
                // Живых ставим в отряд первыми, иначе ИИ выставляет мёртвых «сильных».
                if (a.IsAlive != b.IsAlive) return a.IsAlive ? -1 : 1;
                return EffectivePower(b).CompareTo(EffectivePower(a));
            });

            for (int i = 0; i < profile.Team.Length; i++) profile.Team[i] = null;
            for (int i = 0; i < profile.Storage.Length; i++) profile.Storage[i] = null;
            for (int i = 0; i < profile.UniqueSlots.Length; i++) profile.UniqueSlots[i] = null;

            int teamSlots = Mathf.Min(Mathf.Min(teamSize, profile.TeamCapacity), profile.Team.Length);
            int teamIndex = 0;
            int storageIndex = 0;
            for (int i = 0; i < all.Count; i++)
            {
                var animal = all[i];
                if (teamIndex < teamSlots) profile.Team[teamIndex++] = animal;
                else if (animal.Def.IsUnique) profile.UniqueSlots[PlayerProfile.UniqueSlotIndex(animal)] = animal;
                else if (storageIndex < profile.Storage.Length) profile.Storage[storageIndex++] = animal;
            }
        }

        static string DescribeTeam(PlayerProfile profile)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < profile.Team.Length; i++)
            {
                var animal = profile.Team[i];
                if (animal == null) continue;
                if (sb.Length > 0) sb.Append(", ");
                sb.Append(animal.Def.Name).Append(" ур.").Append(animal.Level);
            }
            return sb.ToString();
        }

        static float Minutes(float seconds, float speed)
        {
            return seconds / Mathf.Max(0.1f, speed) / 60f;
        }

        // --- Набор стратегий ---

        static List<Strategy> BuildStrategies()
        {
            return new List<Strategy>
            {
                Make("Танки", 5, "turtle", "armadillo", "porcupine", "beaver", "bear"),
                Make("Быстрые", 5, "panther", "puma", "lynx", "cheetah", "snake"),
                Make("Тяжёлые", 5, "rhino", "elephant", "gorilla", "bear", "turtle"),
                Make("Склизкие", 5, "snake", "frog", "eel", "salamander", "puma"),
                Make("Микс", 5, "turtle", "panther", "rhino", "snake", "bear"),
                Make("Разгон на дешёвых", 5, "beaver", "turtle", "bear", "rhino", "gorilla"),
                Make("Бюджет", 5, "beaver", "turtle", "armadillo", "porcupine", "frog"),
                Make("Соло (1 зверь)", 1),
                MakeRandom("Случайные", 5)
            };
        }

        static Strategy Make(string name, int teamSize, params string[] ids)
        {
            var strategy = new Strategy { Name = name, TargetTeamSize = teamSize };
            strategy.BuyOrder.AddRange(ids);
            return strategy;
        }

        static Strategy MakeRandom(string name, int teamSize)
        {
            return new Strategy { Name = name, TargetTeamSize = teamSize, RandomBuyOrder = true };
        }
    }
}
