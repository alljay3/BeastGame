using UnityEngine;

namespace AnimalArena
{
    /// <summary>
    /// Все настраиваемые числа прототипа в одном месте.
    /// Значения, не описанные в GDD, подобраны для играбельного баланса.
    /// </summary>
    public static class GameConfig
    {
        // --- Инвентарь / команда ---
        public const int StorageSlots = 10;
        public const int TeamSlots = 5;
        public const int StartingGold = 1400;
        /// <summary>Подтягивание уровня врагов Арены к средней команде (0 = выключено).</summary>
        public const int ArenaEnemyLevelCatchUp = 2;

        // --- Прокачка ---
        /// <summary>Каждый уровень умножает ВСЕ базовые статы на это значение (+20%).</summary>
        public const float StatGrowthPerLevel = 1.20f;
        /// <summary>Уникальные животные получают этот множитель к базовым статам.</summary>
        public const float UniqueStatMultiplier = 1.40f;
        public const int MaxAnimalLevel = 10;
        public const float BaseXpToLevel = 100f;
        public const float XpToLevelStep = 80f;
        /// <summary>Бонус к опыту за уровень Школы.</summary>
        public const float SchoolXpPerLevel = 0.10f;
        /// <summary>Максимальный уровень животных из Питомника 5 ур.</summary>
        public const int KennelMaxAnimalLevel = 6;

        // --- Награды ---
        /// <summary>Опыт = XpRewardBase * сумма уровней противников * множитель режима.</summary>
        public const float XpRewardBase = 45f;
        /// <summary>Золото = 50% от полученного опыта.</summary>
        public const float GoldFromXpFactor = 0.5f;

        // --- Формулы боя ---
        public const float BaseHitChance = 50f;
        public const float HitChancePerAgility = 1f;
        public const float BaseDodgeChance = 50f;
        public const float DodgeChancePerAgility = 1f;
        /// <summary>Прототип: выносливость восстанавливается в конце раунда, иначе бои встают.</summary>
        public const float StaminaRegenPerRound = 0.15f;
        /// <summary>Предохранитель: если бой длится дольше, побеждает сторона с большим % HP.</summary>
        public const int MaxRounds = 200;

        // --- Анимации ---
        public const float StepDelay = 0.55f;
        public const float LungeDistance = 150f;

        // --- Лечение / ферма ---
        public const int VetMaxLevel = 5;
        public const float VetHealPerLevel = 0.10f;
        public const int VetBaseCost = 150;
        public const int VetUpgradeCostStep = 100;
        public const int RestHealCostPerAnimal = 25;
    }
}
