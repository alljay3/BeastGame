using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AnimalArena
{
    /// <summary>
    /// Якорь обучения: к центру этого RectTransform обучение ставит значок курсора.
    /// Якорь активен только пока активен его GameObject, поэтому достаточно повесить его
    /// на элемент экрана — скрытые экраны автоматически перестают участвовать.
    /// </summary>
    public class TutorialAnchor : MonoBehaviour
    {
        public string Id;
        public RectTransform Rect;

        static readonly List<TutorialAnchor> All = new List<TutorialAnchor>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            All.Clear();
        }

        void Awake()
        {
            Rect = transform as RectTransform;
        }

        void OnEnable()
        {
            if (!All.Contains(this)) All.Add(this);
        }

        void OnDisable()
        {
            All.Remove(this);
        }

        /// <summary>Последний зарегистрированный (самый верхний) активный якорь с таким id.</summary>
        public static TutorialAnchor Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = All.Count - 1; i >= 0; i--)
            {
                var anchor = All[i];
                if (anchor == null)
                {
                    All.RemoveAt(i);
                    continue;
                }
                if (anchor.Id == id && anchor.isActiveAndEnabled && anchor.Rect != null) return anchor;
            }
            return null;
        }
    }

    /// <summary>
    /// Пошаговое обучение со значком курсора.
    ///
    /// Сценарий: ферма → Стойло 2 ур. → магазин → черепаха → перетаскивание в боевой слот →
    /// арена → бой → клик по животному противника → клик по экрану → конец боя.
    /// Пока обучение не пройдено, прогресс при запуске обнуляется и обучение идёт с начала.
    /// Все прочие элементы интерфейса на время обучения заблокированы.
    /// </summary>
    public static class Tutorial
    {
        public const string PrefsKey = "AnimalArena.Tutorial.Completed.v1";
        public const string PopupOkId = "popup.ok";

        /// <summary>Кнопка звука: её можно нажимать на любом шаге обучения.</summary>
        public const string SoundId = "ui.sound";

        // id элементов, на которые можно нажимать/указывать
        const string CityFarm = "city.farm";
        const string CityShop = "city.shop";
        const string CityArena = "city.arena";
        const string ScreenBack = "screen.back";
        const string FarmStable = "farm.upgrade.stable";
        const string FarmStorage0 = "farm.storage.0";
        const string FarmTeam0 = "farm.team.0";
        const string ShopTurtle = "shop.animal.turtle";
        const string ArenaLevel0 = "arena.level.0";
        const string BattleEnemy = "battle.enemy";
        const string BattleDim = "battle.dim";

        enum Step
        {
            ClickFarm = 0,
            BuildStable,
            GoToShop,
            BuyTurtle,
            ToTeam,
            DragToTeam,
            GoToArena,
            StartFight,
            ClickEnemy,
            CloseCard,
            WatchBattle
        }

        sealed class StepInfo
        {
            public Step Step;
            public string CaptionKey;
            public string[] Pointers;
            public string[] Allowed;

            public StepInfo(Step step, string captionKey, string[] pointers, string[] allowed)
            {
                Step = step;
                CaptionKey = captionKey;
                Pointers = pointers;
                Allowed = allowed;
            }
        }

        static readonly StepInfo[] Steps =
        {
            new StepInfo(Step.ClickFarm, "tutorial.step_farm",
                new[] { CityFarm }, new[] { CityFarm }),

            new StepInfo(Step.BuildStable, "tutorial.step_stable",
                new[] { FarmStable }, new[] { FarmStable }),

            new StepInfo(Step.GoToShop, "tutorial.step_shop",
                new[] { ScreenBack, CityShop }, new[] { ScreenBack, CityShop }),

            new StepInfo(Step.BuyTurtle, "tutorial.step_turtle",
                new[] { ShopTurtle }, new[] { ShopTurtle }),

            new StepInfo(Step.ToTeam, "tutorial.step_team",
                new[] { ScreenBack, CityFarm }, new[] { ScreenBack, CityFarm }),

            new StepInfo(Step.DragToTeam, "tutorial.step_drag",
                new[] { FarmTeam0 }, new[] { FarmTeam0, FarmStorage0 }),

            new StepInfo(Step.GoToArena, "tutorial.step_arena",
                new[] { ScreenBack, CityArena }, new[] { ScreenBack, CityArena }),

            new StepInfo(Step.StartFight, "tutorial.step_fight",
                new[] { ArenaLevel0 }, new[] { ArenaLevel0 }),

            new StepInfo(Step.ClickEnemy, "tutorial.step_enemy",
                new[] { BattleEnemy }, new[] { BattleEnemy }),

            new StepInfo(Step.CloseCard, "tutorial.step_close",
                new[] { BattleDim }, new[] { BattleDim }),

            new StepInfo(Step.WatchBattle, "tutorial.step_watch",
                new string[0], new[] { "battle.speed" })
        };

        public static bool Active { get; private set; }

        /// <summary>
        /// В обучении бой стоит на паузе, пока игрок не откроет карточку противника
        /// и не закроет её: так новичок гарантированно увидит подсказки, а не конец боя.
        /// </summary>
        public static bool BattleHeld
        {
            get { return Active && _index < (int)Step.WatchBattle; }
        }

        /// <summary>Номер текущего шага (с нуля) — для отладки и автотестов.</summary>
        public static int CurrentStepIndex { get { return _index; } }

        /// <summary>Количество шагов обучения.</summary>
        public static int StepCount { get { return Steps.Length; } }

        public static bool IsCompleted
        {
            get { return PlayerPrefs.GetInt(PrefsKey, 0) == 1; }
        }

        // Кончик указательного пальца в спрайте tap.png (нормализованные координаты
        // от левого нижнего угла видимой области спрайта). Пивот ставим в эту точку,
        // чтобы палец указывал кончиком ровно на цель, а не перекрывал её ладонью.
        static readonly Vector2 TapTipPivot = new Vector2(0.297f, 0.964f);

        static GameRoot _game;
        static PlayerProfile _profile;
        static RectTransform _layer;
        static RectTransform _pointer;
        static Image _pointerImage;
        static RectTransform _banner;
        static Text _caption;
        static int _index;

        // --- Жизненный цикл ---

        /// <summary>Запуск обучения. pending = прогресс обнулён и обучение нужно пройти с начала.</summary>
        public static void Begin(GameRoot game, bool pending)
        {
            _game = game;
            _profile = game != null ? game.Profile : null;
            _index = 0;
            Active = pending;

            if (!Active)
            {
                HidePointer();
                return;
            }

            EnsureUi();
            RefreshCaption();
            RefreshPointer();
        }

        /// <summary>Пересоздание UI обучения после domain reload.</summary>
        public static void Rebind(GameRoot game)
        {
            _game = game;
            _layer = null;
            _pointer = null;
            _pointerImage = null;
            _banner = null;
            _caption = null;
            if (Active)
            {
                EnsureUi();
                RefreshCaption();
            }
        }

        /// <summary>
        /// Перезапуск активного обучения с первого шага (например, после перестройки
        /// UI при смене языка). Прогресс игрока не сбрасывается.
        /// </summary>
        public static void Restart()
        {
            if (!Active) return;

            _index = 0;
            EnsureUi();
            RefreshCaption();
            RefreshPointer();
        }

        public static void Tick()
        {
            if (!Active) return;

            EnsureUi();
            PollConditions();
            RefreshPointer();

            if (_pointer != null)
            {
                float t = Time.unscaledTime;
                float pulse = 1f + Mathf.Sin(t * 5.5f) * 0.09f;
                _pointer.localScale = new Vector3(pulse, pulse, 1f);
            }
        }

        /// <summary>Смена экрана — часть шагов завершается именно переходом.</summary>
        public static void OnScreenShown(string screenName)
        {
            if (!Active) return;

            switch (Steps[_index].Step)
            {
                case Step.ClickFarm:
                    if (screenName == "FarmScreen") SetStep(Step.BuildStable);
                    break;
                case Step.GoToShop:
                    if (screenName == "ShopScreen") SetStep(Step.BuyTurtle);
                    break;
                case Step.ToTeam:
                    if (screenName == "FarmScreen") SetStep(Step.DragToTeam);
                    break;
                case Step.GoToArena:
                    if (screenName == "ArenaScreen") SetStep(Step.StartFight);
                    break;
                case Step.StartFight:
                    if (screenName == "BattleScreen") SetStep(Step.ClickEnemy);
                    break;
            }

            RefreshPointer();
        }

        /// <summary>Открыта карточка животного в бою.</summary>
        public static void OnBattleCardOpened()
        {
            if (!Active) return;
            if (Steps[_index].Step == Step.ClickEnemy) SetStep(Step.CloseCard);
        }

        /// <summary>Карточка животного в бою закрыта.</summary>
        public static void OnBattleCardClosed()
        {
            if (!Active) return;
            if (Steps[_index].Step == Step.CloseCard) SetStep(Step.WatchBattle);
        }

        /// <summary>Бой завершён (победа или поражение в обучении) — обучение пройдено.</summary>
        public static void Complete()
        {
            if (!Active) return;

            Active = false;
            PlayerPrefs.SetInt(PrefsKey, 1);
            PlayerPrefs.Save();

            HidePointer();
            if (_banner != null) _banner.gameObject.SetActive(false);

            if (GameRoot.Instance != null) GameRoot.Instance.Toast(Loc.T("tutorial.done"));
            SaveManager.SaveNow();
        }

        /// <summary>
        /// Обучение уже пройдено в загруженном сохранении (например, пришло из облака
        /// с другого устройства). Запоминаем это и мягко отключаем текущее обучение.
        /// </summary>
        public static void MarkCompletedFromSave()
        {
            if (!IsCompleted)
            {
                PlayerPrefs.SetInt(PrefsKey, 1);
                PlayerPrefs.Save();
            }

            if (!Active) return;

            Active = false;
            HidePointer();
            if (_banner != null) _banner.gameObject.SetActive(false);
        }

        public static void ResetProgressFlag()
        {
            PlayerPrefs.DeleteKey(PrefsKey);
            PlayerPrefs.Save();
        }

        // --- Блокировка «всего лишнего» ---

        /// <summary>true — элемент нельзя нажимать во время обучения.</summary>
        public static bool Blocks(UiInteractive target)
        {
            if (!Active || target == null) return false;

            string id = target.TutorialId;
            if (id == PopupOkId) return false; // попапы (например, поражение) всегда можно закрыть
            if (id == SoundId) return false;   // звук можно включать/выключать в любой момент
            if (string.IsNullOrEmpty(id)) return true;

            var allowed = Steps[_index].Allowed;
            for (int i = 0; i < allowed.Length; i++)
            {
                if (allowed[i] == id) return false;
            }
            return true;
        }

        /// <summary>Помечает интерактивный элемент как цель/якорь обучения.</summary>
        public static void Mark(UiInteractive hit, string id)
        {
            if (hit == null) return;
            hit.TutorialId = id;
            var anchor = hit.gameObject.GetComponent<TutorialAnchor>();
            if (anchor == null) anchor = hit.gameObject.AddComponent<TutorialAnchor>();
            anchor.Id = id;
        }

        /// <summary>Помечает просто прямоугольник (без клика) как якорь обучения.</summary>
        public static void Mark(RectTransform rect, string id)
        {
            if (rect == null) return;
            var anchor = rect.gameObject.GetComponent<TutorialAnchor>();
            if (anchor == null) anchor = rect.gameObject.AddComponent<TutorialAnchor>();
            anchor.Id = id;
        }

        // --- Внутреннее ---

        static void SetStep(Step step)
        {
            _index = (int)step;
            RefreshCaption();
            RefreshPointer();
        }

        static void PollConditions()
        {
            if (_profile == null) return;

            switch (Steps[_index].Step)
            {
                case Step.BuildStable:
                    if (_profile.StableLevel >= 2) SetStep(Step.GoToShop);
                    break;

                case Step.BuyTurtle:
                    if (OwnsTurtle()) SetStep(Step.ToTeam);
                    break;

                case Step.DragToTeam:
                    if (TurtleInTeam()) SetStep(Step.GoToArena);
                    break;
            }
        }

        static bool OwnsTurtle()
        {
            if (_profile == null) return false;
            foreach (var animal in _profile.AllOwned)
            {
                if (animal != null && animal.Def != null && animal.Def.Id == "turtle") return true;
            }
            return false;
        }

        static bool TurtleInTeam()
        {
            if (_profile == null) return false;
            int capacity = _profile.TeamCapacity;
            for (int i = 0; i < capacity && i < _profile.Team.Length; i++)
            {
                var animal = _profile.Team[i];
                if (animal != null && animal.Def != null && animal.Def.Id == "turtle") return true;
            }
            return false;
        }

        // --- Отрисовка ---

        static void EnsureUi()
        {
            if (_game == null) return;

            var layer = _game.TutorialLayer;
            if (layer == null) return;

            if (_layer != layer)
            {
                _layer = layer;
                _pointer = null;
                _pointerImage = null;
                _banner = null;
                _caption = null;
            }

            if (_pointer == null) BuildPointer();
            if (_banner == null) BuildBanner();
        }

        static void BuildPointer()
        {
            var sprite = GameArt.Tap;
            Vector2 pivot;
            if (sprite != null)
            {
                var image = UiKit.ImgSprite(_layer, "TutorialPointer", 0f, 0f, 110f, 140f, sprite, true);
                _pointerImage = image;
                _pointer = image.rectTransform;
                pivot = TapTipPivot;
            }
            else
            {
                // Страховка: если спрайт не собран в библиотеке — пульсирующий кружок.
                var image = UiKit.CircleImg(_layer, "TutorialPointer", 0f, 0f, 96f, UiTheme.Accent);
                _pointerImage = image;
                _pointer = image.rectTransform;
                UiKit.Label(_pointer, "Mark", "!", 0f, 0f, 96f, 96f, 54, UiTheme.Bg,
                    TextAnchor.MiddleCenter, FontStyle.Bold);
                pivot = new Vector2(0.5f, 0.5f);
            }

            _pointer.anchorMin = new Vector2(0.5f, 0.5f);
            _pointer.anchorMax = new Vector2(0.5f, 0.5f);
            // Пивот в кончике пальца: позиционирование и пульсация идут вокруг него,
            // поэтому кончик всегда остаётся точно на цели.
            _pointer.pivot = pivot;
            _pointer.gameObject.SetActive(false);
        }

        static void BuildBanner()
        {
            var bg = UiKit.Img(_layer, "TutorialBanner", 380f, 966f, 1160f, 96f,
                UiTheme.Alpha(UiTheme.Card, 0.96f));
            _banner = bg.rectTransform;

            UiKit.Img(_banner, "Accent", 0f, 0f, 1160f, 4f, UiTheme.Accent, false);
            UiKit.Label(_banner, "Tag", Loc.T("tutorial.tag"), 20f, 10f, 220f, 26f, 16, UiTheme.Accent,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            _caption = UiKit.Label(_banner, "Caption", "", 20f, 34f, 1120f, 52f, 26, UiTheme.Text,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.AllowShrink(_caption, 16);

            _banner.gameObject.SetActive(false);
        }

        static void RefreshCaption()
        {
            if (_banner == null || _caption == null) return;
            var info = Steps[Mathf.Clamp(_index, 0, Steps.Length - 1)];
            _caption.text = (_index + 1) + "/" + Steps.Length + "   " + Loc.T(info.CaptionKey);
            _banner.gameObject.SetActive(Active);
        }

        static void RefreshPointer()
        {
            if (!Active)
            {
                HidePointer();
                return;
            }

            EnsureUi();
            if (_pointer == null) return;

            var info = Steps[Mathf.Clamp(_index, 0, Steps.Length - 1)];
            TutorialAnchor anchor = null;
            for (int i = 0; i < info.Pointers.Length; i++)
            {
                anchor = TutorialAnchor.Find(info.Pointers[i]);
                if (anchor != null) break;
            }

            if (anchor == null)
            {
                HidePointer();
                return;
            }

            Vector3 world = anchor.Rect.TransformPoint(anchor.Rect.rect.center);
            Vector2 local = _layer.InverseTransformPoint(world);
            _pointer.anchoredPosition = local;
            _pointer.gameObject.SetActive(true);
            if (_pointerImage != null) _pointerImage.raycastTarget = false;
        }

        static void HidePointer()
        {
            if (_pointer != null) _pointer.gameObject.SetActive(false);
        }
    }
}
