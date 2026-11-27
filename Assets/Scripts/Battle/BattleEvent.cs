namespace AnimalArena
{
    public enum BattleEventType
    {
        RoundStart,
        Defend,
        AttackStart,
        Hit,
        Miss,
        SplashHit,
        Death,
        AttackEnd,
        RoundEnd,
        Finished
    }

    /// <summary>Событие боя — движок отдаёт их по одному, а экран боя анимирует.</summary>
    public class BattleEvent
    {
        public BattleEventType Type;
        public BattleUnit Actor;
        public BattleUnit Target;
        public float Amount;
        public float CounterAmount;
        public float HealAmount;
        public bool Stunned;
        public string Text;
        public BattleSide Winner;

        public static BattleEvent Make(BattleEventType type, BattleUnit actor, BattleUnit target, string text)
        {
            return new BattleEvent { Type = type, Actor = actor, Target = target, Text = text };
        }
    }
}
