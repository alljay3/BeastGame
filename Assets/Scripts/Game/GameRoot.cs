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

        RectTransform _popup;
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
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Instance = null;
        }

        void Start()
        {
            Ads.Initialize();

            // Пока обучение не пройдено, прогресс обнуляется и обучение идёт с начала.
            bool tutorialPending = !Tutorial.IsCompleted;
            if (tutorialPending) Profile.ResetProgress();

            SaveManager.Initialize(Profile, !tutorialPending);
            BuildCanvas();
            BuildScreens();
            ShowScreen(_city);
            Tutorial.Begin(this, tutorialPending);

            string loadMessage = SaveManager.TakeLastLoadMessage();
            if (!string.IsNullOrEmpty(loadMessage)) Toast(loadMessage);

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
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) HandleBack();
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
            HidePopup();
            if (Canvas != null) Destroy(Canvas.gameObject);
            Canvas = null;
            ScreenFrame = null;
            ScreenLayer = null;
            PopupLayer = null;
            DragLayer = null;
            ToastLayer = null;

            if (Profile == null) Profile = new PlayerProfile();

            SaveManager.Initialize(Profile);
            BuildCanvas();
            BuildScreens();
            Tutorial.Rebind(this);
            ShowScreen(_city);

            string loadMessage = SaveManager.TakeLastLoadMessage();
            if (!string.IsNullOrEmpty(loadMessage)) Toast(loadMessage);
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
            _toastGroup.alpha = 1f;
            _toastTimer = _toastDuration;
        }

        // --- Попап ---

        public void ShowPopup(string title, string body, string buttonText, Action onOk, Color accent,
                              Action onCancel = null, string cancelText = "ОТМЕНА")
        {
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

        public List<AnimalInstance> CreateRandomEnemies(int count, int level)
        {
            return BattleMath.CreateRandomEnemies(count, level);
        }

        public void BeginBattle(string title, List<AnimalInstance> enemies, float xpMultiplier,
                                Action<bool, RewardInfo> onFinished)
        {
            var participants = Profile.GetTeamAlive();
            if (Profile.TeamCapacity == 0)
            {
                Sfx.PlayError();
                Toast("Сначала построй Стойло на Ферме — без него отряд равен 0.");
                return;
            }
            if (participants.Count == 0)
            {
                Sfx.PlayError();
                Toast("В команде нет живых животных. Загляни на Ферму.");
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
                if (won) info = BattleMath.Award(Profile, participants, enemies, xpMultiplier, xpBoost);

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
            string text = "+" + info.Xp + " опыта";
            if (info.XpMultiplier > 1.01f)
                text += " <color=#F0B429><b>(×" + info.XpMultiplier.ToString("0.#") + " бонус рекламы)</b></color>";
            text += "   ·   +" + info.Gold + " золота";
            if (info.LevelUps.Count > 0)
            {
                text += "\n\nНовый уровень:";
                for (int i = 0; i < info.LevelUps.Count; i++) text += "\n" + info.LevelUps[i];
            }
            return text;
        }

        // --- Арена ---

        public void StartArenaLevel(int levelIndex)
        {
            if (levelIndex > Profile.ArenaCleared)
            {
                Toast("Этот уровень Арены ещё закрыт.");
                return;
            }
            if (Profile.TeamCount == 0)
            {
                Sfx.PlayError();
                ShowPopup("БОЕВАЯ КОМАНДА НЕ СОБРАНА",
                    "В боевой команде нет животных.\n\nПеретащи хотя бы одного бойца из инвентаря " +
                    "в боевую команду на Ферме — и возвращайся на Арену.",
                    "НА ФЕРМУ", ShowFarm, UiTheme.Bad);
                return;
            }
            if (Profile.TeamAliveCount == 0)
            {
                Sfx.PlayError();
                ShowPopup("БОЕВАЯ КОМАНДА НЕ ГОТОВА",
                    "Все животные в боевой команде выбыли.\n\nЗайди на Ферму, чтобы восстановить бойцов.",
                    "НА ФЕРМУ", ShowFarm, UiTheme.Bad);
                return;
            }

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

            string title = "АРЕНА · УРОВЕНЬ " + (Profile.ActiveArenaLevel + 1) +
                           " · БОЙ " + (Profile.ActiveBattleIndex + 1) + "/" + level.Battles.Count;

            BeginBattle(title, enemies, 2f, OnArenaBattleFinished);
        }

        void OnArenaBattleFinished(bool won, RewardInfo info)
        {
            int levelIndex = Profile.ActiveArenaLevel;
            if (levelIndex < 0) return;
            var level = ArenaDatabase.Levels[levelIndex];

            if (!won)
            {
                Profile.RestoreTeamFully();
                Profile.ActiveArenaLevel = -1;
                Profile.ActiveBattleIndex = 0;

                // Обучающий бой засчитывается даже при поражении: новичок уже увидел весь
                // сценарий (карточку противника, ход боя, экран награды) и не должен
                // застревать на повторных попытках из-за случайного исхода.
                if (Tutorial.Active)
                {
                    Tutorial.Complete();
                    ShowPopup("ПОРАЖЕНИЕ",
                        "В этот раз команда проиграла, но обучение пройдено.\n\n" +
                        "Команда полностью исцелена — попробуй другой состав на Ферме.",
                        "К АРЕНЕ", ShowArena, UiTheme.Bad);
                    return;
                }

                ShowPopup("ПОРАЖЕНИЕ",
                    "Команда разбита.\n\n(Прототип: команда полностью исцелена — собери другой состав на Ферме.)",
                    "К АРЕНЕ", ShowArena, UiTheme.Bad);
                return;
            }

            Profile.ApplyVetHeal(); // ветеринарная станция после каждого боя серии

            bool seriesDone = Profile.ActiveBattleIndex >= level.Battles.Count - 1;
            if (!seriesDone)
            {
                Profile.ActiveBattleIndex++;
                ShowPopup("ПОБЕДА", RewardsText(info) + "\n\nДальше — следующий бой серии.",
                    "СЛЕДУЮЩИЙ БОЙ", StartNextArenaBattle, UiTheme.Good);
                return;
            }

            // Бой серии завершён, награда уже начислена — обучение можно считать пройденным.
            if (Tutorial.Active) Tutorial.Complete();

            Profile.RestoreTeamFully(); // полное исцеление после серии
            bool firstClear = levelIndex >= Profile.ArenaCleared;
            if (firstClear) Profile.ArenaCleared = levelIndex + 1;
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

            string body = RewardsText(info) + "\n\nКоманда полностью исцелена.";
            if (granted.Count > 0)
            {
                body += "\n\n<color=#C77DFF><b>Получено уникальное животное:</b>\n" +
                        string.Join(", ", granted.ToArray()) + "</color>";
            }

            ShowPopup("УРОВЕНЬ " + (levelIndex + 1) + " ПРОЙДЕН", body,
                "К АРЕНЕ", ShowArena, UiTheme.Accent);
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
            GetUndergroundSetup(difficulty, out count, out level, out multiplier, out name);

            if (Profile.TeamAliveCount == 0)
            {
                Sfx.PlayError();
                Toast("В команде нет живых животных. Загляни на Ферму.");
                return;
            }

            var enemies = CreateRandomEnemies(count, level);
            string title = "ПОДПОЛЬЕ · " + name + " · " + count + " на " + Profile.TeamAliveCount;

            BeginBattle(title, enemies, multiplier, delegate(bool won, RewardInfo info)
            {
                if (won) Profile.ApplyVetHeal();
                else Profile.RestoreTeamFully();

                if (won)
                {
                    ShowPopup("ПОБЕДА", RewardsText(info), "К ПОДПОЛЬЮ", ShowUnderground, UiTheme.Good);
                }
                else
                {
                    ShowPopup("ПОРАЖЕНИЕ",
                        "Команда разбита.\n\n(Прототип: команда полностью исцелена.)",
                        "К ПОДПОЛЬЮ", ShowUnderground, UiTheme.Bad);
                }
            });
        }

        // --- Магазин ---

        public bool TryBuyAnimal(AnimalDefinition def)
        {
            if (Profile.Gold < def.Price)
            {
                Toast("Не хватает золота: нужно " + def.Price);
                return false;
            }
            if (!Profile.HasStorageSpace)
            {
                Toast("Инвентарь заполнен (10/10). Освободи слот на Ферме.");
                return false;
            }

            Profile.Gold -= def.Price;
            Profile.AddToStorage(AnimalInstance.CreateForPlayer(def, Profile.ShopAnimalLevel));
            Sfx.PlayPurchase();
            Toast("Куплен: " + def.Name + " (ур. " + Profile.ShopAnimalLevel + ")");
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
                Toast("Уникальных животных нельзя продать — только убрать в их слот.");
                return false;
            }

            if (!Profile.CanSellAnimal(slot))
            {
                Toast("Нельзя продать последнее животное — у тебя не останется ни одного.");
                return false;
            }

            int price = Profile.SellAnimal(slot);
            Toast("Продан: " + animal.Def.Name + " (ур. " + animal.Level + ") за " + price + " золота");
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
                Toast(FarmBuildingInfo.Name(building) + ": максимальный уровень.");
                return false;
            }

            int cost = FarmBuildingInfo.Cost(building, level + 1);
            if (Profile.Gold < cost)
            {
                Toast("Не хватает золота: нужно " + cost);
                return false;
            }

            Profile.Gold -= cost;
            Profile.SetBuildingLevel(building, level + 1);
            Sfx.PlayUpgrade();

            string extra = "";
            if (building == FarmBuilding.Stable)
                extra = " · слотов в отряде: " + Profile.TeamCapacity;
            else if (building == FarmBuilding.Kennel)
                extra = " · животные в магазине: ур. " + Profile.ShopAnimalLevel;
            else if (building == FarmBuilding.School)
                extra = " · +" + Mathf.RoundToInt(Profile.XpBonus * 100f) + "% опыта";

            Toast(FarmBuildingInfo.Name(building) + " → ур. " + (level + 1) + extra);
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
