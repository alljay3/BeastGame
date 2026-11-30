using UnityEngine;

namespace AnimalArena
{
    /// <summary>
    /// Параметры способности. Базовые 16 животных берут значения категории,
    /// уникальные — свои собственные (раздел «Уникальные способности»).
    /// </summary>
    public struct SpellInfo
    {
        public string Name;
        public string Description;

        // Атака
        public float DamageMultiplier;
        public float HitMultiplier;
        public int Hits;
        public bool Splash;
        public bool StunOnHit;
        /// <summary>Шанс оглушения при попадании (1 = всегда).</summary>
        public float StunChance;
        public float SelfDodgeOnHit;
        public float Lifesteal;

        // Защита
        public float Absorb;
        public float Counter;
        /// <summary>Доля исходной атаки противника, которая возвращается ему при защите (склизкие).</summary>
        public float CounterOfIncoming;
        public float DodgeMultiplier;
        public float IncomingHitMultiplier;
        public bool FirstAttackMiss;
        public float AggressionDebuff;
    }

    public static class Spells
    {
        // --- Базовые категории (с учётом балансных правок) ---

        public static SpellInfo Attack(AnimalDefinition def)
        {
            return def.IsUnique ? UniqueAttack(def.Id) : CategoryAttack(def.Category);
        }

        public static SpellInfo Defense(AnimalDefinition def)
        {
            return def.IsUnique ? UniqueDefense(def.Id) : CategoryDefense(def.Category);
        }

        public static string AttackName(AnimalDefinition def) { return Attack(def).Name; }
        public static string DefenseName(AnimalDefinition def) { return Defense(def).Name; }
        public static string AttackDescription(AnimalDefinition def) { return Attack(def).Description; }
        public static string DefenseDescription(AnimalDefinition def) { return Defense(def).Description; }

        /// <summary>
        /// Доля запаса выносливости за одну атаку. Быстрые тратят мало,
        /// танки и тяжёлые — много. Стоимость считается от максимума, а не от силы,
        /// иначе танк с низкой силой и большим запасом вообще не устаёт.
        /// </summary>
        public static float StaminaCostFactor(AnimalDefinition def)
        {
            if (def.IsUnique)
            {
                switch (def.Id)
                {
                    case "shadow_cat": return 0.10f;
                    case "ancient_turtle": return 0.18f;
                    case "mammoth": return 0.15f;
                    case "kraken": return 0.16f;
                }
            }

            switch (def.Category)
            {
                case AnimalCategory.Tank: return 0.20f;
                case AnimalCategory.Fast: return 0.09f;
                case AnimalCategory.Heavy: return 0.15f;
                default: return 0.16f;
            }
        }

        static SpellInfo CategoryAttack(AnimalCategory category)
        {
            var spell = new SpellInfo();
            switch (category)
            {
                case AnimalCategory.Tank:
                    spell.Name = Loc.T("spell.tank.attack.name");
                    spell.Description = Loc.T("spell.tank.attack.desc");
                    spell.DamageMultiplier = 1.0f;
                    spell.HitMultiplier = 0.7f;
                    break;
                case AnimalCategory.Fast:
                    spell.Name = Loc.T("spell.fast.attack.name");
                    spell.Description = Loc.T("spell.fast.attack.desc");
                    spell.DamageMultiplier = 1.2f;
                    spell.HitMultiplier = 1.2f;
                    spell.Lifesteal = 0.3f;
                    spell.SelfDodgeOnHit = 0.2f;
                    break;
                case AnimalCategory.Heavy:
                    spell.Name = Loc.T("spell.heavy.attack.name");
                    spell.Description = Loc.T("spell.heavy.attack.desc");
                    spell.DamageMultiplier = 1.55f;
                    spell.HitMultiplier = 0.75f;
                    break;
                default:
                    spell.Name = Loc.T("spell.slimy.attack.name");
                    spell.Description = Loc.T("spell.slimy.attack.desc");
                    spell.DamageMultiplier = 1.2f;
                    spell.HitMultiplier = 1.12f;
                    spell.SelfDodgeOnHit = 0.2f;
                    break;
            }
            spell.Hits = 1;
            return spell;
        }

        static SpellInfo CategoryDefense(AnimalCategory category)
        {
            var spell = new SpellInfo();
            spell.Hits = 1;
            switch (category)
            {
                case AnimalCategory.Tank:
                    spell.Name = Loc.T("spell.tank.defense.name");
                    spell.Description = Loc.T("spell.tank.defense.desc");
                    spell.Absorb = 0.5f;
                    spell.Counter = 1.2f;
                    break;
                case AnimalCategory.Fast:
                    spell.Name = Loc.T("spell.fast.defense.name");
                    spell.Description = Loc.T("spell.fast.defense.desc");
                    spell.DodgeMultiplier = 1.6f;
                    spell.CounterOfIncoming = 0.2f;
                    break;
                case AnimalCategory.Heavy:
                    spell.Name = Loc.T("spell.heavy.defense.name");
                    spell.Description = Loc.T("spell.heavy.defense.desc");
                    spell.Absorb = 0.4f;
                    break;
                default:
                    spell.Name = Loc.T("spell.slimy.defense.name");
                    spell.Description = Loc.T("spell.slimy.defense.desc");
                    spell.Absorb = 0.5f;
                    spell.DodgeMultiplier = 1.55f;
                    spell.CounterOfIncoming = 0.4f;
                    break;
            }
            spell.IncomingHitMultiplier = 1f;
            return spell;
        }

        // --- Уникальные животные ---

        static SpellInfo UniqueAttack(string id)
        {
            var spell = new SpellInfo { Hits = 1 };
            switch (id)
            {
                case "shadow_cat":
                    spell.Name = Loc.T("spell.shadow_cat.attack.name");
                    spell.Description = Loc.T("spell.shadow_cat.attack.desc");
                    spell.DamageMultiplier = 1.2f;
                    spell.HitMultiplier = 1.3f;
                    spell.SelfDodgeOnHit = 0.2f;
                    break;

                case "ancient_turtle":
                    spell.Name = Loc.T("spell.ancient_turtle.attack.name");
                    spell.Description = Loc.T("spell.ancient_turtle.attack.desc");
                    spell.DamageMultiplier = 1.1f;
                    spell.HitMultiplier = 0.7f;
                    spell.StunOnHit = true;
                    spell.StunChance = 0.25f;
                    break;

                case "mammoth":
                    spell.Name = Loc.T("spell.mammoth.attack.name");
                    spell.Description = Loc.T("spell.mammoth.attack.desc");
                    spell.DamageMultiplier = 1.25f;
                    spell.HitMultiplier = 0.9f;
                    spell.Splash = true;
                    break;

                case "kraken":
                    spell.Name = Loc.T("spell.kraken.attack.name");
                    spell.Description = Loc.T("spell.kraken.attack.desc");
                    spell.DamageMultiplier = 0.65f;
                    spell.HitMultiplier = 1.15f;
                    spell.Hits = 2;
                    break;

                default:
                    return CategoryAttack(AnimalCategory.Heavy);
            }
            spell.IncomingHitMultiplier = 1f;
            return spell;
        }

        static SpellInfo UniqueDefense(string id)
        {
            var spell = new SpellInfo { Hits = 1, IncomingHitMultiplier = 1f };
            switch (id)
            {
                case "shadow_cat":
                    spell.Name = Loc.T("spell.shadow_cat.defense.name");
                    spell.Description = Loc.T("spell.shadow_cat.defense.desc");
                    spell.DodgeMultiplier = 1.35f;
                    spell.FirstAttackMiss = true;
                    break;

                case "ancient_turtle":
                    spell.Name = Loc.T("spell.ancient_turtle.defense.name");
                    spell.Description = Loc.T("spell.ancient_turtle.defense.desc");
                    spell.Absorb = 0.45f;
                    spell.Counter = 0.6f;
                    break;

                case "mammoth":
                    spell.Name = Loc.T("spell.mammoth.defense.name");
                    spell.Description = Loc.T("spell.mammoth.defense.desc");
                    spell.Absorb = 0.3f;
                    spell.AggressionDebuff = 0.8f;
                    break;

                case "kraken":
                    spell.Name = Loc.T("spell.kraken.defense.name");
                    spell.Description = Loc.T("spell.kraken.defense.desc");
                    spell.DodgeMultiplier = 1.4f;
                    spell.IncomingHitMultiplier = 0.8f;
                    break;

                default:
                    return CategoryDefense(AnimalCategory.Slimy);
            }
            return spell;
        }
    }
}
