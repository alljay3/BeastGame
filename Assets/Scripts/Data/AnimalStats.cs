using UnityEngine;

namespace AnimalArena
{
    public enum AnimalCategory
    {
        Tank = 0,
        Fast = 1,
        Heavy = 2,
        Slimy = 3
    }

    /// <summary>
    /// Статус животного: чем выше, тем дороже покупка и тем сильнее базовые статы.
    /// Уникальные не продаются — выдаются за Арену.
    /// </summary>
    public enum AnimalTier
    {
        Normal = 0,
        Silver = 1,
        Gold = 2,
        Diamond = 3,
        Unique = 4
    }

    /// <summary>Базовые (хранимые) статы животного.</summary>
    public struct AnimalStats
    {
        public float health;
        public float stamina;
        public float strength;
        public float agility;
        public float aggression;

        public AnimalStats(float health, float stamina, float strength, float agility, float aggression)
        {
            this.health = health;
            this.stamina = stamina;
            this.strength = strength;
            this.agility = agility;
            this.aggression = aggression;
        }

        public AnimalStats Scaled(float factor)
        {
            return new AnimalStats(health * factor, stamina * factor, strength * factor, agility * factor, aggression * factor);
        }

        public static int HitChanceFor(float agility)
        {
            return Mathf.RoundToInt(GameConfig.BaseHitChance + agility * GameConfig.HitChancePerAgility);
        }

        public static int DodgeChanceFor(float agility)
        {
            return Mathf.RoundToInt(GameConfig.BaseDodgeChance + agility * GameConfig.DodgeChancePerAgility);
        }

        public int HitChance { get { return HitChanceFor(agility); } }
        public int DodgeChance { get { return DodgeChanceFor(agility); } }

        /// <summary>Сводная "сила" животного — используется для цены и для отладки.</summary>
        public float Power
        {
            get { return health + stamina * 0.4f + strength * 7f + agility * 7f + aggression * 1.2f; }
        }
    }

    /// <summary>Цвета статусов для витрины магазина. Подписи статусов игроку не показываются — цена говорит сама.</summary>
    public static class TierInfo
    {
        public static Color Color(AnimalTier tier)
        {
            switch (tier)
            {
                case AnimalTier.Silver: return UiTheme.TierSilver;
                case AnimalTier.Gold: return UiTheme.TierGold;
                case AnimalTier.Diamond: return UiTheme.TierDiamond;
                case AnimalTier.Unique: return UiTheme.Unique;
                default: return UiTheme.TierNormal;
            }
        }
    }

    /// <summary>Названия и цвета категорий. Числа способностей живут в <see cref="Spells"/>.</summary>
    public static class CategoryInfo
    {
        public static string Name(AnimalCategory c)
        {
            switch (c)
            {
                case AnimalCategory.Tank: return Loc.T("category.tank");
                case AnimalCategory.Fast: return Loc.T("category.fast");
                case AnimalCategory.Heavy: return Loc.T("category.heavy");
                default: return Loc.T("category.slimy");
            }
        }

        public static string ShortName(AnimalCategory c)
        {
            switch (c)
            {
                case AnimalCategory.Tank: return Loc.T("category.tank.short");
                case AnimalCategory.Fast: return Loc.T("category.fast.short");
                case AnimalCategory.Heavy: return Loc.T("category.heavy.short");
                default: return Loc.T("category.slimy.short");
            }
        }

        public static Color Color(AnimalCategory c)
        {
            switch (c)
            {
                case AnimalCategory.Tank: return UiTheme.Hex("#3E6FA8");
                case AnimalCategory.Fast: return UiTheme.Hex("#C9762A");
                case AnimalCategory.Heavy: return UiTheme.Hex("#A34545");
                default: return UiTheme.Hex("#4E8F52");
            }
        }

        public static Color DarkColor(AnimalCategory c)
        {
            return Color(c) * 0.55f + new Color(0f, 0f, 0f, 0f);
        }

        /// <summary>Цвет названия животного и подписи вида в карточках.</summary>
        public static Color TextColor(AnimalCategory c)
        {
            switch (c)
            {
                case AnimalCategory.Tank: return UiTheme.CategoryTextTank;
                case AnimalCategory.Fast: return UiTheme.CategoryTextFast;
                case AnimalCategory.Heavy: return UiTheme.CategoryTextHeavy;
                default: return UiTheme.CategoryTextSlimy;
            }
        }
    }
}
