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
            public Image Art;
            public Image Shadow;
            public Image Hp;
            public Image Sta;
            public Text Name;
            public Text Level;
            public Text HpText;
            public Text DefendBadge;
            public Color CategoryColor;
            public bool UsesSprite;
            public Vector2 Home;
            public float Height;
        }

        const float BoardTop = 130f;
        const float BoardHeight = 720f;
        const float TokenW = 240f;

        readonly List<UnitView> _views = new List<UnitView>();

        RectTransform _board;
        RectTransform _fx;
        RectTransform _pauseLayer;
        Text _title;
        Text _roundText;
        Text _log;
        Text _playerLabel;
        Text _enemyLabel;
        Text _speedCaption;

        BattleEngine _engine;
        Action<bool> _onFinished;
        float _speed = 1f;
        float _savedTimeScale = 1f;
        bool _paused;
        Coroutine _battleRoutine;

        protected override void Build()
        {
            var arenaArt = GameArt.Arena;
            if (arenaArt != null) UiKit.ImgSprite(Root, "ArenaBg", 0f, 0f, W, H, arenaArt, false);

            var bg = UiKit.Img(Root, "BattleBg", 0f, 0f, W, H,
                arenaArt != null ? new Color(0f, 0f, 0f, 0.42f) : UiTheme.Hex("#0B0F16"), false);
            bg.gameObject.AddComponent<UiInteractive>(); // блокирует клики по экранам под боем

            UiKit.Img(Root, "TopBar", 0f, 0f, W, 96f, new Color(0.06f, 0.07f, 0.09f, 0.88f), false);
            UiKit.Img(Root, "TopLine", 0f, 94f, W, 3f, UiTheme.Accent, false);
            UiKit.Img(Root, "TopFade", 0f, 96f, W, 70f, new Color(0f, 0f, 0f, 0.28f), false);

            _title = UiKit.Label(Root, "Title", "", 48f, 22f, 1200f, 56f, 30, UiTheme.Text,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            _roundText = UiKit.Label(Root, "Round", Loc.F("battle.round", 0), 1380f, 24f, 480f, 52f, 26, UiTheme.Accent,
                TextAnchor.MiddleRight, FontStyle.Bold);

            UiKit.Img(Root, "PlayerLabelBg", 160f, 96f, 440f, 32f, new Color(0f, 0f, 0f, 0.45f));
            _playerLabel = UiKit.Label(Root, "PlayerLabel", Loc.T("battle.player_team"), 170f, 98f, 420f, 28f, 20,
                UiTheme.Good, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.Img(Root, "EnemyLabelBg", 1320f, 96f, 440f, 32f, new Color(0f, 0f, 0f, 0.45f));
            _enemyLabel = UiKit.Label(Root, "EnemyLabel", Loc.T("battle.enemy"), 1330f, 98f, 420f, 28f, 20,
                UiTheme.Bad, TextAnchor.MiddleRight, FontStyle.Bold);

            _board = UiKit.Rect(Root, "Board", 0f, BoardTop, W, BoardHeight);
            UiKit.Label(_board, "Vs", Loc.T("battle.vs"), 860f, 320f, 200f, 80f, 30,
                UiTheme.Alpha(UiTheme.Muted, 0.35f), TextAnchor.MiddleCenter, FontStyle.Bold);

            _fx = UiKit.Rect(Root, "Fx", 0f, 0f, W, H);

            _pauseLayer = UiKit.Rect(Root, "PauseLayer", 0f, 0f, W, H);
            _pauseLayer.gameObject.SetActive(false);

            UiKit.Img(Root, "BottomBar", 0f, 862f, W, 218f, new Color(0.06f, 0.07f, 0.09f, 0.88f), false);
            UiKit.Img(Root, "BottomLine", 0f, 862f, W, 3f, UiTheme.PanelAlt, false);
            _log = UiKit.Label(Root, "Log", "", 120f, 888f, 1240f, 60f, 24, UiTheme.Text,
                TextAnchor.MiddleLeft);
            UiKit.Label(Root, "Hint", Loc.T("battle.hint"),
                120f, 962f, 1240f, 40f, 19, UiTheme.Muted, TextAnchor.MiddleLeft);

            var speed = UiKit.Button(Root, Loc.F("battle.speed", 1), 1420f, 900f, 360f, 60f, UiTheme.PanelAlt,
                CycleSpeed, 24);
            _speedCaption = speed.Caption;
            Tutorial.Mark(speed.Hit, "battle.speed");
        }

        public void Play(string title, List<AnimalInstance> playerTeam, List<AnimalInstance> enemies,
                         Action<bool> onFinished)
        {
            if (_battleRoutine != null)
            {
                Game.StopCoroutine(_battleRoutine);
                _battleRoutine = null;
            }

            if (_paused) CloseUnitCard();

            _title.text = title;
            _roundText.text = Loc.F("battle.round", 0);
            _log.text = Loc.T("battle.log_start");
            // Обучающий бой не должен тянуться: сразу ×2, игрок может ускорить до ×4.
            _speed = Tutorial.Active ? 2f : 1f;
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
            if (_speedCaption != null) _speedCaption.text = Loc.F("battle.speed", Mathf.RoundToInt(_speed));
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

            _playerLabel.text = Loc.F("battle.player_label", _engine.Players.Count);
            _enemyLabel.text = Loc.F("battle.enemy_label", _engine.Enemies.Count);
        }

        void BuildSide(List<BattleUnit> units, float x)
        {
            int count = units.Count;
            // Животные в бою крупнее: до трёх бойцов — в 1.5 раза, дальше прижимаемся к размеру поля.
            float tokenH = count <= 3 ? 198f : (count == 4 ? 176f : 148f);
            float spacing = count <= 1 ? 0f : Mathf.Min(tokenH + 8f, (BoardHeight - tokenH) / (count - 1));
            float total = spacing * (count - 1);
            float startCenter = BoardHeight * 0.5f - total * 0.5f;

            for (int i = 0; i < count; i++)
            {
                var unit = units[i];
                float y = startCenter + i * spacing - tokenH * 0.5f;

                var rt = UiKit.Rect(_board, "Unit_" + unit.Side + "_" + i, x, y, TokenW, tokenH);
                var view = new UnitView
                {
                    Unit = unit,
                    Root = rt,
                    Home = rt.anchoredPosition,
                    CategoryColor = CategoryInfo.Color(unit.Category),
                    Height = tokenH
                };

                // Полоски здоровья и выносливости — сверху, на компактной подложке.
                const float infoH = 66f;
                UiKit.Img(rt, "BarsBg", 0f, 0f, TokenW, infoH, new Color(0.04f, 0.05f, 0.07f, 0.72f));
                Color nameColor = unit.Instance.Def.IsUnique
                    ? UiTheme.Unique
                    : CategoryInfo.TextColor(unit.Category);
                view.Name = UiKit.Label(rt, "Name", unit.Instance.Def.Name, 8f, 2f, TokenW - 72f, 26f, 21,
                    nameColor, TextAnchor.MiddleLeft, FontStyle.Bold);
                // Длинные имена не переносим на вторую строку — они ужимаются по ширине плашки.
                view.Name.horizontalOverflow = HorizontalWrapMode.Overflow;
                UiKit.AllowShrink(view.Name, 14);
                view.DefendBadge = UiKit.Label(rt, "Defend", Loc.T("battle.defend_badge"), TokenW - 64f, 2f, 56f, 26f, 17,
                    UiTheme.Defend, TextAnchor.MiddleRight, FontStyle.Bold);
                view.Level = UiKit.Label(rt, "Level", Loc.F("battle.level", unit.Instance.Level), 8f, 30f, 92f, 20f, 17,
                    UiTheme.Alpha(UiTheme.Text, 0.82f), TextAnchor.MiddleLeft);
                UiKit.AllowShrink(view.Level, 12);
                view.HpText = UiKit.Label(rt, "HpText", "", 106f, 30f, TokenW - 116f, 20f, 17,
                    UiTheme.StatHealth, TextAnchor.MiddleRight);
                view.Hp = UiKit.Bar(rt, "HpBar", 10f, 52f, TokenW - 20f, 8f, UiTheme.Alpha(UiTheme.Bg, 0.85f),
                    unit.Side == BattleSide.Player ? UiTheme.HpBar : UiTheme.Bad);
                view.Sta = UiKit.Bar(rt, "StaBar", 10f, 62f, TokenW - 20f, 6f, UiTheme.Alpha(UiTheme.Bg, 0.85f),
                    UiTheme.StaminaBar);

                // Само животное — без карточки, целиком на поле.
                float artSize = tokenH - infoH;
                float artX = (TokenW - artSize) * 0.5f;
                float artY = infoH;

                view.Shadow = UiKit.Img(rt, "Shadow", (TokenW - 100f) * 0.5f, artY + artSize - 16f, 100f, 18f,
                    new Color(0f, 0f, 0f, 0.30f));

                var sprite = GameArt.Animal(unit.Instance.Def.Id);
                view.UsesSprite = sprite != null;
                if (sprite != null)
                {
                    view.Art = UiKit.ImgSprite(rt, "Art", artX, artY, artSize, artSize, sprite, true);
                }
                else
                {
                    view.Art = UiKit.Img(rt, "Art", artX + artSize * 0.12f, artY + artSize * 0.12f,
                        artSize * 0.76f, artSize * 0.76f, view.CategoryColor);
                }

                // Противники стоят справа и смотрят влево — в сторону команды игрока.
                if (unit.Side == BattleSide.Enemy)
                {
                    var artRect = view.Art.rectTransform;
                    artRect.localScale = new Vector3(-1f, 1f, 1f);
                    // Пивот спрайта слева: после отражения сдвигаем на ширину, чтобы не «уехал».
                    artRect.anchoredPosition += new Vector2(artRect.sizeDelta.x, 0f);
                }

                var hit = rt.gameObject.AddComponent<UiInteractive>();
                hit.Click = delegate { ShowUnitCard(view); };
                if (unit.Side == BattleSide.Enemy) Tutorial.Mark(hit, "battle.enemy");

                _views.Add(view);
                RefreshUnit(view);
            }
        }

        void RefreshUnit(UnitView view)
        {
            if (view == null) return;
            var instance = view.Unit.Instance;
            bool dead = !instance.IsAlive;

            // Выбывшие животные полностью исчезают с поля боя.
            view.Root.gameObject.SetActive(!dead);

            Color tint = Color.white;
            if (view.Unit.IsDefending) tint = Color.Lerp(tint, UiTheme.Defend, 0.65f);
            if (dead) tint = new Color(0.35f, 0.35f, 0.4f, 0.45f);
            if (!view.UsesSprite && !dead)
            {
                tint = view.Unit.IsDefending ? Color.Lerp(view.CategoryColor, UiTheme.Defend, 0.65f) : view.CategoryColor;
            }
            else if (!view.UsesSprite && dead)
            {
                tint = Color.Lerp(UiTheme.Bad, UiTheme.Bg, 0.7f);
            }
            view.Art.color = tint;
            view.Shadow.enabled = !dead;

            UiKit.SetBar(view.Hp, instance.HpPercent);
            UiKit.SetBar(view.Sta, instance.StaminaPercent);
            view.HpText.text = Mathf.CeilToInt(instance.CurrentHP) + "/" + Mathf.RoundToInt(instance.Stats.health);
            view.Name.color = dead ? UiTheme.Muted : UiTheme.Text;
            view.Level.text = dead
                ? Loc.F("battle.dead_level", instance.Level)
                : Loc.F("battle.level", instance.Level);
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

        // --- Пауза и карточка животного ---

        public bool CloseCardIfOpen()
        {
            if (!_paused) return false;
            CloseUnitCard();
            return true;
        }

        void ShowUnitCard(UnitView view)
        {
            if (_paused || view == null || view.Unit == null) return;

            _paused = true;
            _savedTimeScale = Time.timeScale;
            Time.timeScale = 0f;

            ClearPauseLayer();
            _pauseLayer.gameObject.SetActive(true);

            var dim = UiKit.Img(_pauseLayer, "Dim", 0f, 0f, W, H, new Color(0f, 0f, 0f, 0.55f), false);
            var dimHit = dim.gameObject.AddComponent<UiInteractive>();
            dimHit.Click = CloseUnitCard;
            Tutorial.Mark(dimHit, "battle.dim");

            // Курсор обучения должен указывать на свободное место, а не на саму карточку.
            var dimHint = UiKit.Rect(_pauseLayer, "DimHint", 760f, 760f, 400f, 60f);
            Tutorial.Mark(dimHint, "battle.dim");

            // Карточка всегда выезжает сверху по центру, под верхней панелью.
            const float cardW = 760f;
            const float cardH = 520f;
            const float cardX = (W - cardW) * 0.5f;
            const float cardY = 104f;

            var panel = UiKit.Img(_pauseLayer, "UnitCard", cardX, cardY, cardW, cardH,
                new Color(0.06f, 0.07f, 0.10f, 0.97f));
            panel.gameObject.AddComponent<UiInteractive>(); // клик по карточке не закрывает

            UiKit.Img(panel.transform, "AccentBar", 0f, 0f, cardW, 5f, view.CategoryColor, false);
            Color cardNameColor = view.Unit.Instance.Def.IsUnique
                ? UiTheme.Unique
                : CategoryInfo.TextColor(view.Unit.Instance.Def.Category);
            UiKit.Label(panel.transform, "Name", view.Unit.Instance.Def.Name, 20f, 14f, cardW - 150f, 34f, 26,
                cardNameColor, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.Label(panel.transform, "Pause", Loc.T("battle.pause"), cardW - 140f, 18f, 120f, 26f, 14,
                UiTheme.Accent, TextAnchor.MiddleRight, FontStyle.Bold);

            var stats = UiKit.Label(panel.transform, "Stats", AnimalCardText.BuildStats(view.Unit.Instance),
                20f, 62f, 336f, 424f, 18, UiTheme.Text, TextAnchor.UpperLeft);
            stats.lineSpacing = 0.8f;
            UiKit.AllowShrink(stats, 13);

            var skills = UiKit.Label(panel.transform, "Skills", AnimalCardText.BuildSkills(view.Unit.Instance),
                372f, 62f, 368f, 424f, 18, UiTheme.Text, TextAnchor.UpperLeft);
            skills.lineSpacing = 0.8f;
            UiKit.AllowShrink(skills, 13);

            UiKit.Label(panel.transform, "CloseHint", Loc.T("battle.close_hint"),
                20f, cardH - 26f, cardW - 40f, 18f, 12, UiTheme.Muted, TextAnchor.MiddleLeft);

            Tutorial.OnBattleCardOpened();
        }

        void CloseUnitCard()
        {
            Time.timeScale = _savedTimeScale <= 0f ? 1f : _savedTimeScale;
            _paused = false;
            ClearPauseLayer();
            _pauseLayer.gameObject.SetActive(false);
            Tutorial.OnBattleCardClosed();
        }

        void ClearPauseLayer()
        {
            for (int i = _pauseLayer.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.Destroy(_pauseLayer.GetChild(i).gameObject);
            }
        }

        // --- Основной цикл боя ---

        IEnumerator RunRoutine()
        {
            // В обучении бой ждёт, пока игрок изучит карточку противника.
            while (Tutorial.BattleHeld) yield return null;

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
                        _roundText.text = Loc.F("battle.round", _engine.Round);
                        _log.text = Loc.F("battle.round_start_log", _engine.Round);
                        yield return Wait(0.2f);
                        break;

                    case BattleEventType.Defend:
                        Sfx.PlayDefend();
                        if (actorView != null)
                        {
                            RefreshUnit(actorView);
                            PopupAt(actorView, Loc.T("battle.popup_defend"), UiTheme.Defend, 22);
                        }
                        _log.text = ev.Text;
                        yield return Wait(0.35f);
                        break;

                    case BattleEventType.AttackStart:
                        Sfx.PlayAttack();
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
                        if (ev.Stunned && targetView != null) PopupAt(targetView, Loc.T("battle.popup_stunned"), UiTheme.Defend, 22);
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
                        Sfx.PlayDodge();
                        if (targetView != null)
                        {
                            PopupAt(targetView, Loc.T("battle.popup_miss"), UiTheme.Muted, 30);
                            Game.StartCoroutine(Shake(targetView, 0.12f));
                        }
                        _log.text = ev.Text;
                        yield return Wait(0.15f);
                        break;

                    case BattleEventType.Death:
                        if (targetView != null)
                        {
                            RefreshUnit(targetView);
                            PopupAt(targetView, Loc.T("battle.popup_dead"), UiTheme.Bad, 26);
                        }
                        _log.text = ev.Text;
                        yield return Wait(0.25f);
                        break;

                    case BattleEventType.RoundEnd:
                        for (int i = 0; i < _views.Count; i++) RefreshUnit(_views[i]);
                        yield return Wait(0.12f);
                        break;

                    case BattleEventType.Finished:
                        if (ev.Winner == BattleSide.Player) Sfx.PlayVictory();
                        else Sfx.PlayDefeat();
                        _roundText.text = Loc.T("battle.finished");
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
            duration *= GameConfig.BattlePaceScale;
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
            seconds *= GameConfig.BattlePaceScale;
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
            float top = BoardTop - position.y + 44f;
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
