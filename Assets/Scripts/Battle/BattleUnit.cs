using UnityEngine;

namespace AnimalArena
{
    public enum BattleSide
    {
        Player,
        Enemy
    }

    /// <summary>Боевая обёртка над AnimalInstance: щиты, модификаторы способностей на текущий раунд.</summary>
    public class BattleUnit
    {
        public readonly AnimalInstance Instance;
        public readonly BattleSide Side;
        public readonly int SlotIndex;

        public float ShieldAbsorb;      // 0..1
        public float CounterRatio;      // 0..1 от поглощённого урона
        public float CounterOfIncoming; // 0..1 от исходной атаки противника (склизкие)
        public float HitMultiplier = 1f;
        public float DodgeMultiplier = 1f;
        public float AggressionMultiplier = 1f;
        public float IncomingHitMultiplier = 1f; // защита Кракена
        public bool IsDefending;

        /// <summary>Постоянный бонус команды «идеальный микс» (все 4 категории).</summary>
        public float SynergyDamage = 1f;
        /// <summary>Множитель получаемого урона от синергии (меньше 1 — меньше урона).</summary>
        public float SynergyDefense = 1f;

        public bool FirstAttackAutoMiss; // защита Тень-Кота
        /// <summary>Растворение срабатывает один раз за бой, а не каждый раунд.</summary>
        public bool FirstAttackMissConsumed;
        public bool StunPending;         // оглушение на следующее действие
        public bool StunnedNow;          // оглушён прямо сейчас (теряет атаку в этом раунде)

        public BattleUnit(AnimalInstance instance, BattleSide side, int slotIndex)
        {
            Instance = instance;
            Side = side;
            SlotIndex = slotIndex;
        }

        public AnimalCategory Category { get { return Instance.Def.Category; } }
        public bool IsAlive { get { return Instance.CurrentHP > 0.01f; } }
        public float Aggression { get { return Instance.CurrentAggression * AggressionMultiplier; } }

        public SpellInfo AttackSpell { get { return Spells.Attack(Instance.Def); } }
        public SpellInfo DefenseSpell { get { return Spells.Defense(Instance.Def); } }

        public float HitChance
        {
            get
            {
                float value = (GameConfig.BaseHitChance + Instance.Stats.agility * GameConfig.HitChancePerAgility) * HitMultiplier;
                return Mathf.Clamp(value, 1f, 100f);
            }
        }

        public float DodgeChance
        {
            get
            {
                float value = (GameConfig.BaseDodgeChance + Instance.Stats.agility * GameConfig.DodgeChancePerAgility) * DodgeMultiplier;
                return Mathf.Clamp(value, 0f, 100f);
            }
        }

        public void ResetRoundModifiers()
        {
            ShieldAbsorb = 0f;
            CounterRatio = 0f;
            CounterOfIncoming = 0f;
            HitMultiplier = 1f;
            DodgeMultiplier = 1f;
            AggressionMultiplier = 1f;
            IncomingHitMultiplier = 1f;
            IsDefending = false;
            FirstAttackAutoMiss = false;
            StunnedNow = false;
        }

        public void ApplyDefense(SpellInfo spell)
        {
            IsDefending = true;
            ShieldAbsorb = spell.Absorb;
            CounterRatio = spell.Counter;
            CounterOfIncoming = spell.CounterOfIncoming;
            DodgeMultiplier = spell.DodgeMultiplier <= 0f ? 1f : spell.DodgeMultiplier;
            IncomingHitMultiplier = spell.IncomingHitMultiplier <= 0f ? 1f : spell.IncomingHitMultiplier;
            FirstAttackAutoMiss = spell.FirstAttackMiss && !FirstAttackMissConsumed;
        }
    }
}
