using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace AnimalArena
{
    public class GameRoot : MonoBehaviour
    {
        public static GameRoot Instance;

        [System.NonSerialized] public PlayerProfile Profile = new PlayerProfile();
        public RectTransform ScreenFrame;
        public RectTransform ScreenLayer;
        public RectTransform PopupLayer;
        public RectTransform DragLayer;
        public RectTransform ToastLayer;
        public RectTransform TutorialLayer;
        public Canvas Canvas;
        public UiPointer Pointer;

        CityScreen _city;
        ShopScreen _shop;
        FarmScreen _farm;
        ArenaScreen _arena;
        UndergroundScreen _underground;
        BattleScreen _battle;
        ScreenBase _current;

        /// <summary>Награды за бои текущей серии Арены. Выдаются только после победы в серии.</summary>
        readonly List<RewardInfo> _arenaSeriesRewards = new List<RewardInfo>();

        RectTransform _popup;
        RectTransform _toastRoot;
        Text _toastText;
        CanvasGroup _toastGroup;
        float _toastTimer;
        float _toastDuration = 2.2f;

        public string GoldText { get { return Profile.Gold.ToString(); } }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Loc.Initialize();
            Loc.Changed += OnLanguageChanged;
        }

        void OnDestroy()
        {
            Loc.Changed -= OnLanguageChanged;
            if (Instance == this) Instance = null;
        }

        void OnLanguageChanged()
        {
            if (Canvas == null) return;
            bool tutorialActive = Tutorial.Active;
            RebuildUi();
            // Перестройка UI всегда открывает город — обучение начинаем заново с первого шага,
            // иначе подсказки указывали бы на элементы, которых уже нет.
            if (tutorialActive) Tutorial.Restart();
            Toast(Loc.F("toast.language", Loc.LanguageName));
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Instance = null;
        }

        void Start()
        {
            Ads.Initialize();

            // Пока обучение не пройдено, прогресс в памяти обнуляется и обучение идёт с начала.
            // Но сохранение всё равно читаем: факт прохождения обучения хранится в нём
            // и может прийти из облака с другого устройства.
            bool tutorialPending = !Tutorial.IsCompleted;
            if (tutorialPending) Profile.ResetProgress();

            SaveManager.Initialize(Profile, true);
            tutorialPending = tutorialPending && !Tutorial.IsCompleted;

            BuildCanvas();
            BuildScreens();
            ShowScreen(_city);
            Tutorial.Begin(this, tutorialPending);

            Sfx.Instance.StartMusic();
        }

        void Update()
        {
            // Пока показывается реклама, не обрабатываем ESC и всплывающие сообщения.
            if (Ads.IsShowing) return;

            // После domain reload (перекомпиляция во время Play) Unity-ссылки выживают,
            // а обычные C#-объекты (экраны) обнуляются. Пересобираем UI, чтобы игра не «умирала».
            if (_city == null)
            {
                RebuildUiAfterReload();
                return;
            }

            SaveManager.Tick(Profile);
            Tutorial.Tick();

            if (_toastGroup != null && _toastTimer > 0f)
            {
                _toastTimer -= Time.deltaTime;
                if (_toastTimer <= 0f) _toastGroup.alpha = 0f;
                else if (_toastTimer < 0.4f) _toastGroup.alpha = _toastTimer / 0.4f;
            }

            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard == null) return;

            if (keyboard.escapeKey.wasPressedThisFrame) HandleBack();

            // Вне Yandex SDK язык можно переключать клавишей N.
            // В бою и при открытом попапе не трогаем UI, чтобы не потерять прогресс боя.
            // Во время обучения N разрешена только в локальном тестовом билде
            // (обучение в этом случае перезапускается с первого шага).
            bool canSwitchLanguage = Loc.CanToggleManually && _current != _battle && _popup == null &&
                                     (!Tutorial.Active || Loc.IsLocalTestBuild);
            if (canSwitchLanguage && keyboard.nKey.wasPressedThisFrame)
            {
                Loc.ToggleLanguage();
            }
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) SaveManager.SaveNow();
        }

        void OnApplicationQuit()
        {
            SaveManager.SaveNow();
        }

        /// <summary>ESC = НАЗАД: закрыть карточку/попап или вернуться в город.</summary>
        void HandleBack()
        {
            if (_popup != null)
            {
                HidePopup();
                return;
            }

            if (_current == _battle)
            {
                _battle.CloseCardIfOpen();
                return;
            }

            if (_current != null && _current != _city) ShowCity();
        }

        void RebuildUiAfterReload()
        {
            Debug.LogWarning("[AnimalArena] Ссылки на экраны потеряны (domain reload) — пересобираю UI.");
            RebuildUi();
        }

        /// <summary>Полная перестройка UI (domain reload или смена языка).</summary>
        void RebuildUi()
        {
            // Пересборка во время боя/анимации не должна оставлять старые корутины.
            StopAllCoroutines();
            HidePopup();
            if (Canvas != null) Destroy(Canvas.gameObject);
            Canvas = null;
            ScreenFrame = null;
            ScreenLayer = null;
            PopupLayer = null;
            DragLayer = null;
            ToastLayer = null;
            TutorialLayer = null;
            _toastRoot = null;
            _toastText = null;
            _toastGroup = null;
            _current = null;
            _city = null;
            _shop = null;
            _farm = null;
            _arena = null;
            _underground = null;
            _battle = null;

            if (Profile == null) Profile = new PlayerProfile();

            SaveManager.Initialize(Profile);
            BuildCanvas();
            BuildScreens();
            Tutorial.Rebind(this);
            ShowScreen(_city);
        }

        // --- Смена языка для проверки в Play Mode (только без Yandex SDK) ---
        // Правый клик по компоненту GameRoot в Inspector → «Язык».
        // Если SDK подключён, язык меняется только из SDK, эти пункты ничего не делают.

        [ContextMenu("Язык/Русский")]
        void ContextMenuLanguageRussian()
        {
            if (!Application.isPlaying) return;
            Loc.SetLanguage(GameLanguage.Ru);
        }

        [ContextMenu("Язык/English")]
        void ContextMenuLanguageEnglish()
        {
            if (!Application.isPlaying) return;
            Loc.SetLanguage(GameLanguage.En);
        }

        [ContextMenu("Язык/Переключить RU-EN")]
        void ContextMenuLanguageToggle()
        {
            if (!Application.isPlaying) return;
            Loc.ToggleLanguage();
        }

        void BuildCanvas()
        {
            var canvasGo = new GameObject("AnimalArenaCanvas", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);

            Canvas = canvasGo.GetComponent<Canvas>();
            Canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            // Expand = вписываем весь кадр 16:9 целиком; всё, что осталось, закрываем зелёными полосами.
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.referencePixelsPerUnit = 100f;

            // Зелёный фон на весь экран: виден только в полосах за пределами кадра 16:9.
            var letterbox = UiKit.Img(canvasGo.transform, "Letterbox", 0f, 0f, 1920f, 1080f,
                Color.white, false);
            letterbox.sprite = UiKit.LetterboxGradient;
            letterbox.type = Image.Type.Simple;
            UiKit.Stretch(letterbox.rectTransform);

            // Единый кадр 16:9 по центру. Все экраны, попапы и тосты живут только внутри него.
            ScreenFrame = UiKit.Rect(canvasGo.transform, "ScreenFrame", 0f, 0f, 1920f, 1080f);
            ScreenFrame.anchorMin = new Vector2(0.5f, 0.5f);
            ScreenFrame.anchorMax = new Vector2(0.5f, 0.5f);
            ScreenFrame.pivot = new Vector2(0.5f, 0.5f);
            ScreenFrame.anchoredPosition = Vector2.zero;
            ScreenFrame.sizeDelta = new Vector2(1920f, 1080f);

            ScreenLayer = UiKit.Rect(ScreenFrame, "ScreenLayer", 0f, 0f, 1920f, 1080f);
            UiKit.Stretch(ScreenLayer);

            PopupLayer = UiKit.Rect(ScreenFrame, "PopupLayer", 0f, 0f, 1920f, 1080f);
            UiKit.Stretch(PopupLayer);

            DragLayer = UiKit.Rect(ScreenFrame, "DragLayer", 0f, 0f, 1920f, 1080f);
            UiKit.Stretch(DragLayer);
            DragLayer.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;

            ToastLayer = UiKit.Rect(ScreenFrame, "ToastLayer", 0f, 0f, 1920f, 1080f);
            UiKit.Stretch(ToastLayer);

            var toastBg = UiKit.Img(ToastLayer, "Toast", 560f, 980f, 800f, 64f, UiTheme.Alpha(UiTheme.Card, 0.96f));
            _toastRoot = toastBg.rectTransform;
            _toastGroup = toastBg.gameObject.AddComponent<CanvasGroup>();
            _toastGroup.alpha = 0f;
            _toastGroup.blocksRaycasts = false;
            _toastText = UiKit.Label(toastBg.transform, "ToastText", "", 12f, 6f, 776f, 52f, 24,
                UiTheme.Text, TextAnchor.MiddleCenter, FontStyle.Bold);

            Pointer = GetComponent<UiPointer>();
            if (Pointer == null) Pointer = gameObject.AddComponent<UiPointer>();
            Pointer.DragLayer = DragLayer;

            // Обучение рисуется поверх всего: значок курсора и подсказка.
            TutorialLayer = UiKit.Rect(ScreenFrame, "TutorialLayer", 0f, 0f, 1920f, 1080f);
            UiKit.Stretch(TutorialLayer);
            var tutorialGroup = TutorialLayer.gameObject.AddComponent<CanvasGroup>();
            tutorialGroup.blocksRaycasts = false;
            tutorialGroup.interactable = false;
        }

        void BuildScreens()
        {
            if (_city != null) return;
            _city = new CityScreen();
            _city.Create(this, "CityScreen");

            _shop = new ShopScreen();
            _shop.Create(this, "ShopScreen");

            _farm = new FarmScreen();
            _farm.Create(this, "FarmScreen");

            _arena = new ArenaScreen();
            _arena.Create(this, "ArenaScreen");

            _underground = new UndergroundScreen();
            _underground.Create(this, "UndergroundScreen");

            _battle = new BattleScreen();
            _battle.Create(this, "BattleScreen");
        }

        public UiButtonView MakeButton(Transform parent, string caption, float x, float y, float w, float h,
                                       Color color, Action onClick, int fontSize = 26)
        {
            return UiKit.Button(parent, caption, x, y, w, h, color, onClick, fontSize);
        }

        // --- Навигация ---

        public void ShowScreen(ScreenBase screen)
        {
            if (_current != null && _current != screen) _current.Hide();
            _current = screen;
            screen.Show();
            Tutorial.OnScreenShown(screen.Root != null ? screen.Root.name : string.Empty);
        }

        // Переходы между экранами — точки показа полноэкранной рекламы (кулдаун 5 минут).
        public void ShowCity() { ShowScreen(_city); Ads.TryShowInterstitial(); }
        public void ShowShop() { ShowScreen(_shop); Ads.TryShowInterstitial(); }
        public void ShowFarm() { ShowScreen(_farm); Ads.TryShowInterstitial(); }
        public void ShowArena() { ShowScreen(_arena); Ads.TryShowInterstitial(); }
        public void ShowUnderground() { ShowScreen(_underground); Ads.TryShowInterstitial(); }

        public void RefreshCurrent()
        {
            if (_current != null) _current.Refresh();
        }

        // --- Тост ---

        public void Toast(string message)
        {
            if (_toastText == null) return;
            _toastText.text = message;
            // Во время обучения внизу висит подсказка — поднимаем тост выше неё.
            if (_toastRoot != null)
            {
                _toastRoot.anchoredPosition = new Vector2(560f, Tutorial.Active ? -860f : -980f);
            }
            _toastGroup.alpha = 1f;
            _toastTimer = _toastDuration;
        }

        // --- Попап ---

        public void ShowPopup(string title, string body, string buttonText, Action onOk, Color accent,
                              Action onCancel = null, string cancelText = null)
        {
            if (cancelText == null) cancelText = Loc.T("common.cancel");
            HidePopup();

            _popup = UiKit.Rect(PopupLayer, "Popup", 0f, 0f, 1920f, 1080f);
            var dim = UiKit.Img(_popup, "Dim", 0f, 0f, 1920f, 1080f, new Color(0f, 0f, 0f, 0.72f), false);
            dim.gameObject.AddComponent<UiInteractive>(); // блокирует клики под попапом

            var panel = UiKit.Img(_popup, "Panel", 460f, 270f, 1000f, 540f, UiTheme.Panel);
            UiKit.Img(panel.transform, "AccentBar", 0f, 0f, 1000f, 8f, accent, false);
            UiKit.Label(panel.transform, "Title", title, 40f, 26f, 920f, 64f, 40, accent,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Label(panel.transform, "Body", body, 60f, 100f, 880f, 310f, 26, UiTheme.Text,
                TextAnchor.UpperCenter);

            if (onCancel == null)
            {
                var ok = UiKit.Button(panel.transform, buttonText, 320f, 430f, 360f, 76f, accent,
                    delegate
                    {
                        HidePopup();
                        if (onOk != null) onOk();
                    }, 28);
                Tutorial.Mark(ok.Hit, Tutorial.PopupOkId);
            }
            else
            {
                var ok = UiKit.Button(panel.transform, buttonText, 140f, 430f, 340f, 76f, accent,
                    delegate
                    {
                        HidePopup();
                        if (onOk != null) onOk();
                    }, 26);
                Tutorial.Mark(ok.Hit, Tutorial.PopupOkId);
                var cancel = UiKit.Button(panel.transform, cancelText, 520f, 430f, 340f, 76f, UiTheme.PanelAlt,
                    delegate
                    {
                        HidePopup();
                        if (onCancel != null) onCancel();
                    }, 26);
                Tutorial.Mark(cancel.Hit, "popup.cancel");
            }
        }

        public void HidePopup()
        {
            if (_popup != null)
            {
                Destroy(_popup.gameObject);
                _popup = null;
            }
        }

        // --- Бой ---

        public List<AnimalInstance> CreateRandomEnemies(int count, int level, AnimalTier tier)
        {
            return BattleMath.CreateRandomEnemies(count, level, 1f, tier);
        }

        public void BeginBattle(string title, List<AnimalInstance> enemies, float xpMultiplier,
                                Action<bool, RewardInfo> onFinished, bool awardOnWin = true)
        {
            var participants = Profile.GetTeamAlive();
            if (Profile.TeamCapacity == 0)
            {
                Sfx.PlayError();
                Toast(Loc.T("toast.no_stable"));
                return;
            }
            if (participants.Count == 0)
            {
                Sfx.PlayError();
                Toast(Loc.T("toast.no_alive"));
                return;
            }

            // Бонус фиксируется на старте боя: если реклама закончилась перед боем,
            // награда останется удвоенной, даже если сам бой немного затянется.
            float xpBoost = Ads.XpBoostMultiplier;
            ScreenBase returnScreen = _current;
            ShowScreen(_battle);
            _battle.Play(title, participants, enemies, delegate(bool won)
            {
                RewardInfo info = null;
                if (won)
                {
                    // Для Арены награда только считается: выдадим её после победы в серии.
                    info = awardOnWin
                        ? BattleMath.Award(Profile, participants, enemies, xpMultiplier, xpBoost)
                        : BattleMath.CalculateReward(Profile, participants, enemies, xpMultiplier, xpBoost);
                }

                // Страховка от софтлока: если все выбыли (победа ценой команды), поднимаем отряд.
                if (Profile.TeamAliveCount == 0) Profile.RestoreTeamFully();

                if (_current == _battle)
                {
                    ShowScreen(returnScreen != null && returnScreen != _battle ? returnScreen : _arena);
                }
                if (onFinished != null) onFinished(won, info);
                RefreshCurrent();
                SaveManager.SaveNow();
            });
        }

        static string RewardsText(RewardInfo info)
        {
            if (info == null) return "";
            string text = Loc.F("reward.xp", info.Xp);
            if (info.XpMultiplier > 1.01f)
                text += Loc.F("reward.ad_bonus", info.XpMultiplier.ToString("0.#"));
            text += Loc.F("reward.gold", info.Gold);
            if (info.LevelUps.Count > 0)
            {
                text += Loc.T("reward.new_levels");
                for (int i = 0; i < info.LevelUps.Count; i++) text += "\n" + info.LevelUps[i];
            }
            return text;
        }

        // --- Арена ---

        public void StartArenaLevel(int levelIndex)
        {
            if (levelIndex < Profile.ArenaCleared)
            {
                Sfx.PlayError();
                Toast(Loc.T("toast.arena_cleared"));
                return;
            }
            if (levelIndex > Profile.ArenaCleared)
            {
                Toast(Loc.T("toast.arena_locked"));
                return;
            }
            if (Profile.TeamCount == 0)
            {
                Sfx.PlayError();
                ShowPopup(Loc.T("arena.no_team_title"),
                    Loc.T("arena.no_team_body"),
                    Loc.T("arena.to_farm"), ShowFarm, UiTheme.Bad);
                return;
            }

            // Новая серия Арены всегда начинается с полного здоровья.
            // Внутри серии здоровье сохраняется между боями.
            Profile.RestoreTeamFully();
            _arenaSeriesRewards.Clear();

            Profile.ActiveArenaLevel = Mathf.Clamp(levelIndex, 0, ArenaDatabase.Levels.Count - 1);
            Profile.ActiveBattleIndex = 0;
            StartNextArenaBattle();
        }

        void StartNextArenaBattle()
        {
            if (Profile.ActiveArenaLevel < 0) return;
            var level = ArenaDatabase.Levels[Profile.ActiveArenaLevel];
            Profile.ActiveBattleIndex = Mathf.Clamp(Profile.ActiveBattleIndex, 0, level.Battles.Count - 1);
            var battle = level.Battles[Profile.ActiveBattleIndex];

            var enemies = BattleMath.CreateArenaEnemies(Profile.ActiveArenaLevel, battle.Count, battle.Level,
                                                        Profile.TeamAverageLevel);

            // В обучении первый бой всегда против слабой лягушки — чтобы новичок гарантированно увидел награду.
            if (Tutorial.Active && Profile.ActiveArenaLevel == 0 && Profile.ActiveBattleIndex == 0)
            {
                var dummy = AnimalDatabase.Get("frog");
                if (dummy != null) enemies = new List<AnimalInstance> { AnimalInstance.CreateEnemy(dummy, 1) };
            }

            string title = Loc.F("arena.battle_title", Profile.ActiveArenaLevel + 1,
                Profile.ActiveBattleIndex + 1, level.Battles.Count);

            // Подпольный контракт — необязательный бонус: 2 победы в Подполье
            // перед уровнем Арены дают +25% к опыту и золоту.
            float contractBonus = Profile.UndergroundContractReady
                ? 1f + GameConfig.UndergroundContractBonus
                : 1f;
            BeginBattle(title, enemies, GameConfig.ArenaXpMultiplier * contractBonus,
                OnArenaBattleFinished, false);
        }

        void OnArenaBattleFinished(bool won, RewardInfo info)
        {
            int levelIndex = Profile.ActiveArenaLevel;
            if (levelIndex < 0) return;
            var level = ArenaDatabase.Levels[levelIndex];

            if (!won)
            {
                // Поражение в серии — награды за отдельные бои не выдаются.
                _arenaSeriesRewards.Clear();
                Profile.RestoreTeamFully();
                Profile.ActiveArenaLevel = -1;
                Profile.ActiveBattleIndex = 0;

                // Обучающий бой засчитывается даже при поражении: новичок уже увидел весь
                // сценарий (карточку противника, ход боя, экран награды) и не должен
                // застревать на повторных попытках из-за случайного исхода.
                if (Tutorial.Active)
                {
                    Tutorial.Complete();
                    ShowPopup(Loc.T("arena.defeat_title"),
                        Loc.T("arena.defeat_body"),
                        Loc.T("arena.to_arena"), ShowArena, UiTheme.Bad);
                    return;
                }

                ShowPopup(Loc.T("arena.defeat_title"),
                    Loc.T("arena.defeat_body"),
                    Loc.T("arena.to_arena"), ShowArena, UiTheme.Bad);
                return;
            }

            Profile.ApplyVetHeal(); // ветеринарная станция после каждого боя серии
            if (info != null) _arenaSeriesRewards.Add(info);

            bool seriesDone = Profile.ActiveBattleIndex >= level.Battles.Count - 1;
            if (!seriesDone)
            {
                Profile.ActiveBattleIndex++;
                // Награда за отдельный бой не выдаётся — только после победы в серии.
                ShowPopup(Loc.T("arena.win_title"), Loc.T("arena.next_battle_note"),
                    Loc.T("arena.next_battle"), StartNextArenaBattle, UiTheme.Good);
                return;
            }

            // Серия пройдена — выдаём суммарную награду за все её бои.
            if (Tutorial.Active) Tutorial.Complete();

            RewardInfo totalReward = ApplyArenaSeriesRewards();
            Profile.RestoreTeamFully(); // полное исцеление после серии
            bool firstClear = levelIndex >= Profile.ArenaCleared;
            if (firstClear) Profile.ArenaCleared = levelIndex + 1;
            // Контракт «сгорает» после нового пройденного уровня — к следующему нужно
            // снова набрать 2 победы в Подполье. Повторное прохождение не сбрасывает прогресс.
            if (firstClear) Profile.UndergroundWinsSinceArenaClear = 0;
            Profile.ActiveArenaLevel = -1;
            Profile.ActiveBattleIndex = 0;

            var granted = new List<string>();
            if (firstClear)
            {
                var rewards = BattleMath.ArenaGuestUniques(levelIndex);
                for (int i = 0; i < rewards.Length; i++)
                {
                    var def = AnimalDatabase.Get(rewards[i]);
                    if (def != null && Profile.GrantUnique(def.Id)) granted.Add(def.Name);
                }
            }

            string body = RewardsText(totalReward);
            if (granted.Count > 0)
            {
                body += Loc.F("arena.unique_reward", string.Join(", ", granted.ToArray()));
            }

            ShowPopup(Loc.F("arena.level_cleared_title", levelIndex + 1), body,
                Loc.T("arena.to_arena"), ShowArena, UiTheme.Accent);
        }

        /// <summary>Выдаёт накопленную награду за серию и возвращает её сумму для попапа.</summary>
        RewardInfo ApplyArenaSeriesRewards()
        {
            var total = new RewardInfo();
            for (int i = 0; i < _arenaSeriesRewards.Count; i++)
            {
                var part = _arenaSeriesRewards[i];
                BattleMath.ApplyReward(Profile, part);
                total.Xp += part.Xp;
                total.Gold += part.Gold;
                total.XpMultiplier = Mathf.Max(total.XpMultiplier, part.XpMultiplier);
                total.LevelUps.AddRange(part.LevelUps);
            }
            _arenaSeriesRewards.Clear();
            return total;
        }

        // --- Подпольные бои ---

        public void GetUndergroundSetup(int difficulty, out int count, out int level, out float multiplier, out string name)
        {
            BattleMath.GetUndergroundSetup(Profile, difficulty, out count, out level, out multiplier, out name);
        }

        public void StartUnderground(int difficulty)
        {
            int count;
            int level;
            float multiplier;
            string name;
            AnimalTier tier;
            BattleMath.GetUndergroundSetup(Profile, difficulty, out count, out level, out multiplier, out name, out tier);

            if (Profile.TeamCount == 0)
            {
                Sfx.PlayError();
                Toast(Loc.T("toast.no_team_animals"));
                return;
            }

            // Каждый подпольный бой — отдельный бой, начинается с полного здоровья.
            Profile.RestoreTeamFully();

            var enemies = CreateRandomEnemies(count, level, tier);
            string title = Loc.F("underground.battle_title", name, count, Profile.TeamAliveCount);

            BeginBattle(title, enemies, multiplier, delegate(bool won, RewardInfo info)
            {
                if (won)
                {
                    Profile.ApplyVetHeal();

                    bool wasReady = Profile.UndergroundContractReady;
                    Profile.RecordUndergroundWin();
                    if (!wasReady && Profile.UndergroundContractReady)
                    {
                        Toast(Loc.F("underground.contract_done_toast",
                              Mathf.RoundToInt(GameConfig.UndergroundContractBonus * 100f)));
                    }

                    string body = RewardsText(info);
                    if (Profile.ArenaCleared >= GameConfig.UndergroundContractFromLevel)
                    {
                        int wins = Mathf.Min(Profile.UndergroundWinsSinceArenaClear,
                            GameConfig.UndergroundContractBattles);
                        string ready = Profile.UndergroundContractReady
                            ? Loc.T("underground.contract_progress_ready") : "";
                        body += Loc.F("underground.contract_progress", wins,
                            GameConfig.UndergroundContractBattles, ready);
                    }

                    ShowPopup(Loc.T("arena.win_title"), body, Loc.T("underground.to_underground"),
                        ShowUnderground, UiTheme.Good);
                }
                else
                {
                    Profile.RestoreTeamFully();
                    ShowPopup(Loc.T("underground.defeat_title"),
                        Loc.T("underground.defeat_body"),
                        Loc.T("underground.to_underground"), ShowUnderground, UiTheme.Bad);
                }
            });
        }

        // --- Магазин ---

        public bool TryBuyAnimal(AnimalDefinition def)
        {
            if (Profile.Gold < def.Price)
            {
                Toast(Loc.F("toast.no_gold", def.Price));
                return false;
            }
            if (!Profile.HasStorageSpace)
            {
                Toast(Loc.T("toast.inventory_full"));
                return false;
            }

            Profile.Gold -= def.Price;
            Profile.AddToStorage(AnimalInstance.CreateForPlayer(def, Profile.ShopAnimalLevel));
            Sfx.PlayPurchase();
            Toast(Loc.F("toast.bought", def.Name, Profile.ShopAnimalLevel));
            SaveManager.SaveNow();
            return true;
        }

        // --- Продажа ---

        public int GetSellPrice(AnimalInstance animal)
        {
            return animal != null ? animal.SellPrice : 0;
        }

        /// <summary>Продаёт животное из слота: ровно 50% базовой цены.</summary>
        public bool TrySellAnimal(SlotRef slot)
        {
            AnimalInstance animal = Profile.Get(slot);
            if (animal == null) return false;

            if (animal.Def.IsUnique)
            {
                Toast(Loc.T("toast.unique_not_sell"));
                return false;
            }

            if (!Profile.CanSellAnimal(slot))
            {
                Toast(Loc.T("toast.last_animal"));
                return false;
            }

            int price = Profile.SellAnimal(slot);
            Toast(Loc.F("toast.sold", animal.Def.Name, animal.Level, price));
            RefreshCurrent();
            SaveManager.SaveNow();
            return true;
        }

        // --- Ферма: здания ---

        public bool TryUpgradeBuilding(FarmBuilding building)
        {
            int level = Profile.GetBuildingLevel(building);
            if (level >= FarmBuildingInfo.MaxLevel)
            {
                Toast(Loc.F("toast.building_max", FarmBuildingInfo.Name(building)));
                return false;
            }

            int cost = FarmBuildingInfo.Cost(building, level + 1);
            if (Profile.Gold < cost)
            {
                Toast(Loc.F("toast.no_gold", cost));
                return false;
            }

            Profile.Gold -= cost;
            Profile.SetBuildingLevel(building, level + 1);
            Sfx.PlayUpgrade();

            string extra = "";
            if (building == FarmBuilding.Stable)
                extra = Loc.F("farm.extra_stable", Profile.TeamCapacity);
            else if (building == FarmBuilding.Kennel)
                extra = Loc.F("farm.extra_kennel", Profile.ShopAnimalLevel);
            else if (building == FarmBuilding.School)
                extra = Loc.F("farm.extra_school", Mathf.RoundToInt(Profile.XpBonus * 100f));

            Toast(Loc.F("toast.building_upgraded", FarmBuildingInfo.Name(building), level + 1, extra));
            RefreshCurrent();
            SaveManager.SaveNow();
            return true;
        }

        public bool TryUpgradeVet()
        {
            return TryUpgradeBuilding(FarmBuilding.Vet);
        }

    }

    /// <summary>Автозапуск прототипа в любой сцене.</summary>
    public static class Bootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            if (UnityEngine.Object.FindAnyObjectByType<GameRoot>() != null) return;
            var go = new GameObject("AnimalArena");
            go.AddComponent<GameRoot>();
        }
    }
}
