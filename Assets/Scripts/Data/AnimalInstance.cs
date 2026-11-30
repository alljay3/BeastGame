using UnityEngine;

namespace AnimalArena
{
    /// <summary>Конкретное животное игрока/противника: уровень, опыт, текущие HP и выносливость.</summary>
    public class AnimalInstance
    {
        public readonly AnimalDefinition Def;
        public int Level = 1;
        public float Xp;
        public float CurrentHP;
        public float CurrentStamina;
        /// <summary>Уровень, на котором животное получено (покупка/награда). Оставлено для совместимости сохранений.</summary>
        public int AcquiredLevel = 1;
        /// <summary>
        /// Множитель статов для противников Арены поздних уровней (1 = обычный).
        /// У игрока всегда 1; в сохранение не пишется.
        /// </summary>
        public float BattleStatMultiplier = 1f;

        public AnimalInstance(AnimalDefinition def)
        {
            Def = def;
            CurrentHP = Stats.health;
            CurrentStamina = Stats.stamina;
        }

        public AnimalStats Stats
        {
            get { return Def.BaseStats.Scaled(LevelMultiplier * BattleStatMultiplier); }
        }

        public float LevelMultiplier
        {
            get { return Mathf.Pow(GameConfig.StatGrowthPerLevel, Level - 1); }
        }

        public float XpToNext
        {
            get { return GameConfig.BaseXpToLevel + GameConfig.XpToLevelStep * (Level - 1); }
        }

        /// <summary>
        /// Цена продажи: ровно 50% базовой цены животного — всегда, на любом уровне
        /// и независимо от того, как животное получено (покупка, Питомник, награда).
        /// </summary>
        public int SellPrice
        {
            get { return Mathf.Max(1, Mathf.RoundToInt(Def.Price * 0.5f)); }
        }

        public float HpPercent
        {
            get
            {
                float max = Stats.health;
                return max <= 0f ? 0f : Mathf.Clamp01(CurrentHP / max);
            }
        }

        public float StaminaPercent
        {
            get
            {
                float max = Stats.stamina;
                return max <= 0f ? 0f : Mathf.Clamp01(CurrentStamina / max);
            }
        }

        public bool IsAlive { get { return CurrentHP > 0.01f; } }

        /// <summary>Текущая агрессия = базовая агрессивность × (выносливость / максимум).</summary>
        public float CurrentAggression
        {
            get
            {
                float max = Stats.stamina;
                if (max <= 0.01f || CurrentStamina <= 0.01f) return 0f;
                return Stats.aggression * Mathf.Clamp01(CurrentStamina / max);
            }
        }

        /// <summary>Стоимость одной атаки: доля максимального запаса выносливости.</summary>
        public float AttackStaminaCost
        {
            get { return Stats.stamina * Spells.StaminaCostFactor(Def); }
        }

        /// <summary>Хватает ли выносливости на атаку (factor = 1 — обычная, 0.75 — из защиты).</summary>
        public bool CanAttackWith(float factor)
        {
            if (factor <= 0f) return true;
            return CurrentStamina + 0.01f >= AttackStaminaCost * factor;
        }

        public bool CanAttack
        {
            get { return CanAttackWith(1f); }
        }

        public void SpendStamina(float amount)
        {
            CurrentStamina = Mathf.Max(0f, CurrentStamina - amount);
        }

        public void RestoreStaminaPercent(float percent)
        {
            CurrentStamina = Mathf.Min(Stats.stamina, CurrentStamina + Stats.stamina * percent);
        }

        public void Damage(float amount)
        {
            CurrentHP = Mathf.Max(0f, CurrentHP - amount);
        }

        public void HealPercentOfMax(float percent)
        {
            if (!IsAlive) return; // мёртвых ветеринар не поднимает
            CurrentHP = Mathf.Min(Stats.health, CurrentHP + Stats.health * percent);
        }

        public void HealFlat(float amount)
        {
            if (amount <= 0f || !IsAlive) return;
            CurrentHP = Mathf.Min(Stats.health, CurrentHP + amount);
        }

        public void RestoreFully()
        {
            CurrentHP = Stats.health;
            CurrentStamina = Stats.stamina;
        }

        /// <summary>Начисляет опыт. Возвращает количество полученных уровней.</summary>
        public int AddXp(float amount)
        {
            if (amount <= 0f) return 0;
            if (Level >= GameConfig.MaxAnimalLevel) return 0;

            Xp += amount;
            int gained = 0;
            while (Xp >= XpToNext && Level < GameConfig.MaxAnimalLevel)
            {
                Xp -= XpToNext;
                float oldMax = Stats.health;
                float oldStaMax = Stats.stamina;
                Level++;
                float newMax = Stats.health;
                float newStaMax = Stats.stamina;
                // Прирост максимума добавляем к текущим значениям (животное не лечится полностью).
                CurrentHP = Mathf.Clamp(CurrentHP + (newMax - oldMax), 0f, newMax);
                CurrentStamina = Mathf.Clamp(CurrentStamina + (newStaMax - oldStaMax), 0f, newStaMax);
                gained++;
            }

            if (Level >= GameConfig.MaxAnimalLevel) Xp = 0f;
            return gained;
        }

        public AnimalInstance Clone()
        {
            var clone = new AnimalInstance(Def)
            {
                Level = Level,
                AcquiredLevel = AcquiredLevel,
                Xp = Xp,
                BattleStatMultiplier = BattleStatMultiplier,
                CurrentHP = CurrentHP,
                CurrentStamina = CurrentStamina
            };
            return clone;
        }

        /// <summary>Животное для игрока: сразу указанного уровня (Питомник) и с полными HP.</summary>
        public static AnimalInstance CreateForPlayer(AnimalDefinition def, int level)
        {
            var inst = new AnimalInstance(def)
            {
                Level = Mathf.Clamp(level, 1, GameConfig.MaxAnimalLevel)
            };
            inst.AcquiredLevel = inst.Level;
            inst.RestoreFully();
            return inst;
        }

        /// <summary>Копия для противника: полные HP/выносливость на заданном уровне.</summary>
        public static AnimalInstance CreateEnemy(AnimalDefinition def, int level, float statMultiplier = 1f)
        {
            var inst = new AnimalInstance(def)
            {
                Level = Mathf.Clamp(level, 1, GameConfig.MaxAnimalLevel),
                BattleStatMultiplier = Mathf.Max(0.1f, statMultiplier)
            };
            inst.RestoreFully();
            return inst;
        }
    }
}
