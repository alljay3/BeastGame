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
        /// <summary>
        /// Стартовое золото: хватает на Стойло 3–4 и 3 обычных животных.
        /// Дальше игрок сам решает — расширять отряд или копить на серебряных.
        /// </summary>
        public const int StartingGold = 3500;
        /// <summary>
        /// Подтягивание уровня врагов Арены к средней команде (0 = выключено).
        /// Выключено: сложность растёт по таблице уровней Арены, а прокачка в Подполье
        /// даёт реальное преимущество, а не «бег на месте».
        /// </summary>
        public const int ArenaEnemyLevelCatchUp = 0;

        /// <summary>
        /// Синергия идеального микса: в команде есть все 4 категории.
        /// Миксы должны быть сильнее моно-составов, поэтому даём заметный бонус.
        /// </summary>
        public const float TeamSynergyDamage = 1.10f;
        public const float TeamSynergyDefense = 0.90f;

        /// <summary>Подпольный контракт: сколько побед в Подполье нужно для бонуса к следующему уровню Арены.</summary>
        public const int UndergroundContractBattles = 2;
        /// <summary>Бонус к опыту и золоту Арены за выполненный контракт (+25%).</summary>
        public const float UndergroundContractBonus = 0.25f;
        /// <summary>С какого числа пройденных уровней Арены действует контракт (3 = после 3-го уровня).</summary>
        public const int UndergroundContractFromLevel = 3;
        /// <summary>Ослабление врагов на первых трёх уровнях Арены (обучающие бои).</summary>
        public const float EarlyArenaEnemyMultiplier = 0.6f;

        // --- Статусы (тиры) животных ---
        // Один и тот же вид на 1 уровне: обычный → серебряный → золотой → алмазный.
        // Каждый следующий статус примерно в 1.55 раза сильнее по базовым статам
        // (это больше двух уровней прокачки) и стоит заметно дороже.
        public const float TierStatNormal = 1.00f;
        public const float TierStatSilver = 1.55f;
        public const float TierStatGold = 2.40f;
        public const float TierStatDiamond = 3.72f;
        /// <summary>Уникальные — самые сильные по базовым статам (выше любого алмазного).</summary>
        public const float TierStatUnique = 5.00f;

        public const int TierPriceNormal = 400;
        public const int TierPriceSilver = 800;
        public const int TierPriceGold = 1500;
        public const int TierPriceDiamond = 2800;
        /// <summary>Справочная цена уникальных: они не продаются, только награда за Арену.</summary>
        public const int TierPriceUnique = 5600;

        public static float TierStatMultiplier(AnimalTier tier)
        {
            switch (tier)
            {
                case AnimalTier.Silver: return TierStatSilver;
                case AnimalTier.Gold: return TierStatGold;
                case AnimalTier.Diamond: return TierStatDiamond;
                case AnimalTier.Unique: return TierStatUnique;
                default: return TierStatNormal;
            }
        }

        public static int TierPrice(AnimalTier tier)
        {
            switch (tier)
            {
                case AnimalTier.Silver: return TierPriceSilver;
                case AnimalTier.Gold: return TierPriceGold;
                case AnimalTier.Diamond: return TierPriceDiamond;
                case AnimalTier.Unique: return TierPriceUnique;
                default: return TierPriceNormal;
            }
        }

        // --- Прокачка ---
        /// <summary>
        /// Каждый уровень умножает ВСЕ базовые статы на это значение (+12%).
        /// Рост снижен с +20%: теперь основной прирост силы даёт СТАТУС животного,
        /// а не прокачка одного и того же обычного зверя до 10 уровня.
        /// </summary>
        public const float StatGrowthPerLevel = 1.12f;
        /// <summary>Уникальные животные получают этот множитель к базовым статам (оставлено для совместимости).</summary>
        public const float UniqueStatMultiplier = TierStatUnique;
        public const int MaxAnimalLevel = 10;
        public const float BaseXpToLevel = 100f;
        public const float XpToLevelStep = 80f;
        /// <summary>Бонус к опыту за уровень Школы.</summary>
        public const float SchoolXpPerLevel = 0.10f;
        /// <summary>Максимальный уровень животных из Питомника 5 ур.</summary>
        public const int KennelMaxAnimalLevel = 6;

        // --- Награды ---
        /// <summary>
        /// Опыт = XpRewardBase * сумма уровней противников * множитель режима.
        /// Снижено, чтобы прокачка требовала больше боёв и Подполья.
        /// </summary>
        public const float XpRewardBase = 25f;
        /// <summary>Золото = 50% от полученного опыта.</summary>
        public const float GoldFromXpFactor = 0.5f;
        /// <summary>Единый множитель опыта/золота за бой Арены на всех уровнях.</summary>
        public const float ArenaXpMultiplier = 2f;

        // --- Формулы боя ---
        public const float BaseHitChance = 50f;
        public const float HitChancePerAgility = 1f;
        public const float BaseDodgeChance = 50f;
        public const float DodgeChancePerAgility = 1f;
        /// <summary>
        /// Восстановление выносливости в конце раунда. Получают только те, кто
        /// в этом раунде защищался: защита — режим восстановления, атака — трата.
        /// </summary>
        public const float StaminaRegenPerRound = 0.10f;
        /// <summary>Предохранитель: если бой длится дольше, побеждает сторона с большим % HP.</summary>
        public const int MaxRounds = 200;

        // --- Анимации ---
        public const float StepDelay = 0.55f;
        public const float LungeDistance = 150f;
        /// <summary>
        /// Общий множитель пауз между событиями боя. Игрок всегда может ускорить
        /// бой кнопкой ×2/×4. Подобран так, чтобы полное прохождение на ×4
        /// занимало около 30 минут (≈1.5 мин на бой на ×1).
        /// </summary>
        public const float BattlePaceScale = 2.50f;

        // --- Лечение / ферма ---
        public const int VetMaxLevel = 5;
        /// <summary>
        /// Ветеринар лечит 20% макс. HP за уровень (100% на 5 ур.). Полное лечение
        /// между боями серии делает финальные серии из 3–5 боёв честными, а не лотереей.
        /// </summary>
        public const float VetHealPerLevel = 0.20f;
        public const int VetBaseCost = 150;
        public const int VetUpgradeCostStep = 100;
    }
}
