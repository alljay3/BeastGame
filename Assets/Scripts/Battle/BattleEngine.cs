using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AnimalArena
{
    /// <summary>
    /// Автобатлер по правилам раздела 7 GDD с уникальными способностями.
    /// Движок отдаёт события через итератор: экран боя проигрывает их с анимациями,
    /// а тесты могут просто «прокрутить» бой без задержек.
    /// </summary>
    public class BattleEngine
    {
        public readonly List<BattleUnit> AllUnits = new List<BattleUnit>();
        public readonly List<BattleUnit> Players = new List<BattleUnit>();
        public readonly List<BattleUnit> Enemies = new List<BattleUnit>();

        public int Round { get; private set; }
        public bool Finished { get; private set; }
        public bool PlayerWon { get; private set; }
        public string FinalText = "";

        readonly List<BattleUnit> _attackersThisRound = new List<BattleUnit>();
        readonly HashSet<BattleUnit> _actedThisRound = new HashSet<BattleUnit>();
        readonly HashSet<BattleUnit> _stunForcedDefenders = new HashSet<BattleUnit>();
        readonly HashSet<BattleUnit> _pendingDebuffTargets = new HashSet<BattleUnit>();
        float _pendingDebuffValue = 1f;
        int _idleRounds;
        bool _damageThisRound;

        public BattleEngine(List<AnimalInstance> playerTeam, List<AnimalInstance> enemyTeam)
        {
            for (int i = 0; i < playerTeam.Count; i++)
            {
                var unit = new BattleUnit(playerTeam[i], BattleSide.Player, i);
                Players.Add(unit);
                AllUnits.Add(unit);
            }
            for (int i = 0; i < enemyTeam.Count; i++)
            {
                var unit = new BattleUnit(enemyTeam[i], BattleSide.Enemy, i);
                Enemies.Add(unit);
                AllUnits.Add(unit);
            }

            ApplyTeamSynergy(Players);
            ApplyTeamSynergy(Enemies);
        }

        /// <summary>
        /// Идеальный микс: если в отряде есть все 4 категории, команда получает
        /// +10% урона и -10% получаемого урона. Случайный враг собирает такое редко.
        /// </summary>
        static void ApplyTeamSynergy(List<BattleUnit> units)
        {
            bool[] seen = new bool[4];
            int distinct = 0;
            for (int i = 0; i < units.Count; i++)
            {
                int category = (int)units[i].Category;
                if (category < 0 || category >= seen.Length || seen[category]) continue;
                seen[category] = true;
                distinct++;
            }

            if (distinct < 4) return;

            for (int i = 0; i < units.Count; i++)
            {
                units[i].SynergyDamage = GameConfig.TeamSynergyDamage;
                units[i].SynergyDefense = GameConfig.TeamSynergyDefense;
            }
        }

        List<BattleUnit> Opponents(BattleUnit unit)
        {
            return unit.Side == BattleSide.Player ? Enemies : Players;
        }

        public IEnumerator<BattleEvent> Run()
        {
            while (true)
            {
                BattleSide outcome;
                if (EvaluateEnd(out outcome))
                {
                    yield return new BattleEvent { Type = BattleEventType.Finished, Winner = outcome, Text = FinalText };
                    yield break;
                }

                if (Round >= GameConfig.MaxRounds)
                {
                    float playerHp = HpFraction(Players);
                    float enemyHp = HpFraction(Enemies);
                    Finish(playerHp >= enemyHp ? BattleSide.Player : BattleSide.Enemy, Loc.T("battle.finish_limit"));
                    yield return new BattleEvent
                    {
                        Type = BattleEventType.Finished,
                        Winner = PlayerWon ? BattleSide.Player : BattleSide.Enemy,
                        Text = FinalText
                    };
                    yield break;
                }

                // Защита от пат-боёв: 4 раунда без единого урона — решаем по остатку HP.
                if (_idleRounds >= 4)
                {
                    float playerHp = HpFraction(Players);
                    float enemyHp = HpFraction(Enemies);
                    Finish(playerHp >= enemyHp ? BattleSide.Player : BattleSide.Enemy, Loc.T("battle.finish_stall"));
                    yield return new BattleEvent
                    {
                        Type = BattleEventType.Finished,
                        Winner = PlayerWon ? BattleSide.Player : BattleSide.Enemy,
                        Text = FinalText
                    };
                    yield break;
                }

                Round++;
                ApplyPendingDebuffs();
                _attackersThisRound.Clear();
                _actedThisRound.Clear();
                _stunForcedDefenders.Clear();

                yield return new BattleEvent { Type = BattleEventType.RoundStart, Text = Loc.F("battle.round", Round) };

                var alivePlayers = Players.Where(u => u.IsAlive).ToList();
                var aliveEnemies = Enemies.Where(u => u.IsAlive).ToList();

                bool duelWithEqualAggression = alivePlayers.Count == 1 && aliveEnemies.Count == 1 &&
                                               Mathf.Abs(alivePlayers[0].Aggression - aliveEnemies[0].Aggression) < 0.01f;

                var defenders = new List<BattleUnit>();
                var attackers = new List<BattleUnit>();

                foreach (var unit in AllUnits)
                {
                    if (!unit.IsAlive) continue;

                    bool attack;
                    if (unit.StunPending)
                    {
                        unit.StunPending = false;
                        unit.StunnedNow = false;
                        attack = false;
                        _stunForcedDefenders.Add(unit);
                    }
                    else if (duelWithEqualAggression)
                    {
                        attack = unit.Side == BattleSide.Player;
                    }
                    else
                    {
                        float averageEnemyAggression = Opponents(unit).Where(u => u.IsAlive).Average(u => u.Aggression);
                        attack = unit.Aggression >= averageEnemyAggression;
                    }

                    if (!unit.Instance.CanAttack) attack = false;

                    if (attack) attackers.Add(unit);
                    else defenders.Add(unit);
                }

                defenders = defenders.OrderByDescending(u => u.Aggression).ToList();
                attackers = attackers.OrderByDescending(u => u.Aggression).ToList();
                _attackersThisRound.AddRange(attackers);

                // 1. Сначала защищающиеся (танки ещё и бьют в ответ).
                foreach (var unit in defenders)
                {
                    if (!unit.IsAlive) continue;

                    var spell = unit.DefenseSpell;
                    unit.ApplyDefense(spell);
                    _actedThisRound.Add(unit);

                    if (spell.AggressionDebuff > 0f && spell.AggressionDebuff < _pendingDebuffValue)
                    {
                        _pendingDebuffValue = spell.AggressionDebuff;
                        _pendingDebuffTargets.Clear();
                        foreach (var enemy in Opponents(unit)) if (enemy.IsAlive) _pendingDebuffTargets.Add(enemy);
                    }

                    yield return BattleEvent.Make(BattleEventType.Defend, unit, null,
                        _stunForcedDefenders.Contains(unit)
                            ? Loc.F("battle.log_stun_defend", unit.Instance.Def.Name)
                            : Loc.F("battle.log_defend", unit.Instance.Def.Name, spell.Name));
                }

                // 2. Затем атакующие.
                foreach (var unit in attackers)
                {
                    if (!unit.IsAlive) continue;

                    if (unit.StunnedNow)
                    {
                        unit.StunnedNow = false;
                        unit.StunPending = false;
                        var stunSpell = unit.DefenseSpell;
                        unit.ApplyDefense(stunSpell);
                        _actedThisRound.Add(unit);
                        yield return BattleEvent.Make(BattleEventType.Defend, unit, null,
                            Loc.F("battle.log_stun_defend", unit.Instance.Def.Name));
                        continue;
                    }

                    if (!unit.Instance.CanAttack)
                    {
                        var exhaustedSpell = unit.DefenseSpell;
                        unit.ApplyDefense(exhaustedSpell);
                        _actedThisRound.Add(unit);
                        yield return BattleEvent.Make(BattleEventType.Defend, unit, null,
                            Loc.F("battle.log_no_stamina", unit.Instance.Def.Name));
                        continue;
                    }

                    BattleUnit target = PickTarget(unit);
                    if (target == null) break;

                    var routine = AttackRoutine(unit, target, 1f, true, true);
                    while (routine.MoveNext()) yield return routine.Current;

                    _actedThisRound.Add(unit);
                }

                // 3. Конец раунда: выносливость восстанавливают только защищавшиеся.
                foreach (var unit in AllUnits)
                {
                    bool defended = unit.IsDefending;
                    unit.ResetRoundModifiers();
                    if (unit.IsAlive && defended)
                    {
                        unit.Instance.RestoreStaminaPercent(GameConfig.StaminaRegenPerRound);
                    }
                }

                _pendingDebuffTargets.Clear();
                _pendingDebuffValue = 1f;

                if (_damageThisRound) _idleRounds = 0;
                else _idleRounds++;
                _damageThisRound = false;

                yield return new BattleEvent { Type = BattleEventType.RoundEnd, Text = Loc.F("battle.round", Round) };
            }
        }

        /// <summary>Агрессия, сниженная Мамонтом в прошлом раунде, применяется перед выбором действий.</summary>
        void ApplyPendingDebuffs()
        {
            if (_pendingDebuffTargets.Count == 0) return;
            foreach (var unit in _pendingDebuffTargets)
            {
                if (unit != null && unit.IsAlive) unit.AggressionMultiplier = _pendingDebuffValue;
            }
            _pendingDebuffTargets.Clear();
            _pendingDebuffValue = 1f;
        }

        /// <summary>
        /// Одна атака (может состоять из нескольких ударов — Кракен).
        /// damageScale — сила удара, spendStamina — списывать ли стоимость атаки.
        /// </summary>
        IEnumerator<BattleEvent> AttackRoutine(BattleUnit unit, BattleUnit firstTarget,
                                               float damageScale, bool spendStamina, bool lunge)
        {
            SpellInfo spell = unit.AttackSpell;

            // Стоимость списывается один раз за атаку, даже при промахе.
            if (spendStamina)
            {
                unit.Instance.SpendStamina(unit.Instance.AttackStaminaCost);
            }

            BattleUnit target = firstTarget;
            if (lunge)
            {
                yield return BattleEvent.Make(BattleEventType.AttackStart, unit, target,
                    Loc.F("battle.log_defend", unit.Instance.Def.Name, spell.Name));
            }

            bool forcedMiss = target != null && target.FirstAttackAutoMiss;
            if (forcedMiss)
            {
                target.FirstAttackAutoMiss = false;
                target.FirstAttackMissConsumed = true;
            }

            int hits = Mathf.Max(1, spell.Hits);
            for (int h = 0; h < hits; h++)
            {
                if (target == null || !target.IsAlive)
                {
                    target = PickTarget(unit);
                    if (target == null) break;
                }

                float hitChance = unit.HitChance * spell.HitMultiplier * target.IncomingHitMultiplier;
                bool hit = !forcedMiss && RollHit(hitChance, target.DodgeChance);

                if (!hit)
                {
                    yield return BattleEvent.Make(BattleEventType.Miss, unit, target,
                        forcedMiss
                            ? Loc.F("battle.log_vanished", target.Instance.Def.Name)
                            : Loc.F("battle.log_miss", target.Instance.Def.Name));
                    continue;
                }

                float rawDamage = unit.Instance.Stats.strength * spell.DamageMultiplier * damageScale *
                                  unit.SynergyDamage;
                float absorbed = rawDamage * target.ShieldAbsorb;
                float damage = Mathf.Max(0f, rawDamage - absorbed) * target.SynergyDefense;

                target.Instance.Damage(damage);
                if (damage > 0.01f) _damageThisRound = true;
                // Контратака: доля поглощённого (танк/черепаха) + доля исходной атаки (склизкие).
                // В защите нет атак и нет трат выносливости — только возвращаемый урон.
                float counter = (absorbed * target.CounterRatio + rawDamage * target.CounterOfIncoming) *
                                target.SynergyDamage * unit.SynergyDefense;
                if (counter > 0.01f)
                {
                    unit.Instance.Damage(counter);
                    _damageThisRound = true;
                }

                float heal = 0f;
                if (spell.Lifesteal > 0f)
                {
                    heal = damage * spell.Lifesteal;
                    unit.Instance.HealFlat(heal);
                }

                if (spell.SelfDodgeOnHit > 0f) unit.DodgeMultiplier *= 1f + spell.SelfDodgeOnHit;

                bool stunned = false;
                if (spell.StunOnHit && target.IsAlive &&
                    (spell.StunChance <= 0f || Random.value < spell.StunChance))
                {
                    stunned = true;
                    if (_attackersThisRound.Contains(target) && !_actedThisRound.Contains(target)) target.StunnedNow = true;
                    else target.StunPending = true;
                }

                var hitEvent = new BattleEvent
                {
                    Type = BattleEventType.Hit,
                    Actor = unit,
                    Target = target,
                    Amount = damage,
                    CounterAmount = counter,
                    HealAmount = heal,
                    Stunned = stunned,
                    Text = BuildHitText(target.Instance.Def.Name, damage, counter, stunned, heal)
                };
                yield return hitEvent;

                if (!target.IsAlive)
                {
                    yield return BattleEvent.Make(BattleEventType.Death, target, unit,
                        Loc.F("battle.log_death", target.Instance.Def.Name));
                }

                if (!unit.IsAlive)
                {
                    yield return BattleEvent.Make(BattleEventType.Death, unit, target,
                        Loc.F("battle.log_death_counter", unit.Instance.Def.Name));
                    yield break;
                }

                // Топот мамонта: остальные живые враги получают 50% урона без броска попадания.
                if (spell.Splash)
                {
                    var others = Opponents(unit).Where(u => u.IsAlive && u != target).ToList();
                    for (int i = 0; i < others.Count; i++)
                    {
                        var other = others[i];
                        float splashDamage = damage * 0.5f * other.SynergyDefense;
                        other.Instance.Damage(splashDamage);
                        if (splashDamage > 0.01f) _damageThisRound = true;
                        yield return new BattleEvent
                        {
                            Type = BattleEventType.SplashHit,
                            Actor = unit,
                            Target = other,
                            Amount = splashDamage,
                            Text = Loc.F("battle.log_splash", other.Instance.Def.Name, Mathf.RoundToInt(splashDamage))
                        };
                        if (!other.IsAlive)
                        {
                            yield return BattleEvent.Make(BattleEventType.Death, other, unit,
                                Loc.F("battle.log_death", other.Instance.Def.Name));
                        }
                    }
                }
            }

            if (lunge) yield return BattleEvent.Make(BattleEventType.AttackEnd, unit, target, "");
        }

        /// <summary>Прокрутить бой до конца без анимаций (для тестов и симуляций).</summary>
        public void RunToEnd()
        {
            var iterator = Run();
            int guard = 0;
            while (iterator.MoveNext())
            {
                guard++;
                if (guard > 200000) break;
            }
        }

        bool EvaluateEnd(out BattleSide winner)
        {
            bool playersAlive = Players.Any(u => u.IsAlive);
            bool enemiesAlive = Enemies.Any(u => u.IsAlive);
            winner = BattleSide.Player;

            if (playersAlive && enemiesAlive) return false;

            winner = enemiesAlive ? BattleSide.Enemy : BattleSide.Player;
            Finish(winner, null);
            return true;
        }

        void Finish(BattleSide winner, string reason)
        {
            Finished = true;
            PlayerWon = winner == BattleSide.Player;
            FinalText = PlayerWon ? Loc.T("battle.finish_win") : Loc.T("battle.finish_lose");
            if (!string.IsNullOrEmpty(reason)) FinalText += " (" + reason + ")";
        }

        static string BuildHitText(string targetName, float damage, float counter, bool stunned, float heal)
        {
            string text = Loc.F("battle.log_hit", targetName, Mathf.RoundToInt(damage));
            if (counter > 0.01f) text += Loc.F("battle.log_counter", Mathf.RoundToInt(counter));
            if (stunned) text += Loc.T("battle.log_stunned");
            if (heal > 0.01f) text += Loc.F("battle.log_heal", Mathf.RoundToInt(heal));
            return text;
        }

        static float HpFraction(List<BattleUnit> units)
        {
            float current = 0f;
            float max = 0f;
            foreach (var u in units)
            {
                current += Mathf.Max(0f, u.Instance.CurrentHP);
                max += Mathf.Max(1f, u.Instance.Stats.health);
            }
            return max <= 0f ? 0f : current / max;
        }

        /// <summary>Выбор цели: враги от меньшей агрессии к большей, каждый — 50%, последний — 100%.</summary>
        BattleUnit PickTarget(BattleUnit actor)
        {
            var candidates = Opponents(actor).Where(u => u.IsAlive).OrderBy(u => u.Aggression).ToList();
            if (candidates.Count == 0) return null;

            for (int i = 0; i < candidates.Count; i++)
            {
                if (i == candidates.Count - 1) return candidates[i];
                if (Random.value < 0.5f) return candidates[i];
            }
            return candidates[candidates.Count - 1];
        }

        /// <summary>Правило попадания/уклонения из п. 5.6 GDD.</summary>
        public static bool RollHit(float hitChance, float dodgeChance)
        {
            float difference = dodgeChance - hitChance;
            if (difference <= 0f) return true;
            if (difference > 100f) return false;
            return Random.value * 100f >= difference;
        }
    }
}
