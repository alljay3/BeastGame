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
            /// <summary>Какие категории ставит в отряд (циклически).</summary>
            public AnimalCategory[] Composition = { AnimalCategory.Tank };
            public int TargetTeamSize = 5;
            public int GrindDifficulty = 1; // 1 = средний
            /// <summary>
            /// После поражения в серии игрок не получает награду за её бои,
            /// поэтому качается в Подполье чуть дольше перед новой попыткой.
            /// </summary>
            public int GrindBattles = 3;
            public bool RandomComposition;
            /// <summary>Игрок выполняет подпольный контракт перед уровнями Арены 4+.</summary>
            public bool UseContracts = true;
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
            public int ContractLevels;
            public AnimalTier FinalTier;
            public readonly List<BuildingPurchase> Purchases = new List<BuildingPurchase>();

            public int TotalBattles { get { return ArenaBattles + UndergroundBattles; } }
            public float WinRate
            {
                get { return TotalBattles == 0 ? 0f : (ArenaWins + UndergroundWins) / (float)TotalBattles; }
            }
        }

        const int MaxBattlesPerRun = 2000;
        const int MaxAttemptsPerLevel = 200;

        // --- Публичный запуск ---

        public static void RunAll(int seeds)
        {
            var strategies = BuildStrategies();
            var allResults = new List<Result>();

            Debug.Log("=== BALANCE REPORT · Animal Arena ===");
            Debug.Log("Арена: " + ArenaDatabase.Levels.Count + " уровней · сидов на стратегию: " + seeds);
            LogTierTable();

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
            LogStrategyLevelCurves(allResults, strategies);
            LogBuildingTimeline(allResults);
            RunMatchups();
            RunCompositionTournament();
            RunUniqueDuels(200);
        }

        static string TierName(AnimalTier tier)
        {
            switch (tier)
            {
                case AnimalTier.Silver: return "СЕРЕБРЯНЫЙ";
                case AnimalTier.Gold: return "ЗОЛОТОЙ";
                case AnimalTier.Diamond: return "АЛМАЗНЫЙ";
                case AnimalTier.Unique: return "УНИКАЛЬНЫЙ";
                default: return "ОБЫЧНЫЙ";
            }
        }

        static void LogTierTable()
        {
            string[] labels = { "ОБЫЧНЫЙ", "СЕРЕБРЯНЫЙ", "ЗОЛОТОЙ", "АЛМАЗНЫЙ", "УНИКАЛЬНЫЙ" };
            var tiers = new[]
            {
                AnimalTier.Normal, AnimalTier.Silver, AnimalTier.Gold, AnimalTier.Diamond, AnimalTier.Unique
            };

            Debug.Log("=== СТАТУСЫ: цена и базовые статы на 1 уровне ===");
            for (int t = 0; t < tiers.Length; t++)
            {
                var list = AnimalDatabase.ShopByTier(tiers[t]);
                if (list.Count == 0)
                {
                    // Уникальные не продаются — показываем их отдельно.
                    list = new List<AnimalDefinition>();
                    foreach (var def in AnimalDatabase.All)
                    {
                        if (def.Tier == tiers[t]) list.Add(def);
                    }
                }

                var sb = new StringBuilder("[TIER " + (t + 1) + " " + labels[t] + "] " +
                                           (tiers[t] == AnimalTier.Unique
                                               ? "не продаётся"
                                               : GameConfig.TierPrice(tiers[t]) + " зол.") + " · ");
                for (int i = 0; i < list.Count; i++)
                {
                    var s = list[i].BaseStats;
                    if (i > 0) sb.Append(" · ");
                    sb.Append(list[i].Name).Append(' ')
                      .Append(Mathf.RoundToInt(s.health)).Append('/')
                      .Append(Mathf.RoundToInt(s.stamina)).Append('/')
                      .Append(Mathf.RoundToInt(s.strength)).Append('/')
                      .Append(Mathf.RoundToInt(s.agility)).Append('/')
                      .Append(Mathf.RoundToInt(s.aggression));
                }
                Debug.Log(sb.ToString());
            }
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

        // --- Выносливость ---

        class StaminaSample
        {
            public int Attacks;
            public int Defends;
            public int Counters;
            public int Rounds;
            public float StaminaPercent;
        }

        static StaminaSample RunAndCollect(BattleEngine engine, List<AnimalInstance> players)
        {
            int attacks = 0;
            int defends = 0;
            int counters = 0;
            var iterator = engine.Run();
            while (iterator.MoveNext())
            {
                var ev = iterator.Current;

                // Возвращаемый урон считается по защищающейся стороне игрока.
                if (ev.Type == BattleEventType.Hit && ev.CounterAmount > 0.01f &&
                    ev.Target != null && ev.Target.Side == BattleSide.Player)
                {
                    counters++;
                }

                if (ev.Actor != null && ev.Actor.Side != BattleSide.Player) continue;
                if (ev.Type == BattleEventType.AttackStart) attacks++;
                else if (ev.Type == BattleEventType.Defend) defends++;
            }

            float stamina = 0f;
            for (int i = 0; i < players.Count; i++) stamina += players[i].StaminaPercent;
            return new StaminaSample
            {
                Attacks = attacks,
                Defends = defends,
                Counters = counters,
                Rounds = engine.Round,
                StaminaPercent = players.Count == 0 ? 0f : stamina / players.Count
            };
        }

        /// <summary>Проверка расхода выносливости на всех этапах: 1×1, категории, уровни Арены.</summary>
        public static void RunStaminaReport()
        {
            const int fights = 100;

            Debug.Log("=== ВЫНОСЛИВОСТЬ 1×1 · уровень 1 ===");
            Random.InitState(13579);
            int turtleAttacks = 0, turtleDefends = 0, turtleCounters = 0, turtleRounds = 0;
            float turtleStamina = 0f;
            for (int i = 0; i < fights; i++)
            {
                var turtle = new List<AnimalInstance> { AnimalInstance.CreateEnemy(AnimalDatabase.Get("turtle"), 1) };
                var frog = new List<AnimalInstance> { AnimalInstance.CreateEnemy(AnimalDatabase.Get("frog"), 1) };
                var sample = RunAndCollect(new BattleEngine(turtle, frog), turtle);
                turtleAttacks += sample.Attacks;
                turtleDefends += sample.Defends;
                turtleCounters += sample.Counters;
                turtleRounds += sample.Rounds;
                turtleStamina += sample.StaminaPercent;
            }
            Debug.Log("[STAM Черепаха vs Лягушка] атак/бой " + (turtleAttacks / (float)fights).ToString("0.0") +
                      " · защит/бой " + (turtleDefends / (float)fights).ToString("0.0") +
                      " · контрударов/бой " + (turtleCounters / (float)fights).ToString("0.0") +
                      " · раундов " + (turtleRounds / (float)fights).ToString("0.0") +
                      " · остаток выносливости " + (100f * turtleStamina / fights).ToString("0") + "%");

            int snakeAttacks = 0, snakeDefends = 0, snakeCounters = 0, snakeRounds = 0;
            float snakeStamina = 0f;
            Random.InitState(24680);
            for (int i = 0; i < fights; i++)
            {
                var snake = new List<AnimalInstance> { AnimalInstance.CreateEnemy(AnimalDatabase.Get("snake"), 1) };
                var turtle = new List<AnimalInstance> { AnimalInstance.CreateEnemy(AnimalDatabase.Get("turtle"), 1) };
                var sample = RunAndCollect(new BattleEngine(snake, turtle), snake);
                snakeAttacks += sample.Attacks;
                snakeDefends += sample.Defends;
                snakeCounters += sample.Counters;
                snakeRounds += sample.Rounds;
                snakeStamina += sample.StaminaPercent;
            }
            Debug.Log("[STAM Змея vs Черепаха] атак/бой " + (snakeAttacks / (float)fights).ToString("0.0") +
                      " · защит/бой " + (snakeDefends / (float)fights).ToString("0.0") +
                      " · контрударов/бой " + (snakeCounters / (float)fights).ToString("0.0") +
                      " · раундов " + (snakeRounds / (float)fights).ToString("0.0") +
                      " · остаток выносливости " + (100f * snakeStamina / fights).ToString("0") + "%");

            Debug.Log("=== ВЫНОСЛИВОСТЬ 5×5 ПО КАТЕГОРИЯМ (по " + fights + " боёв) ===");
            int[] arenaLevels = { 0, 3, 7, 11, 14 };
            var categories = new[]
            {
                AnimalCategory.Tank, AnimalCategory.Fast, AnimalCategory.Heavy, AnimalCategory.Slimy
            };
            string[] labels = { "Танки", "Быстрые", "Тяжёлые", "Склизкие" };

            for (int a = 0; a < arenaLevels.Length; a++)
            {
                int arenaIndex = arenaLevels[a];
                int tableLevel = ArenaDatabase.Levels[arenaIndex].Battles[0].Level;
                for (int c = 0; c < categories.Length; c++)
                {
                    Random.InitState(30000 + arenaIndex * 97 + c * 13);
                    int attacks = 0, defends = 0, counters = 0, rounds = 0;
                    float stamina = 0f;
                    AnimalTier tier = ArenaDatabase.Levels[arenaIndex].EnemyTier;
                    for (int i = 0; i < fights; i++)
                    {
                        var team = BuildCategoryTeam(categories[c], 5, tableLevel, tier);
                        var enemies = BattleMath.CreateRandomEnemies(5, tableLevel, 1f, tier);
                        var sample = RunAndCollect(new BattleEngine(team, enemies), team);
                        attacks += sample.Attacks;
                        defends += sample.Defends;
                        counters += sample.Counters;
                        rounds += sample.Rounds;
                        stamina += sample.StaminaPercent;
                    }

                    Debug.Log("[STAM L" + (arenaIndex + 1) + " " + labels[c] + " ур." + tableLevel + "] " +
                              "атак/бой " + (attacks / (float)fights).ToString("0.0") +
                              " · защит/бой " + (defends / (float)fights).ToString("0.0") +
                              " · контрударов/бой " + (counters / (float)fights).ToString("0.0") +
                              " · раундов " + (rounds / (float)fights).ToString("0.0") +
                              " · остаток " + (100f * stamina / fights).ToString("0") + "%");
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
                AnimalTier tier = level == 1 ? AnimalTier.Normal : AnimalTier.Diamond;
                for (int c = 0; c < categories.Length; c++)
                {
                    Random.InitState(500 + level * 31 + c);
                    int wins = 0;
                    int rounds = 0;
                    for (int i = 0; i < fights; i++)
                    {
                        var team = BuildCategoryTeam(categories[c], 5, level, tier);
                        var enemies = BattleMath.CreateRandomEnemies(5, level, 1f, tier);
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
                    var team = BuildMixedTeam(level, tier);
                    var enemies = BattleMath.CreateRandomEnemies(5, level, 1f, tier);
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

        static readonly AnimalCategory[] MixedCategories =
        {
            AnimalCategory.Tank, AnimalCategory.Fast, AnimalCategory.Heavy, AnimalCategory.Slimy, AnimalCategory.Tank
        };

        static List<AnimalInstance> BuildCategoryTeam(AnimalCategory category, int count, int level, AnimalTier tier)
        {
            var def = AnimalDatabase.Get(category, tier);
            if (def == null) def = AnimalDatabase.Get("turtle");

            var team = new List<AnimalInstance>();
            for (int i = 0; i < count; i++)
            {
                team.Add(AnimalInstance.CreateEnemy(def, level));
            }
            return team;
        }

        static List<AnimalInstance> BuildMixedTeam(int level, AnimalTier tier)
        {
            var team = new List<AnimalInstance>();
            for (int i = 0; i < MixedCategories.Length; i++)
            {
                var def = AnimalDatabase.Get(MixedCategories[i], tier);
                if (def != null) team.Add(AnimalInstance.CreateEnemy(def, level));
            }
            return team;
        }

        static List<AnimalInstance> BuildTeamByIds(string[] ids, int level)
        {
            var team = new List<AnimalInstance>();
            for (int i = 0; i < ids.Length; i++)
            {
                var def = AnimalDatabase.Get(ids[i]);
                if (def != null) team.Add(AnimalInstance.CreateEnemy(def, level));
            }
            return team;
        }

        static List<AnimalInstance> BuildTeam(Composition composition, int level)
        {
            if (composition.Ids != null) return BuildTeamByIds(composition.Ids, level);
            var team = new List<AnimalInstance>();
            for (int i = 0; i < composition.Categories.Length; i++)
            {
                var def = AnimalDatabase.Get(composition.Categories[i], composition.Tier);
                if (def != null) team.Add(AnimalInstance.CreateEnemy(def, level));
            }
            return team;
        }

        class Composition
        {
            public string Name;
            public string[] Ids;
            public AnimalCategory[] Categories;
            public AnimalTier Tier = AnimalTier.Diamond;
        }

        static List<Composition> BuildCompositions()
        {
            return new List<Composition>
            {
                new Composition { Name = "Алмазные танки", Categories = new[] { AnimalCategory.Tank } },
                new Composition { Name = "Алмазные быстрые", Categories = new[] { AnimalCategory.Fast } },
                new Composition { Name = "Алмазные тяжёлые", Categories = new[] { AnimalCategory.Heavy } },
                new Composition { Name = "Алмазные склизкие", Categories = new[] { AnimalCategory.Slimy } },
                new Composition { Name = "Алмазный микс", Categories = MixedCategories },
                new Composition { Name = "Микс + уникальные", Ids = new[] { "ancient_turtle", "shadow_cat", "mammoth", "kraken", "bear" } },
                new Composition { Name = "Обычный микс", Categories = MixedCategories, Tier = AnimalTier.Normal }
            };
        }

        /// <summary>Турнир готовых составов: кто сильнее против случайного отряда и в прямых встречах.</summary>
        public static void RunCompositionTournament()
        {
            const int fights = 250;
            var comps = BuildCompositions();

            Debug.Log("=== ТУРНИР СОСТАВОВ · уровень 10 · против случайного отряда ===");
            for (int c = 0; c < comps.Count; c++)
            {
                Random.InitState(8100 + c * 37);
                int wins = 0;
                int rounds = 0;
                for (int i = 0; i < fights; i++)
                {
                    var team = BuildTeam(comps[c], 10);
                    var enemies = BattleMath.CreateRandomEnemies(5, 10, 1f, AnimalTier.Diamond);
                    var engine = new BattleEngine(team, enemies);
                    engine.RunToEnd();
                    if (engine.PlayerWon) wins++;
                    rounds += engine.Round;
                }

                Debug.Log("[SET " + comps[c].Name + "] винрейт " + (100 * wins / fights) + "%" +
                          " · среднее раундов " + (rounds / (float)fights).ToString("0.0"));
            }

            const int duels = 80;
            Debug.Log("=== ПРЯМЫЕ ВСТРЕЧИ СОСТАВОВ (по " + duels + " боёв на пару) ===");
            for (int a = 0; a < comps.Count; a++)
            {
                for (int b = a + 1; b < comps.Count; b++)
                {
                    Random.InitState(9200 + a * 53 + b);
                    int winsLeft = 0;
                    for (int f = 0; f < duels; f++)
                    {
                        var left = BuildTeam(comps[a], 10);
                        var right = BuildTeam(comps[b], 10);
                        var engine = new BattleEngine(left, right);
                        engine.RunToEnd();
                        if (engine.PlayerWon) winsLeft++;
                    }

                    int leftPercent = 100 * winsLeft / duels;
                    Debug.Log("[SET DUEL " + comps[a].Name + " vs " + comps[b].Name + "] " +
                              leftPercent + "% / " + (100 - leftPercent) + "%");
                }
            }
        }

        static void LogStrategySummary(Strategy strategy, List<Result> results)
        {
            int cleared = 0;
            float arena = 0f, underground = 0f, wins = 0f, seconds = 0f, gold = 0f, level = 0f;
            float earned = 0f, spentBuild = 0f, spentAnimals = 0f, contract = 0f;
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
                contract += r.ContractLevels;
            }
            int n = Mathf.Max(1, results.Count);

            Debug.Log("[STRATEGY " + strategy.Name + "] пройдено " + cleared + "/" + results.Count +
                      " · арена " + (arena / n).ToString("0.0") +
                      " · подполье " + (underground / n).ToString("0.0") +
                      " · всего " + ((arena + underground) / n).ToString("0.0") + " боёв" +
                      " · винрейт " + (100f * wins / n).ToString("0") + "%" +
                      " · контракт " + (contract / n).ToString("0.0") + "/1" +
                      " · бой-время " + Minutes(seconds / n, 1f).ToString("0.0") + " мин (×1) / " +
                      Minutes(seconds / n, 4f).ToString("0.0") + " мин (×4)" +
                      " · ср. ур. команды " + (level / n).ToString("0.0"));
            Debug.Log("[STRATEGY " + strategy.Name + "] финальный статус: " +
                      TierName(results[0].FinalTier) + " · золото на финал: " + (gold / n).ToString("0"));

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
                    // Состав из одного зверя — заведомо провальная тактика,
                    // она не должна искажать кривую сложности.
                    if (r.Strategy != null && r.Strategy.TargetTeamSize < 3) continue;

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

        static void LogStrategyLevelCurves(List<Result> results, List<Strategy> strategies)
        {
            Debug.Log("=== ПОПЫТКИ ПО УРОВНЯМ АРЕНЫ: по стратегиям ===");
            foreach (var strategy in strategies)
            {
                var list = results.FindAll(r => r.Strategy == strategy);
                var sb = new StringBuilder(strategy.Name).Append(": ");
                for (int level = 0; level < ArenaDatabase.Levels.Count; level++)
                {
                    float sum = 0f;
                    int count = 0;
                    foreach (var r in list)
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
                    if (level < ArenaDatabase.Levels.Count - 1) sb.Append(" ");
                }
                Debug.Log(sb.ToString());
            }
        }

        // --- Один прогон ---

        static Result Run(Strategy strategy, int seed)
        {
            Random.InitState(seed);
            var profile = new PlayerProfile();
            var result = new Result { Strategy = strategy, Seed = seed };

            int guard = 0;
            var levels = ArenaDatabase.Levels;

            // Состав тактики фиксируется на прогон (для «случайной» — свой набор категорий).
            AnimalCategory[] composition = strategy.Composition;
            if (strategy.RandomComposition)
            {
                composition = new AnimalCategory[Mathf.Max(1, strategy.TargetTeamSize)];
                for (int i = 0; i < composition.Length; i++)
                    composition[i] = (AnimalCategory)Random.Range(0, 4);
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

                    ShopAndPrepare(profile, strategy, composition, result, guard);
                    if (profile.TeamAliveCount == 0)
                    {
                        // Страховка от софтлока: победа ценой всей команды — поднимаем отряд.
                        profile.RestoreTeamFully();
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

                    // Подпольный контракт: ровно перед 4-м уровнем Арены игрок может
                    // добить 2 победы в Подполье и получить +25% к награде уровня.
                    if (strategy.UseContracts && level == GameConfig.UndergroundContractFromLevel)
                    {
                        int contractGuard = 0;
                        while (!profile.UndergroundContractReady &&
                               contractGuard++ < GameConfig.UndergroundContractBattles * 4 &&
                               guard < MaxBattlesPerRun)
                        {
                            if (profile.TeamAliveCount == 0) break;
                            Grind(profile, strategy, result, ref guard);
                        }

                        // Заработанное в Подполье сразу вкладываем в отряд.
                        ShopAndPrepare(profile, strategy, composition, result, guard);
                    }

                    var levelDef = levels[level];
                    bool seriesWon = true;
                    float contractMultiplier = profile.UndergroundContractReady
                        ? 1f + GameConfig.UndergroundContractBonus
                        : 1f;

                    // Текущая механика: награда Арены копится за бои серии и выдаётся
                    // только после победы в серии. Поражение — без награды.
                    var seriesRewards = new List<RewardInfo>();

                    for (int bi = 0; bi < levelDef.Battles.Count; bi++)
                    {
                        var participants = profile.GetTeamAlive();
                        if (participants.Count == 0) { seriesWon = false; break; }

                        var enemies = BattleMath.CreateArenaEnemies(level, levelDef.Battles[bi].Count,
                            levelDef.Battles[bi].Level, profile.TeamAverageLevel);
                        result.Seconds += Fight(profile, participants, enemies,
                            GameConfig.ArenaXpMultiplier * contractMultiplier, true, result, seriesRewards);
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
                        bool firstClear = level >= profile.ArenaCleared;
                        bool contractUsed = profile.UndergroundContractReady;
                        for (int r = 0; r < seriesRewards.Count; r++)
                        {
                            BattleMath.ApplyReward(profile, seriesRewards[r]);
                            result.GoldEarned += seriesRewards[r].Gold;
                        }
                        seriesRewards.Clear();
                        profile.RestoreTeamFully();
                        profile.ArenaCleared = Mathf.Max(profile.ArenaCleared, level + 1);

                        var rewards = BattleMath.ArenaGuestUniques(level);
                        for (int i = 0; i < rewards.Length; i++) profile.GrantUnique(rewards[i]);

                        if (firstClear)
                        {
                            if (contractUsed) result.ContractLevels++;
                            profile.UndergroundWinsSinceArenaClear = 0;
                        }

                        result.AttemptsPerLevel.Add(attempts);
                        break;
                    }

                    // Проиграли серию — награда за её бои не выдаётся, качаемся в Подполье.
                    seriesRewards.Clear();
                    for (int g = 0; g < strategy.GrindBattles; g++)
                    {
                        if (guard >= MaxBattlesPerRun) break;
                        if (profile.TeamAliveCount == 0) break;
                        Grind(profile, strategy, result, ref guard);
                    }
                }
            }

            finish:
            result.Cleared = profile.ArenaCleared >= levels.Count;
            result.ClearedLevels = profile.ArenaCleared;
            result.FinalGold = profile.Gold;
            result.AverageTeamLevel = profile.TeamAverageLevel;
            result.FinalTier = BattleMath.TierForArenaLevel(profile.ArenaCleared);
            result.FinalTeam = DescribeTeam(profile);
            return result;
        }

        /// <summary>Один бой в Подполье (для контракта и прокачки после поражения).</summary>
        static void Grind(PlayerProfile profile, Strategy strategy, Result result, ref int guard)
        {
            if (guard >= MaxBattlesPerRun) return;
            var participants = profile.GetTeamAlive();
            if (participants.Count == 0) return;

            int count;
            int enemyLevel;
            float multiplier;
            string name;
            AnimalTier tier;
            BattleMath.GetUndergroundSetup(profile, strategy.GrindDifficulty,
                out count, out enemyLevel, out multiplier, out name, out tier);

            var enemies = BattleMath.CreateTieredEnemies(count, enemyLevel, 1f, tier);
            result.Seconds += Fight(profile, participants, enemies, multiplier, false, result);
            guard++;

            if (result.LastBattleWon) profile.ApplyVetHeal();
            else profile.RestoreTeamFully();
        }

        /// <summary>
        /// Один бой: время, учёт статистики, награда. Возвращает длительность в секундах.
        /// Для Арены награда не начисляется сразу, а складывается в pendingArenaRewards.
        /// </summary>
        static float Fight(PlayerProfile profile, List<AnimalInstance> participants,
                           List<AnimalInstance> enemies, float multiplier, bool arena, Result result,
                           List<RewardInfo> pendingArenaRewards = null)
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
                if (engine.PlayerWon)
                {
                    result.UndergroundWins++;
                    profile.RecordUndergroundWin();
                }
            }

            if (engine.PlayerWon)
            {
                if (pendingArenaRewards != null)
                {
                    // Арена: награда выдаётся только после победы в серии.
                    pendingArenaRewards.Add(BattleMath.CalculateReward(profile, participants, enemies, multiplier));
                }
                else
                {
                    var reward = BattleMath.Award(profile, participants, enemies, multiplier);
                    if (reward != null) result.GoldEarned += reward.Gold;
                }
            }
            return seconds;
        }

        // --- Экономика и состав ---

        static void ShopAndPrepare(PlayerProfile profile, Strategy strategy, AnimalCategory[] composition,
                                   Result result, int battleIndex)
        {
            // 1. Сначала минимальный отряд, затем постепенно расширяем Стойло.
            int target = Mathf.Min(strategy.TargetTeamSize, GameConfig.TeamSlots);
            BuyBuilding(profile, FarmBuilding.Stable, Mathf.Min(3, target), 0, result, battleIndex);
            BuyTierAnimals(profile, composition, strategy.TargetTeamSize, result);
            BuyBuilding(profile, FarmBuilding.Stable, Mathf.Min(4, target), 0, result, battleIndex);
            BuyTierAnimals(profile, composition, strategy.TargetTeamSize, result);
            BuyBuilding(profile, FarmBuilding.Stable, target, 0, result, battleIndex);
            BuyTierAnimals(profile, composition, strategy.TargetTeamSize, result);

            // 2. Питомник определяет уровень, с которым приходят животные нового статуса.
            BuyBuilding(profile, FarmBuilding.Kennel, FarmBuildingInfo.MaxLevel, 0, result, battleIndex);
            BuyTierAnimals(profile, composition, strategy.TargetTeamSize, result);

            // 3. Остальные здания — после отряда.
            BuyBuilding(profile, FarmBuilding.School, FarmBuildingInfo.MaxLevel, 300, result, battleIndex);
            BuyBuilding(profile, FarmBuilding.Vet, FarmBuildingInfo.MaxLevel, 300, result, battleIndex);

            AssignBestTeam(profile, strategy.TargetTeamSize);
        }

        /// <summary>
        /// Докупает животных текущего статуса (его задаёт прогресс Арены) под состав тактики.
        /// Новый статус сначала может быть слабее прокачанного старого — отряд всё равно
        /// ставит его в бой, чтобы он получил опыт, иначе апгрейд никогда не окупится.
        /// </summary>
        static void BuyTierAnimals(PlayerProfile profile, AnimalCategory[] composition, int teamSize, Result result)
        {
            AnimalTier tier = BattleMath.TierForArenaLevel(profile.ArenaCleared);
            int limit = Mathf.Min(teamSize, profile.TeamCapacity);
            if (limit <= 0) return;

            // Устаревших (ниже текущего статуса) продаём, как только они вытеснены из отряда.
            SellOutdated(profile, tier);

            var wanted = new List<AnimalDefinition>();
            for (int i = 0; i < limit; i++)
            {
                var def = AnimalDatabase.Get(composition[i % composition.Length], tier);
                if (def != null) wanted.Add(def);
            }

            var owned = new Dictionary<string, int>();
            foreach (var animal in profile.AllOwned)
            {
                if (animal == null || animal.Def == null) continue;
                int n;
                owned.TryGetValue(animal.Def.Id, out n);
                owned[animal.Def.Id] = n + 1;
            }

            var claimed = new Dictionary<string, int>();
            for (int i = 0; i < wanted.Count; i++)
            {
                var def = wanted[i];
                int claim;
                claimed.TryGetValue(def.Id, out claim);
                claim++;
                claimed[def.Id] = claim;

                int have;
                owned.TryGetValue(def.Id, out have);
                if (have >= claim) continue;
                if (profile.Gold < def.Price) continue;
                if (!EnsureStorageSpace(profile, tier)) break;

                profile.Gold -= def.Price;
                profile.AddToStorage(AnimalInstance.CreateForPlayer(def, profile.ShopAnimalLevel));
                if (result != null) result.GoldSpentAnimals += def.Price;
            }
        }

        static void SellOutdated(PlayerProfile profile, AnimalTier tier)
        {
            for (int i = 0; i < profile.Storage.Length; i++)
            {
                var animal = profile.Storage[i];
                if (animal == null || animal.Def.IsUnique) continue;
                if (animal.Def.Tier >= tier) continue;
                profile.SellAnimal(new SlotRef(SlotKind.Storage, i));
            }
        }

        static bool EnsureStorageSpace(PlayerProfile profile, AnimalTier tier)
        {
            if (profile.HasStorageSpace) return true;

            // Сначала старые статусы, затем любого слабейшего — но не последнего зверя.
            if (SellWeakest(profile, tier, true)) return true;
            return SellWeakest(profile, tier, false);
        }

        static bool SellWeakest(PlayerProfile profile, AnimalTier tier, bool belowTierOnly)
        {
            AnimalInstance weakest = null;
            SlotRef slot = default(SlotRef);

            for (int i = 0; i < profile.Storage.Length; i++)
            {
                var animal = profile.Storage[i];
                if (animal == null || animal.Def.IsUnique) continue;
                if (belowTierOnly && animal.Def.Tier >= tier) continue;
                if (weakest == null || IsWeaker(animal, weakest)) { weakest = animal; slot = new SlotRef(SlotKind.Storage, i); }
            }
            for (int i = 0; i < profile.Team.Length; i++)
            {
                var animal = profile.Team[i];
                if (animal == null || animal.Def.IsUnique) continue;
                if (belowTierOnly && animal.Def.Tier >= tier) continue;
                if (weakest == null || IsWeaker(animal, weakest)) { weakest = animal; slot = new SlotRef(SlotKind.Team, i); }
            }

            if (weakest == null) return false;
            if (profile.OwnedCount <= 1) return false;
            return profile.SellAnimal(slot) > 0;
        }

        static bool IsWeaker(AnimalInstance a, AnimalInstance b)
        {
            if (a.Def.Tier != b.Def.Tier) return a.Def.Tier < b.Def.Tier;
            return EffectivePower(a) < EffectivePower(b);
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

        static float EffectivePower(AnimalInstance animal)
        {
            return animal.Stats.Power;
        }

        /// <summary>Ставит в команду лучших по текущей силе (с учётом уровня).</summary>
        static void AssignBestTeam(PlayerProfile profile, int teamSize)
        {
            var all = new List<AnimalInstance>(profile.AllOwned);
            all.Sort(delegate(AnimalInstance a, AnimalInstance b)
            {
                // Живых ставим в отряд первыми, иначе ИИ выставляет мёртвых «сильных».
                if (a.IsAlive != b.IsAlive) return a.IsAlive ? -1 : 1;
                // Новый статус важнее текущей прокачки: его нужно водить в бой, чтобы догнать по уровню.
                if (a.Def.Tier != b.Def.Tier) return b.Def.Tier.CompareTo(a.Def.Tier);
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
                Make("Танки", 5, false, AnimalCategory.Tank),
                Make("Быстрые", 5, false, AnimalCategory.Fast),
                Make("Тяжёлые", 5, false, AnimalCategory.Heavy),
                Make("Склизкие", 5, false, AnimalCategory.Slimy),
                Make("Микс", 5, false, AnimalCategory.Tank, AnimalCategory.Fast,
                    AnimalCategory.Heavy, AnimalCategory.Slimy),
                MakeNoContracts("Микс без контракта", 5, AnimalCategory.Tank, AnimalCategory.Fast,
                    AnimalCategory.Heavy, AnimalCategory.Slimy),
                Make("Разгон на дешёвых", 5, false, AnimalCategory.Tank, AnimalCategory.Heavy,
                    AnimalCategory.Tank, AnimalCategory.Slimy, AnimalCategory.Fast),
                Make("Бюджет", 5, false, AnimalCategory.Slimy, AnimalCategory.Tank,
                    AnimalCategory.Slimy, AnimalCategory.Tank, AnimalCategory.Fast),
                MakeNoContracts("Соло (1 зверь)", 1, AnimalCategory.Tank),
                MakeRandom("Случайные", 5)
            };
        }

        static Strategy Make(string name, int teamSize, bool noContracts, params AnimalCategory[] composition)
        {
            var strategy = new Strategy
            {
                Name = name,
                TargetTeamSize = teamSize,
                Composition = composition,
                UseContracts = !noContracts
            };
            return strategy;
        }

        static Strategy MakeNoContracts(string name, int teamSize, params AnimalCategory[] composition)
        {
            var strategy = Make(name, teamSize, true, composition);
            strategy.UseContracts = false;
            return strategy;
        }

        static Strategy MakeRandom(string name, int teamSize)
        {
            return new Strategy
            {
                Name = name,
                TargetTeamSize = teamSize,
                RandomComposition = true,
                UseContracts = false
            };
        }
    }
}
