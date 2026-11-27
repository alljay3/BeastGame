using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AnimalArena
{
    /// <summary>
    /// Экран боя: токены животных, полоски HP/выносливости и анимации.
    /// Защита — смена цвета, атака — резкий рывок к противнику со «столкновением».
    /// </summary>
    public class BattleScreen : ScreenBase
    {
        class UnitView
        {
            public BattleUnit Unit;
            public RectTransform Root;
            public Image Body;
            public Image Hp;
            public Image Sta;
            public Text Name;
            public Text Level;
            public Text HpText;
            public Text DefendBadge;
            public Color CategoryColor;
            public Vector2 Home;
        }

        const float BoardTop = 130f;
        const float BoardHeight = 720f;
        const float TokenW = 320f;
        const float TokenH = 104f;

        readonly List<UnitView> _views = new List<UnitView>();

        RectTransform _board;
        RectTransform _fx;
        Text _title;
        Text _roundText;
        Text _log;
        Text _playerLabel;
        Text _enemyLabel;
        Text _speedCaption;

        BattleEngine _engine;
        Action<bool> _onFinished;
        float _speed = 1f;
        Coroutine _battleRoutine;

        protected override void Build()
        {
            var bg = UiKit.Img(Root, "BattleBg", 0f, 0f, W, H, UiTheme.Hex("#0B0F16"), false);
            bg.gameObject.AddComponent<UiInteractive>(); // блокирует клики по экранам под боем

            UiKit.Img(Root, "TopBar", 0f, 0f, W, 96f, UiTheme.Panel, false);
            UiKit.Img(Root, "TopLine", 0f, 94f, W, 3f, UiTheme.Accent, false);

            _title = UiKit.Label(Root, "Title", "", 48f, 22f, 1200f, 56f, 30, UiTheme.Text,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            _roundText = UiKit.Label(Root, "Round", "РАУНД 0", 1380f, 24f, 480f, 52f, 26, UiTheme.Accent,
                TextAnchor.MiddleRight, FontStyle.Bold);

            _playerLabel = UiKit.Label(Root, "PlayerLabel", "ТВОЯ КОМАНДА", 170f, 98f, 420f, 28f, 20,
                UiTheme.Good, TextAnchor.MiddleLeft, FontStyle.Bold);
            _enemyLabel = UiKit.Label(Root, "EnemyLabel", "ПРОТИВНИК", 1330f, 98f, 420f, 28f, 20,
                UiTheme.Bad, TextAnchor.MiddleRight, FontStyle.Bold);

            _board = UiKit.Rect(Root, "Board", 0f, BoardTop, W, BoardHeight);
            UiKit.Label(_board, "Vs", "VS", 860f, 320f, 200f, 80f, 44, UiTheme.Alpha(UiTheme.Muted, 0.35f),
                TextAnchor.MiddleCenter, FontStyle.Bold);

            _fx = UiKit.Rect(Root, "Fx", 0f, 0f, W, H);

            UiKit.Img(Root, "BottomBar", 0f, 862f, W, 218f, UiTheme.Panel, false);
            UiKit.Img(Root, "BottomLine", 0f, 862f, W, 3f, UiTheme.PanelAlt, false);
            _log = UiKit.Label(Root, "Log", "", 120f, 888f, 1240f, 60f, 24, UiTheme.Text,
                TextAnchor.MiddleLeft);
            UiKit.Label(Root, "Hint", "Автобой · защита — смена цвета · атака — рывок к противнику",
                120f, 962f, 1240f, 40f, 19, UiTheme.Muted, TextAnchor.MiddleLeft);

            var speed = UiKit.Button(Root, "СКОРОСТЬ ×1", 1420f, 900f, 360f, 60f, UiTheme.PanelAlt,
                CycleSpeed, 24);
            _speedCaption = speed.Caption;
        }

        public void Play(string title, List<AnimalInstance> playerTeam, List<AnimalInstance> enemies,
                         Action<bool> onFinished)
        {
            if (_battleRoutine != null)
            {
                Game.StopCoroutine(_battleRoutine);
                _battleRoutine = null;
            }

            _title.text = title;
            _roundText.text = "РАУНД 0";
            _log.text = "Бой начинается…";
            _speed = 1f;
            UpdateSpeedLabel();
            _onFinished = onFinished;

            _engine = new BattleEngine(playerTeam, enemies);
            RebuildUnits();
            _battleRoutine = Game.StartCoroutine(RunRoutine());
        }

        void CycleSpeed()
        {
            if (_speed < 1.5f) _speed = 2f;
            else if (_speed < 3f) _speed = 4f;
            else _speed = 1f;
            UpdateSpeedLabel();
        }

        void UpdateSpeedLabel()
        {
            if (_speedCaption != null) _speedCaption.text = "СКОРОСТЬ ×" + Mathf.RoundToInt(_speed);
        }

        // --- Построение токенов ---

        void RebuildUnits()
        {
            for (int i = 0; i < _views.Count; i++)
            {
                if (_views[i].Root != null) UnityEngine.Object.Destroy(_views[i].Root.gameObject);
            }
            _views.Clear();

            BuildSide(_engine.Players, 170f);
            BuildSide(_engine.Enemies, 1430f);

            _playerLabel.text = "ТВОЯ КОМАНДА · " + _engine.Players.Count;
            _enemyLabel.text = "ПРОТИВНИК · " + _engine.Enemies.Count;
        }

        void BuildSide(List<BattleUnit> units, float x)
        {
            int count = units.Count;
            float spacing = count <= 1 ? 0f : Mathf.Min(120f, 640f / (count - 1));
            float total = spacing * (count - 1);
            float startCenter = BoardHeight * 0.5f - total * 0.5f;

            for (int i = 0; i < count; i++)
            {
                var unit = units[i];
                float y = startCenter + i * spacing - TokenH * 0.5f;

                var rt = UiKit.Rect(_board, "Unit_" + unit.Side + "_" + i, x, y, TokenW, TokenH);
                var view = new UnitView
                {
                    Unit = unit,
                    Root = rt,
                    Home = rt.anchoredPosition,
                    CategoryColor = CategoryInfo.Color(unit.Category)
                };

                view.Body = UiKit.Img(rt, "Body", 0f, 0f, TokenW, TokenH, view.CategoryColor);
                UiKit.Img(rt, "Side", unit.Side == BattleSide.Player ? 0f : TokenW - 6f, 0f, 6f, TokenH,
                    unit.Side == BattleSide.Player ? UiTheme.Good : UiTheme.Bad, false);

                view.Name = UiKit.Label(rt, "Name", unit.Instance.Def.Name, 16f, 8f, 240f, 30f, 21,
                    UiTheme.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
                view.Level = UiKit.Label(rt, "Level", "ур. " + unit.Instance.Level, 16f, 34f, 160f, 22f, 16,
                    UiTheme.Alpha(UiTheme.Text, 0.8f), TextAnchor.MiddleLeft);
                view.HpText = UiKit.Label(rt, "HpText", "", 150f, 46f, 154f, 18f, 16, UiTheme.Text,
                    TextAnchor.MiddleRight);
                view.Hp = UiKit.Bar(rt, "HpBar", 16f, 68f, 288f, 12f, UiTheme.Alpha(UiTheme.Bg, 0.8f),
                    unit.Side == BattleSide.Player ? UiTheme.HpBar : UiTheme.Bad);
                view.Sta = UiKit.Bar(rt, "StaBar", 16f, 84f, 288f, 6f, UiTheme.Alpha(UiTheme.Bg, 0.8f),
                    UiTheme.StaminaBar);
                view.DefendBadge = UiKit.Label(rt, "Defend", "ЗАЩ", 240f, 8f, 64f, 24f, 15,
                    UiTheme.Defend, TextAnchor.MiddleRight, FontStyle.Bold);

                _views.Add(view);
                RefreshUnit(view);
            }
        }

        void RefreshUnit(UnitView view)
        {
            if (view == null) return;
            var instance = view.Unit.Instance;
            bool dead = !instance.IsAlive;

            Color body = view.CategoryColor;
            if (dead) body = Color.Lerp(UiTheme.Bad, UiTheme.Bg, 0.72f);
            else if (view.Unit.IsDefending) body = Color.Lerp(body, UiTheme.Defend, 0.6f);
            view.Body.color = body;

            UiKit.SetBar(view.Hp, instance.HpPercent);
            UiKit.SetBar(view.Sta, instance.StaminaPercent);
            view.HpText.text = Mathf.CeilToInt(instance.CurrentHP) + "/" + Mathf.RoundToInt(instance.Stats.health);
            view.Name.color = dead ? UiTheme.Muted : UiTheme.Text;
            view.Level.text = dead ? "ур. " + instance.Level + " · выбыл" : "ур. " + instance.Level;
            view.DefendBadge.gameObject.SetActive(view.Unit.IsDefending && !dead);
        }

        UnitView FindView(BattleUnit unit)
        {
            for (int i = 0; i < _views.Count; i++)
            {
                if (_views[i].Unit == unit) return _views[i];
            }
            return null;
        }

        // --- Основной цикл боя ---

        IEnumerator RunRoutine()
        {
            yield return Wait(0.35f);

            var iterator = _engine.Run();
            while (iterator.MoveNext())
            {
                var ev = iterator.Current;
                UnitView actorView = ev.Actor != null ? FindView(ev.Actor) : null;
                UnitView targetView = ev.Target != null ? FindView(ev.Target) : null;

                switch (ev.Type)
                {
                    case BattleEventType.RoundStart:
                        _roundText.text = "РАУНД " + _engine.Round;
                        _log.text = "Раунд " + _engine.Round + " — бойцы выбирают действия";
                        yield return Wait(0.2f);
                        break;

                    case BattleEventType.Defend:
                        if (actorView != null)
                        {
                            RefreshUnit(actorView);
                            PopupAt(actorView, "ЗАЩИТА", UiTheme.Defend, 22);
                        }
                        _log.text = ev.Text;
                        yield return Wait(0.35f);
                        break;

                    case BattleEventType.AttackStart:
                        if (actorView != null) yield return Lunge(actorView, targetView, 0.16f);
                        break;

                    case BattleEventType.Hit:
                        if (targetView != null)
                        {
                            RefreshUnit(targetView);
                            PopupAt(targetView, "-" + Mathf.RoundToInt(ev.Amount), UiTheme.Bad, 40);
                            Game.StartCoroutine(Shake(targetView, 0.2f));
                        }
                        if (ev.CounterAmount > 0.01f && actorView != null)
                        {
                            RefreshUnit(actorView);
                            PopupAt(actorView, "-" + Mathf.RoundToInt(ev.CounterAmount), UiTheme.Accent, 24);
                        }
                        if (ev.HealAmount > 0.01f && actorView != null)
                        {
                            RefreshUnit(actorView);
                            PopupAt(actorView, "+" + Mathf.RoundToInt(ev.HealAmount), UiTheme.Good, 22);
                        }
                        if (ev.Stunned && targetView != null) PopupAt(targetView, "ОГЛУШЁН", UiTheme.Defend, 22);
                        _log.text = ev.Text;
                        yield return Wait(0.22f);
                        break;

                    case BattleEventType.SplashHit:
                        if (targetView != null)
                        {
                            RefreshUnit(targetView);
                            PopupAt(targetView, "-" + Mathf.RoundToInt(ev.Amount), UiTheme.Bad, 28);
                        }
                        _log.text = ev.Text;
                        yield return Wait(0.12f);
                        break;

                    case BattleEventType.AttackEnd:
                        if (actorView != null) yield return Retract(actorView, 0.12f);
                        break;

                    case BattleEventType.Miss:
                        if (targetView != null)
                        {
                            PopupAt(targetView, "ПРОМАХ", UiTheme.Muted, 30);
                            Game.StartCoroutine(Shake(targetView, 0.12f));
                        }
                        _log.text = ev.Text;
                        yield return Wait(0.15f);
                        break;

                    case BattleEventType.Death:
                        if (targetView != null)
                        {
                            RefreshUnit(targetView);
                            PopupAt(targetView, "ПОВЕРЖЕН", UiTheme.Bad, 26);
                        }
                        _log.text = ev.Text;
                        yield return Wait(0.25f);
                        break;

                    case BattleEventType.RoundEnd:
                        for (int i = 0; i < _views.Count; i++) RefreshUnit(_views[i]);
                        yield return Wait(0.12f);
                        break;

                    case BattleEventType.Finished:
                        _roundText.text = "БОЙ ОКОНЧЕН";
                        _log.text = ev.Text;
                        yield return Wait(0.3f);
                        break;
                }
            }

            yield return Wait(0.5f);

            _battleRoutine = null;
            var callback = _onFinished;
            _onFinished = null;
            if (callback != null) callback(_engine.PlayerWon);
        }

        // --- Анимации ---

        IEnumerator Lunge(UnitView actor, UnitView target, float duration)
        {
            if (actor == null) yield break;

            float targetX = target != null ? target.Home.x : (actor.Unit.Side == BattleSide.Player ? 1430f : 170f);
            float destinationX = actor.Unit.Side == BattleSide.Player ? targetX - TokenW - 12f : targetX + TokenW + 12f;

            Vector2 from = actor.Root.anchoredPosition;
            Vector2 to = new Vector2(destinationX, from.y);
            yield return Move(actor.Root, from, to, duration);
        }

        IEnumerator Retract(UnitView actor, float duration)
        {
            if (actor == null || actor.Root == null) yield break;
            yield return Move(actor.Root, actor.Root.anchoredPosition, actor.Home, duration);
        }

        IEnumerator Shake(UnitView view, float duration)
        {
            if (view == null || view.Root == null) yield break;
            Vector2 basePosition = view.Root.anchoredPosition;
            float t = 0f;
            while (t < duration)
            {
                if (view.Root == null) yield break;
                t += Time.deltaTime * Mathf.Max(1f, _speed);
                float damping = 1f - Mathf.Clamp01(t / duration);
                view.Root.anchoredPosition = basePosition + new Vector2(Mathf.Sin(t * 90f) * 12f * damping, 0f);
                yield return null;
            }
            if (view.Root != null) view.Root.anchoredPosition = basePosition;
        }

        IEnumerator Move(RectTransform rt, Vector2 from, Vector2 to, float duration)
        {
            float t = 0f;
            while (t < duration)
            {
                if (rt == null) yield break;
                t += Time.deltaTime * Mathf.Max(1f, _speed);
                rt.anchoredPosition = Vector2.Lerp(from, to, Mathf.Clamp01(t / duration));
                yield return null;
            }
            if (rt != null) rt.anchoredPosition = to;
        }

        IEnumerator Wait(float seconds)
        {
            float t = 0f;
            while (t < seconds)
            {
                t += Time.deltaTime * Mathf.Max(1f, _speed);
                yield return null;
            }
        }

        void PopupAt(UnitView view, string text, Color color, int size)
        {
            if (view == null || view.Root == null || _fx == null) return;

            Vector2 position = view.Root.anchoredPosition;
            float centerX = position.x + TokenW * 0.5f;
            float top = BoardTop - position.y + 14f;

            var label = UiKit.Label(_fx, "Popup", text, centerX - 150f, top, 300f, 56f, size, color,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            Game.StartCoroutine(FloatPopup(label, 0.95f));
        }

        IEnumerator FloatPopup(Text label, float duration)
        {
            if (label == null) yield break;
            var rt = label.rectTransform;
            Vector2 start = rt.anchoredPosition;
            Color color = label.color;
            float t = 0f;

            while (t < duration)
            {
                if (label == null) yield break;
                t += Time.deltaTime * Mathf.Max(1f, _speed);
                float p = Mathf.Clamp01(t / duration);
                rt.anchoredPosition = start + new Vector2(0f, 56f * p);
                label.color = new Color(color.r, color.g, color.b, 1f - p * p);
                yield return null;
            }

            if (label != null) UnityEngine.Object.Destroy(label.gameObject);
        }
    }
}
