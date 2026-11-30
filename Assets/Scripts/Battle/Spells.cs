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
        public bool AttackWhileDefending;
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

        static SpellInfo CategoryAttack(AnimalCategory category)
        {
            var spell = new SpellInfo();
            switch (category)
            {
                case AnimalCategory.Tank:
                    spell.Name = "Глухой удар";
                    spell.Description = "Урон 100% силы, точность -40%. Расход выносливости = сила.";
                    spell.DamageMultiplier = 1.0f;
                    spell.HitMultiplier = 0.6f;
                    break;
                case AnimalCategory.Fast:
                    spell.Name = "Скоростной удар";
                    spell.Description = "Урон 110% силы, точность +20%. Лечит 15% урона и даёт +20% уворота до конца хода.";
                    spell.DamageMultiplier = 1.1f;
                    spell.HitMultiplier = 1.2f;
                    spell.Lifesteal = 0.15f;
                    spell.SelfDodgeOnHit = 0.2f;
                    break;
                case AnimalCategory.Heavy:
                    spell.Name = "Сокрушающий удар";
                    spell.Description = "Урон 150% силы, точность -30%. Расход выносливости = сила.";
                    spell.DamageMultiplier = 1.5f;
                    spell.HitMultiplier = 0.7f;
                    break;
                default:
                    spell.Name = "Скользкий удар";
                    spell.Description = "Урон 100% силы, точность +10%. Даёт +20% уворота до конца хода.";
                    spell.DamageMultiplier = 1.0f;
                    spell.HitMultiplier = 1.1f;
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
                    spell.Name = "Глухая защита";
                    spell.Description = "Поглощает 60% урона, возвращает 50% поглощённого. Танк бьёт из защиты на 50% силы.";
                    spell.Absorb = 0.6f;
                    spell.Counter = 0.5f;
                    spell.AttackWhileDefending = true;
                    break;
                case AnimalCategory.Fast:
                    spell.Name = "Уклонение";
                    spell.Description = "Уворот +35% на раунд. Выносливость не тратится.";
                    spell.DodgeMultiplier = 1.35f;
                    break;
                case AnimalCategory.Heavy:
                    spell.Name = "Стойка";
                    spell.Description = "Поглощает 30% входящего урона. Действует раунд.";
                    spell.Absorb = 0.3f;
                    break;
                default:
                    spell.Name = "Слизь";
                    spell.Description = "Поглощает 30% урона, уворот +30%. При защите наносит " +
                                        "противнику 20% от его исходной атаки.";
                    spell.Absorb = 0.3f;
                    spell.DodgeMultiplier = 1.3f;
                    spell.CounterOfIncoming = 0.2f;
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
                    spell.Name = "Удар из тени";
                    spell.Description = "Урон 120% силы, точность +30%. При попадании уворот +20% до конца хода.";
                    spell.DamageMultiplier = 1.2f;
                    spell.HitMultiplier = 1.3f;
                    spell.SelfDodgeOnHit = 0.2f;
                    break;

                case "ancient_turtle":
                    spell.Name = "Древний таран";
                    spell.Description = "Урон 100% силы, точность -30%. При попадании оглушает: цель пропускает следующую атаку.";
                    spell.DamageMultiplier = 1.0f;
                    spell.HitMultiplier = 0.7f;
                    spell.StunOnHit = true;
                    break;

                case "mammoth":
                    spell.Name = "Топот";
                    spell.Description = "Урон 130% силы, точность -10%. Задевает всех врагов: основная цель 100%, остальные 50%.";
                    spell.DamageMultiplier = 1.3f;
                    spell.HitMultiplier = 0.9f;
                    spell.Splash = true;
                    break;

                case "kraken":
                    spell.Name = "Хватка щупалец";
                    spell.Description = "Две атаки по 60% силы, точность +15% каждая. Расход выносливости = сила за обе.";
                    spell.DamageMultiplier = 0.6f;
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
                    spell.Name = "Растворение";
                    spell.Description = "Уворот +50%. Первая атака по коту в этом ходу промахивается.";
                    spell.DodgeMultiplier = 1.5f;
                    spell.FirstAttackMiss = true;
                    break;

                case "ancient_turtle":
                    spell.Name = "Вечный панцирь";
                    spell.Description = "Поглощает 60% урона и возвращает 30% поглощённого. Действует раунд.";
                    spell.Absorb = 0.6f;
                    spell.Counter = 0.3f;
                    break;

                case "mammoth":
                    spell.Name = "Аура страха";
                    spell.Description = "Поглощает 40% урона. Снижает агрессию всех врагов на 20% со следующего хода.";
                    spell.Absorb = 0.4f;
                    spell.AggressionDebuff = 0.8f;
                    break;

                case "kraken":
                    spell.Name = "Чернильная завеса";
                    spell.Description = "Уворот +35%, шанс попадания врагов по Кракену -20% до конца хода.";
                    spell.DodgeMultiplier = 1.35f;
                    spell.IncomingHitMultiplier = 0.8f;
                    break;

                default:
                    return CategoryDefense(AnimalCategory.Slimy);
            }
            return spell;
        }
    }
}
