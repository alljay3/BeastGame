using System;
using System.Text;
using UnityEngine;
using YG;

namespace AnimalArena
{
    /// <summary>
    /// Сохранения игры.
    ///
    /// Если игрок авторизован в платформе — прогресс уходит в облако Plugin Your Games
    /// (плюс локальная копия PlayerPrefs как страховка). Если не авторизован — только PlayerPrefs.
    /// Прогресс сохраняется автоматически при изменениях, сворачивании и выходе.
    /// </summary>
    public static class SaveManager
    {
        public const string PrefsKey = "AnimalArena.Save.v1";
        public const int SaveVersion = 1;

        static bool _initialized;
        static bool _ready;
        /// <summary>Не читать сохранение в этой сессии (обучение не пройдено — прогресс обнулён).</summary>
        static bool _suppressLoad;
        static bool _authKnown;
        static bool _lastAuth;
        static bool _loadedFromCloud;
        static bool _startFingerprintCaptured;
        static string _startFingerprint = string.Empty;
        static string _lastFingerprint = string.Empty;
        static float _nextCheckAt;
        /// <summary>Последнее облачное сохранение, которое мы уже видели (чтобы применить его один раз).</summary>
        static string _lastCloudPayload = string.Empty;

        /// <summary>
        /// В редакторе с выключенным Domain Reload статические поля переживают выход из Play.
        /// Сбрасываем их, чтобы новая сессия начиналась с загрузки сохранения, а не с перезаписи.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            YG2.onGetSDKData -= OnSdkData;

            _initialized = false;
            _ready = false;
            _suppressLoad = false;
            _authKnown = false;
            _lastAuth = false;
            _loadedFromCloud = false;
            _startFingerprintCaptured = false;
            _startFingerprint = string.Empty;
            _lastFingerprint = string.Empty;
            _nextCheckAt = 0f;
            _lastCloudPayload = string.Empty;
        }

        public static bool IsAuthorized
        {
            get { return YG2.isSDKEnabled && YG2.player != null && YG2.player.auth; }
        }

        public static bool IsCloudActive
        {
            get { return IsAuthorized && _loadedFromCloud; }
        }

        public static string AccountName
        {
            get
            {
                if (!IsAuthorized || YG2.player == null) return string.Empty;
                string name = YG2.player.name;
                if (string.IsNullOrEmpty(name) || name == "unauthorized") return Loc.T("save.account");
                return name;
            }
        }

        public static void Initialize(PlayerProfile profile)
        {
            Initialize(profile, true);
        }

        /// <summary>
        /// loadSaved = false — не читать сохранение (например, прогресс обнулён обучением),
        /// но дальше писать в него как обычно.
        /// </summary>
        public static void Initialize(PlayerProfile profile, bool loadSaved)
        {
            if (_initialized) return;
            _initialized = true;

            _suppressLoad = !loadSaved;

            if (YG2.isSDKEnabled)
            {
                _authKnown = true;
                _lastAuth = IsAuthorized;
                if (loadSaved)
                {
                    if (IsAuthorized) LoadBest(profile);
                    else LoadLocal(profile);
                }
            }
            else
            {
                if (loadSaved) LoadLocal(profile);
                YG2.onGetSDKData += OnSdkData;
            }

            _startFingerprint = Fingerprint(profile);
            _startFingerprintCaptured = true;
            _lastFingerprint = _startFingerprint;
            _nextCheckAt = Time.unscaledTime + 2f;
            _ready = true;
        }

        /// <summary>Периодическая проверка изменений и авторизации. Вызывается из GameRoot.Update.</summary>
        public static void Tick(PlayerProfile profile)
        {
            if (!_ready || profile == null) return;

            if (Time.unscaledTime < _nextCheckAt) return;
            _nextCheckAt = Time.unscaledTime + 2f;

            if (!_authKnown || IsAuthorized != _lastAuth)
            {
                HandleAuthState(profile);
            }

            string fingerprint = Fingerprint(profile);
            if (fingerprint == _lastFingerprint) return;

            _lastFingerprint = fingerprint;
            SaveNow(profile);
        }

        /// <summary>Немедленное сохранение (покупки, выход, сворачивание окна и т. п.).</summary>
        public static void SaveNow()
        {
            var root = GameRoot.Instance;
            if (root != null) SaveNow(root.Profile);
        }

        public static void SaveNow(PlayerProfile profile)
        {
            if (profile == null) return;

            GameSaveData data = Capture(profile);
            data.savedAtUtcTicks = DateTime.UtcNow.Ticks;
            string json = JsonUtility.ToJson(data);

            // Локальная копия нужна и как fallback при ошибке облака, и как единственное
            // хранилище для неавторизованного игрока.
            PlayerPrefs.SetString(PrefsKey, json);
            PlayerPrefs.Save();

            _lastFingerprint = Fingerprint(profile);

            if (!IsAuthorized) return;

            YG2.saves.animalArenaSave = json;
            YG2.saves.animalArenaSavedAt = data.savedAtUtcTicks;
            YG2.saves.animalArenaVersion = SaveVersion;
            _lastCloudPayload = json;

            YG2.SaveProgress(delegate(bool success)
            {
                if (!success && GameRoot.Instance != null)
                    Debug.LogWarning("[SaveManager] Не удалось сохранить прогресс в облако.");
            });
        }

        public static void NotifyAuthDialogOpened()
        {
            _authKnown = false;
        }

        // --- Загрузка ---

        static void OnSdkData()
        {
            var root = GameRoot.Instance;
            if (root == null) return;

            HandleAuthState(root.Profile);
            TryApplyLateCloudSave(root.Profile);
        }

        /// <summary>
        /// Облачное сохранение приходит из JS асинхронно. Если авторизация стала
        /// известна раньше, HandleAuthState больше не перечитывает облако — ловим
        /// появление новых данных отдельно и применяем их.
        /// </summary>
        static void TryApplyLateCloudSave(PlayerProfile profile)
        {
            if (YG2.saves == null) return;

            string payload = YG2.saves.animalArenaSave;
            if (string.IsNullOrEmpty(payload) || payload == _lastCloudPayload) return;

            GameSaveData cloud = Parse(payload);
            if (cloud == null) return;

            _lastCloudPayload = payload;

            if (!IsAuthorized) return;

            // Облако пришло позже первой загрузки — разрешаем загрузить его ещё раз.
            _loadedFromCloud = false;
            LoadBest(profile);

            if (GameRoot.Instance != null) GameRoot.Instance.RefreshCurrent();
        }

        static void HandleAuthState(PlayerProfile profile)
        {
            bool auth = IsAuthorized;
            bool wasKnown = _authKnown;
            _authKnown = true;

            if (wasKnown && auth == _lastAuth)
            {
                if (auth) RefreshAuthUi();
                return;
            }

            _lastAuth = auth;

            if (auth)
            {
                if (!_loadedFromCloud) LoadBest(profile);
                else SaveNow(profile);
            }
            else
            {
                _loadedFromCloud = false;

                // Вышли из аккаунта — текущий прогресс просто останется локальным.
                SaveNow(profile);
            }

            RefreshAuthUi();
        }

        static void LoadBest(PlayerProfile profile)
        {
            // Обучение не пройдено: старый прогресс не поднимаем, а текущее (обнулённое)
            // состояние сразу отправляем в облако, чтобы оно не вернулось при следующем запуске.
            if (_suppressLoad)
            {
                _loadedFromCloud = IsAuthorized;
                if (IsAuthorized) SaveNow(profile);
                return;
            }

            GameSaveData cloud = Parse(YG2.saves != null ? YG2.saves.animalArenaSave : null);
            GameSaveData local = Parse(PlayerPrefs.GetString(PrefsKey, string.Empty));
            _lastCloudPayload = YG2.saves != null ? YG2.saves.animalArenaSave : string.Empty;

            bool localTutorialDone = Tutorial.IsCompleted || (local != null && local.tutorialCompleted > 0);
            bool cloudTutorialDone = cloud != null && cloud.tutorialCompleted > 0;

            // Обучение не пройдено на этом устройстве — локальный прогресс не поднимаем
            // (иначе обучение начнётся поверх старого состояния). Облако при этом проверяем.
            if (!localTutorialDone) local = null;

            // Облако с пройденным обучением главнее «свежего» устройства:
            // иначе новый телефон сбросит прогресс и затрёт облако пустым сохранением.
            if (cloudTutorialDone && !localTutorialDone)
            {
                Apply(cloud, profile);
                _loadedFromCloud = true;
                SaveNow(profile);
                return;
            }

            // На этом устройстве обучение пройдено, а в облаке — нет: облако устарело
            // (или было затёрто новым устройством), поднимаем локальный прогресс.
            if (localTutorialDone && !cloudTutorialDone && local != null)
            {
                Apply(local, profile);
                _loadedFromCloud = true;
                if (IsAuthorized) SaveNow(profile);
                return;
            }

            bool profileWasTouched = _startFingerprintCaptured &&
                                     Fingerprint(profile) != _startFingerprint;

            if (cloud != null && local != null)
            {
                if (profileWasTouched)
                {
                    // Игрок успел поиграть до авторизации — не теряем его прогресс,
                    // а отправляем текущее состояние в облако.
                    _loadedFromCloud = true;
                    SaveNow(profile);
                    return;
                }

                if (local.savedAtUtcTicks > cloud.savedAtUtcTicks)
                {
                    Apply(local, profile);
                    _loadedFromCloud = true;
                    SaveNow(profile);
                    return;
                }

                Apply(cloud, profile);
                _loadedFromCloud = true;
                return;
            }

            if (cloud != null)
            {
                Apply(cloud, profile);
                _loadedFromCloud = true;
                return;
            }

            if (local != null)
            {
                Apply(local, profile);
                if (IsAuthorized)
                {
                    _loadedFromCloud = true;
                    SaveNow(profile);
                }
                return;
            }

            _loadedFromCloud = IsAuthorized;
        }

        static void LoadLocal(PlayerProfile profile)
        {
            GameSaveData local = Parse(PlayerPrefs.GetString(PrefsKey, string.Empty));
            if (local != null) Apply(local, profile);
        }

        static void RefreshAuthUi()
        {
            if (GameRoot.Instance != null) GameRoot.Instance.RefreshCurrent();
        }

        // --- Сериализация ---

        static GameSaveData Capture(PlayerProfile p)
        {
            var data = new GameSaveData
            {
                version = SaveVersion,
                tutorialCompleted = Tutorial.IsCompleted ? 1 : 0,
                gold = p.Gold,
                vetLevel = p.VetLevel,
                stableLevel = p.StableLevel,
                schoolLevel = p.SchoolLevel,
                kennelLevel = p.KennelLevel,
                arenaCleared = p.ArenaCleared,
                activeArenaLevel = p.ActiveArenaLevel,
                activeBattleIndex = p.ActiveBattleIndex,
                undergroundWinsSinceArenaClear = p.UndergroundWinsSinceArenaClear,
                storage = CaptureSlots(p.Storage),
                team = CaptureSlots(p.Team),
                unique = CaptureSlots(p.UniqueSlots)
            };
            return data;
        }

        static AnimalSaveData[] CaptureSlots(AnimalInstance[] slots)
        {
            var result = new AnimalSaveData[slots.Length];
            for (int i = 0; i < slots.Length; i++)
                result[i] = CaptureAnimal(slots[i]);
            return result;
        }

        static AnimalSaveData CaptureAnimal(AnimalInstance animal)
        {
            if (animal == null || animal.Def == null) return new AnimalSaveData();
            return new AnimalSaveData
            {
                id = animal.Def.Id,
                level = animal.Level,
                xp = animal.Xp,
                hp = animal.CurrentHP,
                stamina = animal.CurrentStamina,
                acquiredLevel = animal.AcquiredLevel
            };
        }

        static void Apply(GameSaveData data, PlayerProfile p)
        {
            if (data == null) return;

            p.Gold = Mathf.Max(0, data.gold);
            p.VetLevel = Mathf.Clamp(data.vetLevel, 0, FarmBuildingInfo.MaxLevel);
            // Стойло всегда доступно с 1-го уровня, в том числе для старых сохранений.
            p.StableLevel = Mathf.Clamp(data.stableLevel, 1, FarmBuildingInfo.MaxLevel);
            p.SchoolLevel = Mathf.Clamp(data.schoolLevel, 0, FarmBuildingInfo.MaxLevel);
            p.KennelLevel = Mathf.Clamp(data.kennelLevel, 0, FarmBuildingInfo.MaxLevel);
            p.ArenaCleared = Mathf.Max(0, data.arenaCleared);
            p.ActiveArenaLevel = Mathf.Clamp(data.activeArenaLevel, -1, ArenaDatabase.Levels.Count - 1);
            p.ActiveBattleIndex = Mathf.Max(0, data.activeBattleIndex);
            p.UndergroundWinsSinceArenaClear = Mathf.Clamp(data.undergroundWinsSinceArenaClear, 0,
                GameConfig.UndergroundContractBattles);

            ApplySlots(p.Storage, data.storage);
            ApplySlots(p.Team, data.team);
            ApplySlots(p.UniqueSlots, data.unique);

            // Обучение хранится в сохранении, чтобы переходить между устройствами.
            // Если облако/локалка говорят, что обучение пройдено — прекращаем его.
            if (data.tutorialCompleted > 0) Tutorial.MarkCompletedFromSave();
        }

        static void ApplySlots(AnimalInstance[] slots, AnimalSaveData[] saved)
        {
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i] = null;
                if (saved == null || i >= saved.Length || saved[i] == null) continue;
                if (string.IsNullOrEmpty(saved[i].id)) continue;

                var def = AnimalDatabase.Get(saved[i].id);
                if (def == null) continue;

                var animal = new AnimalInstance(def)
                {
                    Level = Mathf.Clamp(saved[i].level, 1, GameConfig.MaxAnimalLevel),
                    AcquiredLevel = Mathf.Clamp(saved[i].acquiredLevel, 1, GameConfig.MaxAnimalLevel),
                    Xp = Mathf.Max(0f, saved[i].xp)
                };
                animal.CurrentHP = Mathf.Clamp(saved[i].hp, 0f, animal.Stats.health);
                animal.CurrentStamina = Mathf.Clamp(saved[i].stamina, 0f, animal.Stats.stamina);
                slots[i] = animal;
            }
        }

        static GameSaveData Parse(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                var data = JsonUtility.FromJson<GameSaveData>(json);
                if (data == null || data.version <= 0) return null;
                return data;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[SaveManager] Не удалось прочитать сохранение: " + e.Message);
                return null;
            }
        }

        /// <summary>Отпечаток прогресса без волатильных HP/выносливости, чтобы не сохранять каждый ход боя.</summary>
        static string Fingerprint(PlayerProfile p)
        {
            var sb = new StringBuilder(256);
            sb.Append(p.Gold).Append('|')
              .Append(p.VetLevel).Append('|')
              .Append(p.StableLevel).Append('|')
              .Append(p.SchoolLevel).Append('|')
              .Append(p.KennelLevel).Append('|')
              .Append(p.ArenaCleared).Append('|')
              .Append(p.ActiveArenaLevel).Append('|')
              .Append(p.ActiveBattleIndex).Append('|')
              .Append(p.UndergroundWinsSinceArenaClear).Append('|');

            AppendSlots(sb, p.Storage);
            AppendSlots(sb, p.Team);
            AppendSlots(sb, p.UniqueSlots);
            return sb.ToString();
        }

        static void AppendSlots(StringBuilder sb, AnimalInstance[] slots)
        {
            for (int i = 0; i < slots.Length; i++)
            {
                var animal = slots[i];
                if (animal == null || animal.Def == null)
                {
                    sb.Append('-');
                }
                else
                {
                    sb.Append(animal.Def.Id).Append(':')
                      .Append(animal.Level).Append(':')
                      .Append(animal.AcquiredLevel).Append(':')
                      .Append(Mathf.RoundToInt(animal.Xp));
                }
                sb.Append(',');
            }
            sb.Append('|');
        }
    }

    [Serializable]
    public class GameSaveData
    {
        public int version;
        public int tutorialCompleted;
        public long savedAtUtcTicks;
        public int gold;
        public int vetLevel;
        public int stableLevel;
        public int schoolLevel;
        public int kennelLevel;
        public int arenaCleared;
        public int activeArenaLevel;
        public int activeBattleIndex;
        public int undergroundWinsSinceArenaClear;
        public AnimalSaveData[] storage;
        public AnimalSaveData[] team;
        public AnimalSaveData[] unique;
    }

    [Serializable]
    public class AnimalSaveData
    {
        public string id;
        public int level;
        public float xp;
        public float hp;
        public float stamina;
        public int acquiredLevel;
    }
}

namespace YG
{
    /// <summary>Поля игры внутри общего облачного сохранения Plugin Your Games.</summary>
    public partial class SavesYG
    {
        public string animalArenaSave;
        public long animalArenaSavedAt;
        public int animalArenaVersion;
    }
}
