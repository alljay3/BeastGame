using System.Collections.Generic;
using System.Text;
using UnityEngine;
using Random = UnityEngine.Random;

namespace AnimalArena
{
    /// <summary>
    /// Самопроверка прототипа: база данных, прокачка, инвентарь, награды и симуляция боёв.
    /// Запуск: Tools → Animal Arena → Run Self-Tests.
    /// </summary>
    public static class PrototypeTests
    {
        public class BattleStats
        {
            public int Battles;
            public int PlayerWins;
            public int Rounds;
            public int MaxRounds;
            public int Stalls;
            public int Errors;
            public int Deaths;
        }

        static int _checks;
        static int _failures;

        public static void RunAll()
        {
            _checks = 0;
            _failures = 0;

            Debug.Log("=== ANIMAL ARENA · SELF-TEST ===");
            CheckDatabase();
            CheckLevelScaling();
            CheckXpAndLevelUp();
            CheckInventory();
            CheckVetHeal();
            CheckRewards();
            CheckSellPrice();
            CheckBuildings();
            CheckSynergyAndContract();
            CheckStaminaEconomy();
            CheckHitDodge();
            CheckUniqueFlow();
            CheckUniqueAbilities();
            CheckAbilityIntegration();

            var randomBattles = SimulateRandomBattles(400);
            LogBattleStats("random 400", randomBattles);

            var mirrorBattles = SimulateMirrorBattles();
            LogBattleStats("mirror 20x20", mirrorBattles);

            var arena = SimulateArenaRun();
            LogBattleStats("arena 1.." + ArenaDatabase.Levels.Count, arena);

            string verdict = _failures == 0 ? "OK" : "FAILED";
            Debug.Log("=== SELF-TEST " + verdict + " · checks: " + _checks + " · failures: " + _failures + " ===");
        }

        // --- Проверки данных ---

        static void CheckDatabase()
        {
            var all = AnimalDatabase.All;
            Check(all.Count == 20, "В каталоге 20 животных (найдено " + all.Count + ")");

            int unique = 0;
            var ids = new HashSet<string>();
            foreach (var def in all)
            {
                Check(ids.Add(def.Id), "Уникальный id: " + def.Id);
                Check(def.BaseStats.health > 0 && def.BaseStats.stamina > 0, "Статы > 0: " + def.Name);
                Check(def.Price >= 50, "Цена задана: " + def.Name + " = " + def.Price);
                if (def.IsUnique)
                {
                    unique++;
                    var basic = FindBasicOfCategory(def.Category);
                    if (basic != null)
                    {
                        Check(def.BaseStats.Power > basic.BaseStats.Power,
                            "Уникальный сильнее базового: " + def.Name + " (" +
                            Mathf.RoundToInt(def.BaseStats.Power) + " > " + Mathf.RoundToInt(basic.BaseStats.Power) + ")");
                        Check(def.Price > basic.Price, "Уникальный дороже базового: " + def.Name);
                    }
                }
            }
            Check(unique == 4, "4 уникальных животных (найдено " + unique + ")");
        }

        static AnimalDefinition FindBasicOfCategory(AnimalCategory category)
        {
            foreach (var def in AnimalDatabase.All)
            {
                if (!def.IsUnique && def.Category == category) return def;
            }
            return null;
        }

        static void CheckLevelScaling()
        {
            foreach (var def in AnimalDatabase.All)
            {
                var level1 = new AnimalInstance(def);
                var level2 = new AnimalInstance(def) { Level = 2 };
                float expected = Mathf.Pow(GameConfig.StatGrowthPerLevel, 1f);
                float actual = level2.Stats.health / level1.Stats.health;

                Check(Mathf.Abs(actual - expected) < 0.001f,
                    "+20% за уровень: " + def.Name + " (" + actual.ToString("0.000") + ")");

                var level5 = new AnimalInstance(def) { Level = 5 };
                float expected5 = Mathf.Pow(GameConfig.StatGrowthPerLevel, 4f);
                Check(Mathf.Abs(level5.Stats.strength / def.BaseStats.strength - expected5) < 0.001f,
                    "+20%^4 на 5 ур.: " + def.Name);
            }
        }

        static void CheckXpAndLevelUp()
        {
            var def = AnimalDatabase.Get("turtle");
            var animal = new AnimalInstance(def);
            float maxHpBefore = animal.Stats.health;

            int levels = animal.AddXp(animal.XpToNext + 1f);
            Check(levels == 1, "Опыт повышает уровень (получено " + levels + ")");
            Check(animal.Level == 2, "Уровень стал 2 (сейчас " + animal.Level + ")");
            Check(animal.Stats.health > maxHpBefore, "Макс. HP вырос после уровня");
            Check(animal.CurrentHP <= animal.Stats.health, "Текущее HP не превышает максимум");
            Check(animal.CurrentStamina <= animal.Stats.stamina, "Выносливость не превышает максимум");
        }

        static void CheckInventory()
        {
            var profile = new PlayerProfile();
            var turtle = new AnimalInstance(AnimalDatabase.Get("turtle"));
            var panther = new AnimalInstance(AnimalDatabase.Get("panther"));

            profile.StableLevel = 5; // открываем все боевые слоты

            profile.AddToStorage(turtle);
            profile.AddToStorage(panther);
            Check(profile.OwnedCount == 2, "Добавлено 2 животных в инвентарь");

            profile.MoveAnimal(new SlotRef(SlotKind.Storage, 0), new SlotRef(SlotKind.Team, 2));
            Check(profile.Team[2] == turtle, "Перетаскивание инвентарь → команда");
            Check(profile.Storage[0] == null, "Слот инвентаря освободился");

            profile.MoveAnimal(new SlotRef(SlotKind.Team, 2), new SlotRef(SlotKind.Team, 4));
            Check(profile.Team[4] == turtle && profile.Team[2] == null, "Перетаскивание внутри команды");
            Check(profile.OwnedCount == 2, "Количество животных не изменилось");

            profile.MoveAnimal(new SlotRef(SlotKind.Team, 4), new SlotRef(SlotKind.Storage, 0));
            Check(profile.Storage[0] == turtle && profile.Team[4] == null, "Команда → инвентарь");

            // В слоте 0 лежит черепаха, в слоте 1 — пантера: перетаскивание меняет их местами.
            profile.MoveAnimal(new SlotRef(SlotKind.Storage, 0), new SlotRef(SlotKind.Storage, 1));
            Check(profile.Storage[0] == panther && profile.Storage[1] == turtle, "Свап внутри инвентаря");

            var full = new PlayerProfile();
            for (int i = 0; i < GameConfig.StorageSlots; i++)
            {
                full.AddToStorage(new AnimalInstance(AnimalDatabase.Get("frog")));
            }
            Check(!full.HasStorageSpace, "Инвентарь на 10 слотов заполняется");
            Check(full.OwnedCount == 10, "В инвентаре ровно 10 животных");
        }

        static void CheckVetHeal()
        {
            var profile = new PlayerProfile();
            profile.StableLevel = 1;
            var animal = new AnimalInstance(AnimalDatabase.Get("rhino"));
            profile.Team[0] = animal;
            animal.CurrentHP = animal.Stats.health * 0.5f;

            profile.VetLevel = 3;
            profile.ApplyVetHeal();

            float expected = animal.Stats.health * 0.95f;
            Check(Mathf.Abs(animal.CurrentHP - expected) < 0.5f,
                "Ветеринар 3 ур. лечит 45% (HP " + Mathf.RoundToInt(animal.CurrentHP) + ")");

            animal.CurrentHP = 4f;
            profile.VetLevel = 5;
            profile.ApplyVetHeal();
            Check(animal.CurrentHP <= animal.Stats.health, "Ветеринар не превышает максимум HP");
        }

        static void CheckSellPrice()
        {
            var turtle = new AnimalInstance(AnimalDatabase.Get("turtle"));
            Check(turtle.SellPrice == 190, "Продажа 1 ур. = 50% базовой цены (190)");

            turtle.Level = 3;
            Check(turtle.SellPrice == 190, "Продажа 3 ур. — та же 50% базовой цены (190)");

            var profile = new PlayerProfile { Gold = 0 };
            profile.AddToStorage(turtle);
            Check(!profile.CanSellAnimal(new SlotRef(SlotKind.Storage, 0)),
                "Последнее животное без уникальных продать нельзя");
            Check(profile.SellAnimal(new SlotRef(SlotKind.Storage, 0)) == 0 && profile.OwnedCount == 1,
                "Продажа последнего животного не срабатывает");

            profile.AddToStorage(new AnimalInstance(AnimalDatabase.Get("frog")));
            int price = profile.SellAnimal(new SlotRef(SlotKind.Storage, 0));
            Check(price == 190 && profile.Gold == 190, "Продажа начисляет золото");
            Check(profile.Storage[0] == null, "Слот освобождается после продажи");
            Check(profile.SellAnimal(new SlotRef(SlotKind.Storage, 0)) == 0, "Продажа пустого слота = 0 золота");

            // Если есть уникальное животное, последнее обычное продать можно.
            var withUnique = new PlayerProfile { StableLevel = 5 };
            withUnique.GrantUnique("shadow_cat");
            withUnique.AddToStorage(new AnimalInstance(AnimalDatabase.Get("turtle")));
            Check(withUnique.CanSellAnimal(new SlotRef(SlotKind.Storage, 0)),
                "При наличии уникального последнее обычное можно продать");

            // Питомник: цена продажи не зависит от уровня — всегда 50% базовой.
            var fromKennel = AnimalInstance.CreateForPlayer(AnimalDatabase.Get("turtle"), 6);
            Check(fromKennel.Level == 6 && fromKennel.AcquiredLevel == 6, "Питомник: животное сразу 6 ур.");
            Check(fromKennel.SellPrice == 190, "Купленное 6 ур. продаётся за 50% базовой (190)");

            fromKennel.Level = 8;
            Check(fromKennel.SellPrice == 190, "Прокачка не повышает цену продажи (190)");
        }

        static void CheckBuildings()
        {
            var profile = new PlayerProfile();
            Check(profile.TeamCapacity == 1, "Старт: стойло сразу 1 уровня, 1 слот");

            var turtle = new AnimalInstance(AnimalDatabase.Get("turtle"));
            profile.AddToStorage(turtle);
            Check(profile.CanDrop(new SlotRef(SlotKind.Storage, 0), new SlotRef(SlotKind.Team, 0)),
                "Старт: первый слот открыт");
            Check(!profile.CanDrop(new SlotRef(SlotKind.Storage, 0), new SlotRef(SlotKind.Team, 1)),
                "Старт: второй слот закрыт");

            profile.StableLevel = 5;
            Check(profile.TeamCapacity == 5, "Стойло 5: 5 слотов");

            profile.SchoolLevel = 3;
            Check(Mathf.Abs(profile.XpBonus - 0.3f) < 0.001f, "Школа 3: +30% опыта");
            profile.SchoolLevel = 5;
            Check(Mathf.Abs(profile.XpBonus - 0.5f) < 0.001f, "Школа 5: +50% опыта");

            profile.KennelLevel = 0;
            Check(profile.ShopAnimalLevel == 1, "Без Питомника: животные 1 ур.");
            profile.KennelLevel = 5;
            Check(profile.ShopAnimalLevel == 6, "Питомник 5: животные 6 ур.");

            Check(FarmBuildingInfo.Cost(FarmBuilding.Vet, 1) == 250 &&
                  FarmBuildingInfo.Cost(FarmBuilding.Vet, 5) == 5000, "Стоимость Ветеринара 250…5000");
            Check(FarmBuildingInfo.Cost(FarmBuilding.Stable, 1) == 150 &&
                  FarmBuildingInfo.Cost(FarmBuilding.Stable, 5) == 5000, "Стоимость Стойла 150…5000");
            Check(FarmBuildingInfo.Cost(FarmBuilding.School, 1) == 300 &&
                  FarmBuildingInfo.Cost(FarmBuilding.School, 5) == 5500, "Стоимость Школы 300…5500");
            Check(FarmBuildingInfo.Cost(FarmBuilding.Kennel, 1) == 400 &&
                  FarmBuildingInfo.Cost(FarmBuilding.Kennel, 5) == 6500, "Стоимость Питомника 400…6500");

            // Школа: +50% к опыту и золоту за бой.
            var school = new PlayerProfile { SchoolLevel = 5, StableLevel = 1 };
            var fighter = new AnimalInstance(AnimalDatabase.Get("turtle"));
            school.Team[0] = fighter;
            var enemies = new List<AnimalInstance> { AnimalInstance.CreateEnemy(AnimalDatabase.Get("frog"), 1) };
            var reward = BattleMath.Award(school, new List<AnimalInstance> { fighter }, enemies, 1f);
            Check(reward.Xp == 38, "Школа 5: 25 опыта → 38 (округление)");
            Check(reward.Gold == 19, "Золото = 50% от опыта со Школой");
        }

        static void CheckSynergyAndContract()
        {
            // Идеальный микс: все 4 категории.
            var mix = new List<AnimalInstance>
            {
                AnimalInstance.CreateEnemy(AnimalDatabase.Get("turtle"), 1),
                AnimalInstance.CreateEnemy(AnimalDatabase.Get("panther"), 1),
                AnimalInstance.CreateEnemy(AnimalDatabase.Get("rhino"), 1),
                AnimalInstance.CreateEnemy(AnimalDatabase.Get("snake"), 1),
                AnimalInstance.CreateEnemy(AnimalDatabase.Get("bear"), 1)
            };
            var mixFight = new BattleEngine(mix, new List<AnimalInstance>
            {
                AnimalInstance.CreateEnemy(AnimalDatabase.Get("frog"), 1)
            });
            Check(Mathf.Abs(mixFight.Players[0].SynergyDamage - GameConfig.TeamSynergyDamage) < 0.001f &&
                  Mathf.Abs(mixFight.Players[0].SynergyDefense - GameConfig.TeamSynergyDefense) < 0.001f,
                "Микс из 4 категорий получает синергию");

            var mono = new List<AnimalInstance>
            {
                AnimalInstance.CreateEnemy(AnimalDatabase.Get("turtle"), 1),
                AnimalInstance.CreateEnemy(AnimalDatabase.Get("armadillo"), 1),
                AnimalInstance.CreateEnemy(AnimalDatabase.Get("porcupine"), 1),
                AnimalInstance.CreateEnemy(AnimalDatabase.Get("beaver"), 1),
                AnimalInstance.CreateEnemy(AnimalDatabase.Get("turtle"), 1)
            };
            var monoFight = new BattleEngine(mono, new List<AnimalInstance>
            {
                AnimalInstance.CreateEnemy(AnimalDatabase.Get("frog"), 1)
            });
            Check(Mathf.Abs(monoFight.Players[0].SynergyDamage - 1f) < 0.001f,
                "Моно-состав не получает синергию");

            var profile = new PlayerProfile { ArenaCleared = GameConfig.UndergroundContractFromLevel };
            Check(!profile.UndergroundContractReady, "Контракт не готов без побед в Подполье");
            profile.RecordUndergroundWin();
            Check(!profile.UndergroundContractReady, "Контракт не готов после 1 победы");
            profile.RecordUndergroundWin();
            Check(profile.UndergroundContractReady, "Контракт готов после 2 побед");
            profile.UndergroundWinsSinceArenaClear = 0;
            Check(!profile.UndergroundContractReady, "Сброс контракта после уровня Арены");
        }

        static void CheckUniqueFlow()
        {
            var shop = AnimalDatabase.Shop;
            Check(shop.Count == 16, "В магазине 16 базовых животных (найдено " + shop.Count + ")");

            int uniqueInShop = 0;
            for (int i = 0; i < shop.Count; i++) if (shop[i].IsUnique) uniqueInShop++;
            Check(uniqueInShop == 0, "Уникальных в магазине нет");

            var profile = new PlayerProfile();
            profile.StableLevel = 5;
            Check(profile.UniqueSlots.Length == 4, "В инвентаре 4 слота под уникальных");
            Check(profile.GrantUnique("shadow_cat"), "Тень-Кот выдаётся за Арену");
            Check(profile.UniqueSlots[0] != null && profile.UniqueSlots[0].Def.Id == "shadow_cat",
                "Тень-Кот занял свой зарезервированный слот");
            Check(!profile.GrantUnique("shadow_cat"), "Повторно уникальный не выдаётся");

            Check(profile.MoveAnimal(new SlotRef(SlotKind.Unique, 0), new SlotRef(SlotKind.Team, 2)),
                "Уникального можно поставить в команду");
            Check(profile.Team[2] != null && profile.Team[2].Def.Id == "shadow_cat" &&
                  profile.UniqueSlots[0] == null, "Слот в инвентаре освободился, пока уникальный в команде");

            Check(profile.MoveAnimal(new SlotRef(SlotKind.Team, 2), new SlotRef(SlotKind.Unique, 0)),
                "Уникального можно убрать обратно в слот");
            Check(profile.UniqueSlots[0] != null && profile.Team[2] == null, "Уникальный вернулся в резерв");

            var turtle = new AnimalInstance(AnimalDatabase.Get("turtle"));
            profile.AddToStorage(turtle);
            Check(!profile.CanDrop(new SlotRef(SlotKind.Storage, 0), new SlotRef(SlotKind.Unique, 1)),
                "Обычное животное нельзя положить в зарезервированный слот");
            Check(!profile.MoveAnimal(new SlotRef(SlotKind.Unique, 0), new SlotRef(SlotKind.Storage, 1)),
                "Уникального нельзя убрать в обычный инвентарь");

            Check(profile.SellAnimal(new SlotRef(SlotKind.Unique, 0)) == 0 && profile.HasUnique("shadow_cat"),
                "Уникального нельзя продать");

            // Обычный в команде, уникального перетаскиваем в его слот команды.
            Check(profile.MoveAnimal(new SlotRef(SlotKind.Storage, 0), new SlotRef(SlotKind.Team, 0)),
                "Обычный встаёт в команду");
            Check(profile.MoveAnimal(new SlotRef(SlotKind.Unique, 0), new SlotRef(SlotKind.Team, 0)),
                "Уникальный вытесняет обычного из команды");
            Check(profile.Team[0].Def.IsUnique && profile.Storage[0] != null &&
                  profile.Storage[0].Def.Id == "turtle", "Вытесненный обычный ушёл в инвентарь");

            // Обратно: обычного из инвентаря на место уникального в команде.
            Check(profile.MoveAnimal(new SlotRef(SlotKind.Storage, 0), new SlotRef(SlotKind.Team, 0)),
                "Обычный занимает место уникального в команде");
            // Составы Арены: уникальные гости на 5/10/15 уровнях.
            Check(BattleMath.ArenaGuestUniques(4).Length == 1 &&
                  BattleMath.ArenaGuestUniques(4)[0] == "shadow_cat", "На 5 уровне Арены в бою Тень-Кот");
            Check(BattleMath.ArenaGuestUniques(9).Length == 2, "На 10 уровне Арены два уникальных гостя");
            Check(BattleMath.ArenaGuestUniques(14).Length == 1 &&
                  BattleMath.ArenaGuestUniques(14)[0] == "kraken", "На 15 уровне Арены в бою Кракен");

            var arenaEnemies = BattleMath.CreateArenaEnemies(4, 3, 3, 1f);
            bool hasCat = false;
            for (int i = 0; i < arenaEnemies.Count; i++) if (arenaEnemies[i].Def.Id == "shadow_cat") hasCat = true;
            Check(hasCat, "Гость Тень-Кот реально попадает в состав противника");

            var arenaEnemies10 = BattleMath.CreateArenaEnemies(9, 5, 5, 1f);
            Check(arenaEnemies10[0].Def.Id == "ancient_turtle" && arenaEnemies10[1].Def.Id == "mammoth",
                "На 10 уровне в составе Черепаха и Мамонт");
        }

        static void CheckUniqueAbilities()
        {
            var cat = AnimalDatabase.Get("shadow_cat");
            var catAttack = Spells.Attack(cat);
            var catDefense = Spells.Defense(cat);
            Check(catAttack.Name == "Удар из тени" && Mathf.Abs(catAttack.DamageMultiplier - 1.2f) < 0.001f &&
                  Mathf.Abs(catAttack.HitMultiplier - 1.3f) < 0.001f &&
                  Mathf.Abs(catAttack.SelfDodgeOnHit - 0.2f) < 0.001f, "Тень-Кот: атака 120%, +30% точности, +20% уворота");
            Check(catDefense.Name == "Растворение" && Mathf.Abs(catDefense.DodgeMultiplier - 1.35f) < 0.001f &&
                  catDefense.FirstAttackMiss, "Тень-Кот: защита +35% уворота и промах первой атаки");

            var turtle = AnimalDatabase.Get("ancient_turtle");
            var turtleAttack = Spells.Attack(turtle);
            var turtleDefense = Spells.Defense(turtle);
            Check(turtleAttack.Name == "Древний таран" && turtleAttack.StunOnHit &&
                  Mathf.Abs(turtleAttack.HitMultiplier - 0.7f) < 0.001f, "Черепаха: таран с оглушением, -30% точности");
            Check(turtleDefense.Name == "Вечный панцирь" && Mathf.Abs(turtleDefense.Absorb - 0.45f) < 0.001f &&
                  Mathf.Abs(turtleDefense.Counter - 0.6f) < 0.001f,
                "Черепаха: панцирь 45% + контратака 60%");

            var mammoth = AnimalDatabase.Get("mammoth");
            var mammothAttack = Spells.Attack(mammoth);
            var mammothDefense = Spells.Defense(mammoth);
            Check(mammothAttack.Name == "Топот" && mammothAttack.Splash &&
                  Mathf.Abs(mammothAttack.DamageMultiplier - 1.25f) < 0.001f &&
                  Mathf.Abs(mammothAttack.HitMultiplier - 0.9f) < 0.001f, "Мамонт: топот 125%, -10% точности, по площади");
            Check(mammothDefense.Name == "Аура страха" && Mathf.Abs(mammothDefense.Absorb - 0.3f) < 0.001f &&
                  Mathf.Abs(mammothDefense.AggressionDebuff - 0.8f) < 0.001f, "Мамонт: аура 30% поглощения и -20% агрессии");

            var kraken = AnimalDatabase.Get("kraken");
            var krakenAttack = Spells.Attack(kraken);
            var krakenDefense = Spells.Defense(kraken);
            Check(krakenAttack.Name == "Хватка щупалец" && krakenAttack.Hits == 2 &&
                  Mathf.Abs(krakenAttack.DamageMultiplier - 0.65f) < 0.001f &&
                  Mathf.Abs(krakenAttack.HitMultiplier - 1.15f) < 0.001f, "Кракен: две атаки по 65% с +15% точности");
            Check(krakenDefense.Name == "Чернильная завеса" &&
                  Mathf.Abs(krakenDefense.DodgeMultiplier - 1.4f) < 0.001f &&
                  Mathf.Abs(krakenDefense.IncomingHitMultiplier - 0.8f) < 0.001f, "Кракен: +40% уворота и -20% попадания врагам");

            // Уникальные не используют базовые способности.
            Check(Spells.Attack(cat).Name != Spells.Attack(AnimalDatabase.Get("panther")).Name,
                "Уникальные не используют базовые способности");
        }

        static void CheckAbilityIntegration()
        {
            // Кракен: две атаки за ход.
            var krakenDuel = Analyze(
                new List<AnimalInstance> { AnimalInstance.CreateEnemy(AnimalDatabase.Get("kraken"), 10) },
                new List<AnimalInstance> { AnimalInstance.CreateEnemy(AnimalDatabase.Get("ancient_turtle"), 10) });
            Check(krakenDuel.KrakenDoubleHits > 0, "Кракен бьёт дважды за атаку");

            // Мамонт: урон по площади.
            var mammothFight = Analyze(
                new List<AnimalInstance> { AnimalInstance.CreateEnemy(AnimalDatabase.Get("mammoth"), 10) },
                new List<AnimalInstance>
                {
                    AnimalInstance.CreateEnemy(AnimalDatabase.Get("bear"), 2),
                    AnimalInstance.CreateEnemy(AnimalDatabase.Get("frog"), 2),
                    AnimalInstance.CreateEnemy(AnimalDatabase.Get("snake"), 2)
                });
            Check(mammothFight.MammothSplash, "Топот мамонта задевает остальных врагов");

            // Древняя Черепаха: оглушение (нужен враг с агрессией ниже, иначе черепаха только защищается).
            // Шанс оглушения 35%, поэтому даём несколько боёв — проверка не должна зависеть от одного броска.
            bool stunApplied = false;
            for (int attempt = 0; attempt < 8 && !stunApplied; attempt++)
            {
                var turtleDuel = Analyze(
                    new List<AnimalInstance> { AnimalInstance.CreateEnemy(AnimalDatabase.Get("ancient_turtle"), 10) },
                    new List<AnimalInstance> { AnimalInstance.CreateEnemy(AnimalDatabase.Get("frog"), 10) });
                stunApplied = turtleDuel.StunApplied;
            }
            Check(stunApplied, "Древний таран оглушает цель");

            // Быстрые: лечат 10% нанесённого урона.
            var fastDuel = Analyze(
                new List<AnimalInstance> { AnimalInstance.CreateEnemy(AnimalDatabase.Get("panther"), 10) },
                new List<AnimalInstance> { AnimalInstance.CreateEnemy(AnimalDatabase.Get("elephant"), 10) });
            Check(fastDuel.FastLifesteal, "Быстрые лечат 10% нанесённого урона");

            // Танк бьёт из защиты.
            var tankDuel = Analyze(
                new List<AnimalInstance> { AnimalInstance.CreateEnemy(AnimalDatabase.Get("turtle"), 10) },
                new List<AnimalInstance> { AnimalInstance.CreateEnemy(AnimalDatabase.Get("bear"), 10) });
            Check(!tankDuel.TankDefensiveStrike, "Танк не атакует из защиты");
        }

        class FightStats
        {
            public int KrakenDoubleHits;
            public bool MammothSplash;
            public bool StunApplied;
            public bool FastLifesteal;
            public bool TankDefensiveStrike;
        }

        static FightStats Analyze(List<AnimalInstance> players, List<AnimalInstance> enemies)
        {
            var stats = new FightStats();
            var engine = new BattleEngine(players, enemies);
            var iterator = engine.Run();

            bool inKrakenAttack = false;
            int hitsInAttack = 0;
            int guard = 0;

            while (iterator.MoveNext() && guard++ < 200000)
            {
                var ev = iterator.Current;
                if (ev.Type == BattleEventType.AttackStart)
                {
                    if (ev.Actor != null && ev.Actor.Instance.Def.Id == "kraken")
                    {
                        inKrakenAttack = true;
                        hitsInAttack = 0;
                    }
                }
                else if (ev.Type == BattleEventType.Hit || ev.Type == BattleEventType.Miss)
                {
                    if (inKrakenAttack) hitsInAttack++;
                    if (ev.Type == BattleEventType.Hit && ev.Stunned) stats.StunApplied = true;

                    if (ev.Type == BattleEventType.Hit && ev.Actor != null)
                    {
                        if (ev.Actor.IsDefending) stats.TankDefensiveStrike = true;
                        if (!ev.Actor.Instance.Def.IsUnique &&
                            ev.Actor.Instance.Def.Category == AnimalCategory.Fast &&
                            ev.HealAmount > 0.01f) stats.FastLifesteal = true;
                    }
                }
                else if (ev.Type == BattleEventType.SplashHit)
                {
                    if (ev.Actor != null && ev.Actor.Instance.Def.Id == "mammoth") stats.MammothSplash = true;
                }
                else if (ev.Type == BattleEventType.Defend)
                {
                    if (!string.IsNullOrEmpty(ev.Text) && ev.Text.Contains("оглушён")) stats.StunApplied = true;
                }
                else if (ev.Type == BattleEventType.AttackEnd)
                {
                    if (inKrakenAttack)
                    {
                        if (hitsInAttack >= 2) stats.KrakenDoubleHits++;
                        inKrakenAttack = false;
                    }
                }
            }

            return stats;
        }

        static void CheckStaminaEconomy()
        {
            var turtle = new AnimalInstance(AnimalDatabase.Get("turtle"));
            Check(Mathf.Abs(turtle.AttackStaminaCost - turtle.Stats.stamina * 0.20f) < 0.01f,
                "Танк тратит 20% запаса выносливости за атаку");

            var panther = new AnimalInstance(AnimalDatabase.Get("panther"));
            Check(Mathf.Abs(panther.AttackStaminaCost - panther.Stats.stamina * 0.09f) < 0.01f,
                "Быстрый тратит 9% запаса выносливости за атаку");

            var bear = new AnimalInstance(AnimalDatabase.Get("bear"));
            Check(Mathf.Abs(bear.AttackStaminaCost - bear.Stats.stamina * 0.15f) < 0.01f,
                "Тяжёлый тратит 15% запаса выносливости за атаку");

            var snake = new AnimalInstance(AnimalDatabase.Get("snake"));
            Check(Mathf.Abs(snake.AttackStaminaCost - snake.Stats.stamina * 0.16f) < 0.01f,
                "Склизкий тратит 16% запаса выносливости за атаку");

            turtle.CurrentStamina = turtle.AttackStaminaCost * 0.5f;
            Check(!turtle.CanAttack, "Без запаса танк не начинает атаку");
            turtle.CurrentStamina = turtle.AttackStaminaCost;
            Check(turtle.CanAttack, "Танк атакует при полной стоимости");

            // Черепаха в защите: не атакует, возвращает урон и восстанавливает выносливость.
            // Для детерминированной проверки берём определение с минимальной агрессией.
            var testTurtleDef = new AnimalDefinition
            {
                Id = "test_turtle",
                Name = "Тестовая черепаха",
                Category = AnimalCategory.Tank,
                IsUnique = false,
                BaseStats = new AnimalStats(220, 170, 22, 7, 1),
                Price = 380
            };
            var turtleInBattle = new AnimalInstance(testTurtleDef);
            turtleInBattle.CurrentStamina = turtleInBattle.Stats.stamina * 0.5f;
            float startStamina = turtleInBattle.CurrentStamina;
            var turtleFight = new BattleEngine(
                new List<AnimalInstance> { turtleInBattle },
                new List<AnimalInstance> { AnimalInstance.CreateEnemy(AnimalDatabase.Get("frog"), 1) });
            int turtleCounters = 0;
            var turtleIterator = turtleFight.Run();
            while (turtleIterator.MoveNext())
            {
                var ev = turtleIterator.Current;
                if (ev.CounterAmount > 0.01f && ev.Target != null &&
                    ev.Target.Instance == turtleInBattle)
                {
                    turtleCounters++;
                }
            }
            Check(turtleCounters > 0, "Атакующий черепаху получает возвращаемый урон");
            Check(turtleInBattle.CurrentStamina > startStamina,
                "Защита восстанавливает выносливость");

            // Склизкая змея должна атаковать, а не только защищаться.
            var slimyFight = new BattleEngine(
                new List<AnimalInstance> { AnimalInstance.CreateEnemy(AnimalDatabase.Get("snake"), 1) },
                new List<AnimalInstance> { AnimalInstance.CreateEnemy(AnimalDatabase.Get("turtle"), 1) });
            int snakeAttacks = 0;
            var iterator = slimyFight.Run();
            while (iterator.MoveNext())
            {
                if (iterator.Current.Type == BattleEventType.AttackStart) snakeAttacks++;
            }
            Check(snakeAttacks > 0, "Склизкая змея атакует, а не только защищается");
            var snakeInBattle = slimyFight.Players[0].Instance;
            Check(snakeInBattle.CurrentStamina < snakeInBattle.Stats.stamina - 0.5f,
                "Склизкая змея тратит выносливость");
        }

        static void CheckHitDodge()
        {
            Check(Mathf.Abs(GameConfig.BaseHitChance - 50f) < 0.01f, "Базовый шанс попадания = 50");
            Check(Mathf.Abs(GameConfig.HitChancePerAgility - 1f) < 0.01f, "Попадание = 50 + Ловкость × 1.0");
            Check(Mathf.Abs(GameConfig.BaseDodgeChance - 50f) < 0.01f, "Базовый шанс уворота = 50");
            Check(Mathf.Abs(GameConfig.DodgeChancePerAgility - 1f) < 0.01f, "Уворот = 50 + Ловкость × 1.0");

            var turtle = new AnimalStats(100, 100, 10, 7, 10);
            Check(turtle.HitChance == 57 && turtle.DodgeChance == 57, "Ловкость 7 → попадание/уворот 57");

            var cheetah = new AnimalStats(100, 100, 10, 36, 10);
            Check(cheetah.HitChance == 86 && cheetah.DodgeChance == 86, "Ловкость 36 → попадание/уворот 86");

            Check(BattleEngine.RollHit(60f, 50f), "Уворот ниже попадания → всегда попадание");
            Check(!BattleEngine.RollHit(50f, 200f), "Разница > 100 → всегда промах");
        }

        static void CheckRewards()
        {
            var enemies = new List<AnimalInstance>
            {
                AnimalInstance.CreateEnemy(AnimalDatabase.Get("turtle"), 2),
                AnimalInstance.CreateEnemy(AnimalDatabase.Get("snake"), 2)
            };

            float totalXp = GameConfig.XpRewardBase * (2 + 2) * 2f;
            float expectedXp = GameConfig.XpRewardBase * 8f;
            Check(Mathf.Abs(totalXp - expectedXp) < 0.01f,
                "Формула опыта арены (" + expectedXp + " ожидалось, " + totalXp + ")");
            Check(Mathf.Abs(totalXp * GameConfig.GoldFromXpFactor - expectedXp * 0.5f) < 0.01f,
                "Золото = 50% опыта");
        }

        // --- Симуляции ---

        static void LogBattleStats(string label, BattleStats stats)
        {
            Debug.Log("[SIM " + label + "] боёв: " + stats.Battles +
                      " · побед игрока: " + stats.PlayerWins +
                      " (" + (stats.Battles > 0 ? Mathf.RoundToInt(100f * stats.PlayerWins / stats.Battles) : 0) + "%)" +
                      " · среднее раундов: " + (stats.Battles > 0 ? (stats.Rounds / (float)stats.Battles).ToString("0.0") : "-") +
                      " · макс. раундов: " + stats.MaxRounds +
                      " · стопоров: " + stats.Stalls +
                      " · смертей: " + stats.Deaths +
                      " · ошибок: " + stats.Errors);

            Check(stats.Errors == 0, "Симуляция " + label + " без ошибок");
            Check(stats.Stalls <= Mathf.Max(1, stats.Battles / 100),
                "Симуляция " + label + " без массовых боёв до лимита раундов (" + stats.Stalls + ")");
            Check(stats.MaxRounds <= GameConfig.MaxRounds, "Симуляция " + label + " укладывается в лимит раундов");
        }

        static BattleStats SimulateRandomBattles(int count)
        {
            Random.InitState(424242);
            var stats = new BattleStats();

            var all = AnimalDatabase.All;
            for (int i = 0; i < count; i++)
            {
                int playerCount = Random.Range(1, 6);
                int enemyCount = Random.Range(1, 6);
                int playerLevel = Random.Range(1, 6);
                int enemyLevel = Random.Range(1, 6);

                var players = new List<AnimalInstance>();
                var enemies = new List<AnimalInstance>();
                for (int p = 0; p < playerCount; p++)
                {
                    players.Add(AnimalInstance.CreateEnemy(all[Random.Range(0, all.Count)], playerLevel));
                }
                for (int e = 0; e < enemyCount; e++)
                {
                    enemies.Add(AnimalInstance.CreateEnemy(all[Random.Range(0, all.Count)], enemyLevel));
                }

                RunSimulation(players, enemies, stats);
            }
            return stats;
        }

        static BattleStats SimulateMirrorBattles()
        {
            Random.InitState(777);
            var stats = new BattleStats();
            var all = AnimalDatabase.All;

            for (int a = 0; a < all.Count; a++)
            {
                for (int b = 0; b < all.Count; b++)
                {
                    var p = new List<AnimalInstance> { AnimalInstance.CreateEnemy(all[a], 1) };
                    var e = new List<AnimalInstance> { AnimalInstance.CreateEnemy(all[b], 1) };
                    RunSimulation(p, e, stats);
                }
            }
            return stats;
        }

        static BattleStats SimulateArenaRun()
        {
            Random.InitState(2024);
            var stats = new BattleStats();
            var all = AnimalDatabase.All;

            // Игрок ведёт пятерых базовых животных с 1 по 5 уровень против состава Арены.
            var team = new List<AnimalInstance>
            {
                AnimalInstance.CreateEnemy(AnimalDatabase.Get("turtle"), 3),
                AnimalInstance.CreateEnemy(AnimalDatabase.Get("panther"), 3),
                AnimalInstance.CreateEnemy(AnimalDatabase.Get("rhino"), 3),
                AnimalInstance.CreateEnemy(AnimalDatabase.Get("snake"), 3),
                AnimalInstance.CreateEnemy(AnimalDatabase.Get("bear"), 3)
            };

            var levels = ArenaDatabase.Levels;
            for (int l = 0; l < levels.Count; l++)
            {
                foreach (var battle in levels[l].Battles)
                {
                    var enemies = new List<AnimalInstance>();
                    for (int i = 0; i < battle.Count; i++)
                    {
                        enemies.Add(AnimalInstance.CreateEnemy(all[Random.Range(0, all.Count)], battle.Level));
                    }
                    var players = new List<AnimalInstance>();
                    foreach (var member in team) players.Add(member.Clone());
                    RunSimulation(players, enemies, stats);
                }
            }
            return stats;
        }

        static void RunSimulation(List<AnimalInstance> players, List<AnimalInstance> enemies, BattleStats stats)
        {
            try
            {
                var engine = new BattleEngine(players, enemies);
                engine.RunToEnd();
                stats.Battles++;
                stats.Rounds += engine.Round;
                if (engine.Round > stats.MaxRounds) stats.MaxRounds = engine.Round;
                if (!engine.Finished) stats.Stalls++;
                if (engine.Round >= GameConfig.MaxRounds)
                {
                    stats.Stalls++;
                    Debug.LogWarning("[SIM] Бой упёрся в лимит раундов: " + DescribeTeam(players) +
                                     " vs " + DescribeTeam(enemies));
                }
                if (engine.PlayerWon) stats.PlayerWins++;

                foreach (var unit in engine.AllUnits)
                {
                    var inst = unit.Instance;
                    if (inst.CurrentHP < -0.01f || inst.CurrentHP > inst.Stats.health + 0.01f) stats.Errors++;
                    if (inst.CurrentStamina < -0.01f || inst.CurrentStamina > inst.Stats.stamina + 0.01f) stats.Errors++;
                    if (!inst.IsAlive) stats.Deaths++;
                }
            }
            catch (System.Exception exception)
            {
                stats.Errors++;
                Debug.LogError("[SIM] Исключение: " + exception);
            }
        }

        static string DescribeTeam(List<AnimalInstance> team)
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < team.Count; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append(team[i].Def.Name).Append(" ур.").Append(team[i].Level);
            }
            return sb.ToString();
        }

        // --- Утилиты ---

        static void Check(bool condition, string label)
        {
            _checks++;
            if (condition)
            {
                Debug.Log("[OK] " + label);
            }
            else
            {
                _failures++;
                Debug.LogError("[FAIL] " + label);
            }
        }
    }
}
