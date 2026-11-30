using UnityEngine;

namespace AnimalArena
{
    public enum FarmBuilding
    {
        Vet = 0,
        Stable = 1,
        School = 2,
        Kennel = 3
    }

    /// <summary>Здания Фермы: 5 уровней каждое, покупка за золото. Существуют только на экране Фермы.</summary>
    public static class FarmBuildingInfo
    {
        public const int MaxLevel = 5;
        public const int Count = 4;

        public static readonly FarmBuilding[] All =
        {
            FarmBuilding.Vet, FarmBuilding.Stable, FarmBuilding.School, FarmBuilding.Kennel
        };

        public static string Name(FarmBuilding building)
        {
            switch (building)
            {
                case FarmBuilding.Vet: return "ВЕТЕРИНАР";
                case FarmBuilding.Stable: return "СТОЙЛО";
                case FarmBuilding.School: return "ШКОЛА";
                default: return "ПИТОМНИК";
            }
        }

        public static string Icon(FarmBuilding building)
        {
            // Без эмодзи: шрифт прототипа их не содержит.
            switch (building)
            {
                case FarmBuilding.Vet: return "ВЕТ";
                case FarmBuilding.Stable: return "СТ";
                case FarmBuilding.School: return "ШК";
                default: return "ПТ";
            }
        }

        public static Color Color(FarmBuilding building)
        {
            switch (building)
            {
                case FarmBuilding.Vet: return UiTheme.Good;
                case FarmBuilding.Stable: return UiTheme.Hex("#3E8FD0");
                case FarmBuilding.School: return UiTheme.Accent;
                default: return UiTheme.Unique;
            }
        }

        /// <summary>Стоимость перехода на уровень nextLevel (1..5).</summary>
        public static int Cost(FarmBuilding building, int nextLevel)
        {
            nextLevel = Mathf.Clamp(nextLevel, 1, MaxLevel);
            switch (building)
            {
                case FarmBuilding.School:
                    return new[] { 300, 800, 1800, 3300, 5500 }[nextLevel - 1];
                case FarmBuilding.Kennel:
                    return new[] { 400, 1200, 2500, 4000, 6500 }[nextLevel - 1];
                case FarmBuilding.Stable:
                    return new[] { 150, 400, 900, 2500, 5000 }[nextLevel - 1];
                default:
                    return new[] { 250, 700, 1500, 3000, 5000 }[nextLevel - 1];
            }
        }

        public static string EffectText(FarmBuilding building, int level)
        {
            switch (building)
            {
                case FarmBuilding.Vet:
                    return level <= 0
                        ? "не построена\nлечение после боя"
                        : "лечит " + (level * 10) + "% макс. здоровья\nпосле боя серии";
                case FarmBuilding.Stable:
                    return "боевых слотов: " + level + " / " + MaxLevel +
                           (level <= 0 ? "\nбез стойла отряд = 0" : "\nкаждый уровень +1 слот");
                case FarmBuilding.School:
                    return "+" + (level * 10) + "% опыта за бой";
                default:
                    return "животные в магазине:\nур. " + (level + 1) +
                           (level <= 0 ? " (обычный)" : " (прокачанные)");
            }
        }

        public static string ShortLevelText(FarmBuilding building, int level)
        {
            if (level >= MaxLevel) return "ур. " + MaxLevel + "/" + MaxLevel + " · МАКС";
            if (level <= 0) return "не построено";
            return "ур. " + level + "/" + MaxLevel;
        }
    }
}
