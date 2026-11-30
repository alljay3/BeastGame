using System;
using UnityEngine;

namespace AnimalArena
{
    public class AnimalDefinition
    {
        public string Id;

        /// <summary>Русское имя из каталога; геттер отдаёт имя на текущем языке.</summary>
        [NonSerialized] public string LocalizedName;
        public string Name
        {
            get { return Loc.AnimalName(Id, LocalizedName); }
            set { LocalizedName = value; }
        }

        public AnimalCategory Category;
        /// <summary>Обычный / серебряный / золотой / алмазный / уникальный.</summary>
        public AnimalTier Tier = AnimalTier.Normal;
        public bool IsUnique;
        /// <summary>Базовые статы на 1 уровне (с учётом множителя статуса).</summary>
        public AnimalStats BaseStats;
        public int Price;

        public int TierIndex { get { return (int)Tier; } }

        public string AttackName { get { return Spells.AttackName(this); } }
        public string DefenseName { get { return Spells.DefenseName(this); } }
        public Color Color { get { return CategoryInfo.Color(Category); } }

        /// <summary>Цена считается от базовых статов: сильные животные дороже.</summary>
        public static int ComputePrice(AnimalStats stats, bool unique)
        {
            float power = stats.Power;
            float price = power * 0.7f;
            if (unique) price *= 2.0f;
            return Mathf.Max(50, Mathf.RoundToInt(price / 10f) * 10);
        }

        public string CategoryLabel
        {
            get { return (IsUnique ? Loc.T("category.unique_prefix") : "") + CategoryInfo.Name(Category); }
        }
    }
}
