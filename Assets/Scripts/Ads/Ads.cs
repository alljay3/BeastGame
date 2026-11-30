using System;
using UnityEngine;
using UnityEngine.UI;
using YG;
using YG.Insides;

namespace AnimalArena
{
    /// <summary>
    /// Реклама через Plugin Your Games 2 (YG2).
    ///
    /// Полноэкранная реклама показывается на переходах между экранами не чаще раза в 5 минут.
    /// Реклама за награду доступна раз в 3 минуты и даёт ×2 опыта
    /// за бой на 3 минуты. На время рекламы YG2 ставит игру на паузу, а на закрытие,
    /// ошибку или таймаут пауза принудительно снимается.
    /// </summary>
    public class Ads : MonoBehaviour
    {
        public const float InterstitialCooldownSeconds = 300f;
        public const float RewardedCooldownSeconds = 180f;
        public const float XpBoostDurationSeconds = 180f;
        public const float XpBoostFactor = 2f;

        const string InterstitialPrefsKey = "AnimalArena.Ads.LastInterstitialUtc";
        const string RewardedPrefsKey = "AnimalArena.Ads.LastRewardedUtc";
        const string RewardedId = "xp_boost";
        const float RequestTimeoutSeconds = 20f;
        const float MaxAdDurationSeconds = 120f;

        static Ads _instance;

        public static Ads Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject("Ads");
                    go.AddComponent<Ads>();
                }
                return _instance;
            }
        }

        public static void Initialize()
        {
            var unused = Instance;
        }

        /// <summary>Сброс статики между сессиями Play Mode (Domain Reload может быть выключен).</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _instance = null;
        }

        public static bool IsShowing
        {
            get { return YG2.isSDKEnabled && YG2.nowAdsShow; }
        }

        /// <summary>Реклама показывается или уже запрошена (но ещё загружается).</summary>
        public static bool IsBusy
        {
            get { return (_instance != null && _instance._requestPending) || IsShowing; }
        }

        public static bool IsXpBoostActive
        {
            get { return _instance != null && Time.realtimeSinceStartup < _instance._xpBoostUntil; }
        }

        public static float XpBoostMultiplier
        {
            get { return IsXpBoostActive ? XpBoostFactor : 1f; }
        }

        public static float XpBoostSecondsLeft
        {
            get
            {
                return _instance == null ? 0f :
                    Mathf.Max(0f, _instance._xpBoostUntil - Time.realtimeSinceStartup);
            }
        }

        public static float RewardedCooldownSecondsLeft
        {
            get
            {
                if (_instance == null) return 0f;
                return Mathf.Max(
                    Mathf.Max(0f, _instance._nextRewardedAt - Time.realtimeSinceStartup),
                    GetPersistedCooldownLeft(RewardedPrefsKey, RewardedCooldownSeconds));
            }
        }

        public static float InterstitialCooldownSecondsLeft
        {
            get
            {
                if (_instance == null) return 0f;
                return Mathf.Max(
                    Mathf.Max(0f, _instance._nextInterstitialAt - Time.realtimeSinceStartup),
                    GetPersistedCooldownLeft(InterstitialPrefsKey, InterstitialCooldownSeconds));
            }
        }

        public static bool IsRewardedReady
        {
            get
            {
                return _instance != null && YG2.isSDKEnabled && !IsBusy &&
                       RewardedCooldownSecondsLeft <= 0f;
            }
        }

        float _nextInterstitialAt;
        float _nextRewardedAt;
        float _xpBoostUntil;

        bool _requestPending;
        float _requestStartedAt;

        bool _rewardPending;
        bool _rewardGranted;
        Action<bool> _rewardCallback;
        float _adShownSince = -1f;

        void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);

            YG2.onOpenInterAdv += OnOpenInterstitial;
            YG2.onCloseInterAdv += OnCloseInterstitial;
            YG2.onErrorInterAdv += OnErrorInterstitial;
            YG2.onOpenRewardedAdv += OnOpenRewarded;
            YG2.onCloseRewardedAdv += OnCloseRewarded;
            YG2.onErrorRewardedAdv += OnErrorRewarded;
            YG2.onRewardAdv += OnReward;
            YG2.onCloseAnyAdv += RecoverGame;
            YG2.onErrorAnyAdv += RecoverGame;

            // Плагин по умолчанию блокирует первый interstitial на 5 минут от запуска.
            // Нам нужен интервал именно между вызовами, поэтому снимаем стартовую
            // блокировку — собственный кулдаун всё равно держит паузу в 5 минут.
            YGInsides.ResetTimerInterAdv();

            // Если предыдущая сессия/домен оставили игру на паузе — снимаем её.
            RecoverGame();
        }

        void OnDestroy()
        {
            YG2.onOpenInterAdv -= OnOpenInterstitial;
            YG2.onCloseInterAdv -= OnCloseInterstitial;
            YG2.onErrorInterAdv -= OnErrorInterstitial;
            YG2.onOpenRewardedAdv -= OnOpenRewarded;
            YG2.onCloseRewardedAdv -= OnCloseRewarded;
            YG2.onErrorRewardedAdv -= OnErrorRewarded;
            YG2.onRewardAdv -= OnReward;
            YG2.onCloseAnyAdv -= RecoverGame;
            YG2.onErrorAnyAdv -= RecoverGame;

            if (_instance == this) _instance = null;
        }

        void Update()
        {
            // Страховка: платформа открыла рекламу, но так и не прислала закрытие.
            if (YG2.isSDKEnabled && YG2.nowAdsShow)
            {
                if (_adShownSince < 0f) _adShownSince = Time.realtimeSinceStartup;

                if (Time.realtimeSinceStartup - _adShownSince >= MaxAdDurationSeconds)
                {
                    Debug.LogWarning("[Ads] Реклама висит дольше " + MaxAdDurationSeconds +
                                     " с — принудительно закрываем.");
                    CancelPendingRequest();
                    ForceCloseAd();
                    return;
                }
            }
            else
            {
                _adShownSince = -1f;
            }

            if (!_requestPending) return;

            // Защита от «зависания»: платформа не прислала ни открытие, ни закрытие рекламы.
            if (Time.realtimeSinceStartup - _requestStartedAt >= RequestTimeoutSeconds)
            {
                Debug.LogWarning("[Ads] Реклама не ответила за " + RequestTimeoutSeconds +
                                 " с — принудительно снимаем паузу.");
                CancelPendingRequest();
                RecoverGame();
            }
        }

        // --- Публичное API ---

        /// <summary>Показать полноэкранную рекламу, если не истёк 5-минутный кулдаун.</summary>
        public static bool TryShowInterstitial()
        {
            // Во время обучения реклама не показывается: она ломает сценарий.
            if (Tutorial.Active) return false;

            var ads = Instance;
            return ads != null && ads.ShowInterstitialInternal();
        }

        /// <summary>Показать рекламу за награду. onFinished(true) — награда получена.</summary>
        public static bool TryShowRewarded(Action<bool> onFinished)
        {
            var ads = Instance;
            return ads != null && ads.ShowRewardedInternal(onFinished);
        }

        /// <summary>Клик по значку наградной рекламы рядом с золотом.</summary>
        public static void ShowRewardedFromIcon()
        {
            if (TryShowRewarded(delegate(bool success)
                {
                    if (success && GameRoot.Instance != null)
                        GameRoot.Instance.Toast("×2 опыт за бой активирован на 3 минуты!");
                })) return;

            if (GameRoot.Instance == null) return;

            if (!YG2.isSDKEnabled)
            {
                GameRoot.Instance.Toast("Реклама ещё загружается. Попробуйте чуть позже.");
                return;
            }

            float left = RewardedCooldownSecondsLeft;
            GameRoot.Instance.Toast(IsShowing
                ? "Реклама уже показывается."
                : IsBusy
                    ? "Реклама загружается..."
                    : "Наградная реклама будет доступна через " + FormatTime(left));
        }

        public static string FormatTime(float seconds)
        {
            int value = Mathf.Max(0, Mathf.CeilToInt(seconds));
            return (value / 60) + ":" + (value % 60).ToString("00");
        }

        // --- Показ ---

        bool ShowInterstitialInternal()
        {
            if (!YG2.isSDKEnabled || YG2.nowAdsShow || _requestPending) return false;
            if (InterstitialCooldownSecondsLeft > 0f) return false;
            if (!YG2.isTimerAdvCompleted) return false;

            BeginRequest();
            YG2.InterstitialAdvShow();
            return true;
        }

        bool ShowRewardedInternal(Action<bool> onFinished)
        {
            if (!YG2.isSDKEnabled || YG2.nowAdsShow || _requestPending) return false;
            if (RewardedCooldownSecondsLeft > 0f) return false;

            BeginRequest();
            _rewardPending = true;
            _rewardGranted = false;
            _rewardCallback = onFinished;
            YG2.RewardedAdvShow(RewardedId);
            return true;
        }

        void BeginRequest()
        {
            _requestPending = true;
            _requestStartedAt = Time.realtimeSinceStartup;
        }

        void CancelPendingRequest()
        {
            _requestPending = false;

            if (!_rewardPending) return;

            _rewardPending = false;
            _rewardGranted = false;
            var callback = _rewardCallback;
            _rewardCallback = null;
            if (callback != null) callback(false);
        }

        static void ForceCloseAd()
        {
            if (YG2.nowInterAdv) YGInsides.CloseInterAdv(true);
            else if (YG2.nowRewardAdv) YGInsides.CloseRewardedAdv();
            RecoverGame();
        }

        // --- События рекламы ---

        void OnOpenInterstitial()
        {
            _requestPending = false;
            _nextInterstitialAt = Time.realtimeSinceStartup + InterstitialCooldownSeconds;
            RememberCooldown(InterstitialPrefsKey);
            Sfx.SetAdPaused(true);
        }

        void OnCloseInterstitial()
        {
            _requestPending = false;
            Sfx.SetAdPaused(false);
            RecoverGame();
        }

        void OnErrorInterstitial()
        {
            _requestPending = false;
            Sfx.SetAdPaused(false);
            RecoverGame();
        }

        void OnOpenRewarded()
        {
            _requestPending = false;
            _nextRewardedAt = Time.realtimeSinceStartup + RewardedCooldownSeconds;
            RememberCooldown(RewardedPrefsKey);
            Sfx.SetAdPaused(true);
        }

        void OnCloseRewarded()
        {
            _requestPending = false;
            Sfx.SetAdPaused(false);

            if (_rewardPending && !_rewardGranted)
            {
                FinishReward(false);
            }

            _rewardPending = false;
            RecoverGame();
        }

        void OnErrorRewarded()
        {
            // Ошибка загрузки рекламы не должна «съедать» кулдаун.
            if (!_rewardGranted)
            {
                ClearCooldown(RewardedPrefsKey);
                _nextRewardedAt = 0f;
            }

            _requestPending = false;
            Sfx.SetAdPaused(false);

            if (_rewardPending && !_rewardGranted)
            {
                _rewardPending = false;
                FinishReward(false);
            }

            RecoverGame();
        }

        void OnReward(string id)
        {
            if (!_rewardPending || _rewardGranted) return;

            _rewardGranted = true;
            _xpBoostUntil = Time.realtimeSinceStartup + XpBoostDurationSeconds;
            _nextRewardedAt = Time.realtimeSinceStartup + RewardedCooldownSeconds;
            RememberCooldown(RewardedPrefsKey);
            FinishReward(true);
        }

        void FinishReward(bool success)
        {
            var callback = _rewardCallback;
            _rewardCallback = null;
            if (callback != null) callback(success);
        }

        /// <summary>
        /// Снимает паузу, даже если платформа по какой-то причине её не сняла.
        /// Именно это лечит «зависание» после наградной рекламы.
        /// </summary>
        static void RecoverGame()
        {
            YG2.nowInterAdv = false;
            YG2.nowRewardAdv = false;

            if (YG2.isPauseGame) YG2.PauseGame(false);

            AudioListener.pause = false;
            if (Time.timeScale <= 0.001f) Time.timeScale = 1f;
            Sfx.SetAdPaused(false);
        }

        // --- Кулдаун между сессиями ---

        static float GetPersistedCooldownLeft(string key, float cooldownSeconds)
        {
            string raw = PlayerPrefs.GetString(key, string.Empty);
            long ticks;
            if (!long.TryParse(raw, out ticks) || ticks <= 0) return 0f;

            DateTime last;
            try
            {
                last = new DateTime(ticks, DateTimeKind.Utc);
            }
            catch
            {
                return 0f;
            }

            double left = cooldownSeconds - (DateTime.UtcNow - last).TotalSeconds;
            return left <= 0.0 ? 0f : (float)left;
        }

        static void RememberCooldown(string key)
        {
            PlayerPrefs.SetString(key, DateTime.UtcNow.Ticks.ToString());
            PlayerPrefs.Save();
        }

        static void ClearCooldown(string key)
        {
            PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
        }
    }

    /// <summary>Значок наградной рекламы: иконка + таймер кулдауна/бонуса.</summary>
    public class RewardedAdIcon : MonoBehaviour
    {
        Image _icon;
        Text _status;
        Color _iconColor = Color.white;

        public void Init(Image icon, Text status)
        {
            _icon = icon;
            _status = status;
            if (_icon != null) _iconColor = _icon.color;
            Refresh();
        }

        void Update()
        {
            Refresh();
        }

        void Refresh()
        {
            if (_icon == null || _status == null) return;

            if (Ads.IsXpBoostActive)
            {
                _icon.color = _iconColor;
                _status.text = "×2 " + Ads.FormatTime(Ads.XpBoostSecondsLeft);
                _status.color = UiTheme.Accent;
            }
            else if (Ads.IsRewardedReady)
            {
                _icon.color = _iconColor;
                _status.text = "×2 ОПЫТ";
                _status.color = UiTheme.Accent;
            }
            else
            {
                _icon.color = new Color(_iconColor.r, _iconColor.g, _iconColor.b, 0.45f);
                _status.text = Ads.FormatTime(Ads.RewardedCooldownSecondsLeft);
                _status.color = UiTheme.Muted;
            }
        }
    }
}
