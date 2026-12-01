using System;
using System.Collections.Generic;
using UnityEngine;
using YG;

namespace AnimalArena
{
    public enum GameLanguage
    {
        Ru = 0,
        En = 1
    }

    /// <summary>
    /// Локализация игры (русский / английский).
    ///
    /// Стартовый язык берётся из Yandex Games SDK: плагин YourGames кладёт
    /// язык окружения (<c>ysdk.environment.i18n.lang</c>) в <see cref="YG2.lang"/>.
    /// Неизвестные SDK-языки трактуются как русский (основная аудитория игры).
    /// В редакторе язык симулируется через InfoYG → Simulation → Language.
    /// </summary>
    public static class Loc
    {
        public static GameLanguage Current { get; private set; } = GameLanguage.Ru;
        public static bool IsEnglish { get { return Current == GameLanguage.En; } }

        /// <summary>Событие смены языка. Подписывается GameRoot, чтобы перестроить UI.</summary>
        public static event Action Changed;

        static bool _initialized;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _initialized = false;
            Current = GameLanguage.Ru;
            Changed = null;
            YG2.onSwitchLang -= OnSdkLanguageChanged;
            YG2.onGetSDKData -= OnSdkDataReady;
        }

        /// <summary>
        /// Язык контролируется Yandex SDK: ручное переключение запрещено.
        /// В редакторе, на не-WebGL платформах и на локальном хосте SDK не считается
        /// «средой Яндекса», поэтому язык можно менять вручную (N).
        /// </summary>
        public static bool SdkControlsLanguage
        {
            get
            {
                if (!YG2.isSDKEnabled) return false;
                if (Application.isEditor) return false;
                if (Application.platform != RuntimePlatform.WebGLPlayer) return false;

                // В собранном билде плагин включает SDK и на локальном хосте
                // (шаблон пропускает Yandex SDK, но YGSendMessage.Start всё равно
                // вызывает StartInit). Для проверки билда язык должен слушаться N.
                return !IsLocalTestHost;
            }
        }

        /// <summary>
        /// Билд открыт локально или в локальной сети (localhost, 127.0.0.1,
        /// 192.168.x.x и т. п.) — это тестовый запуск, а не площадка Яндекс Игр.
        /// </summary>
        static bool IsLocalTestHost
        {
            get
            {
                if (Application.isEditor) return false;

                string url = Application.absoluteURL;
                if (string.IsNullOrEmpty(url)) return false;

                Uri uri;
                if (!Uri.TryCreate(url, UriKind.Absolute, out uri)) return false;
                if (uri.Scheme == Uri.UriSchemeFile) return true;

                string host = uri.Host.ToLowerInvariant();
                if (host == "localhost" || host == "127.0.0.1" || host == "0.0.0.0" ||
                    host == "::1" || host == "[::1]")
                {
                    return true;
                }

                if (host.EndsWith(".local")) return true;
                if (host.StartsWith("192.168.") || host.StartsWith("10.")) return true;

                if (host.StartsWith("172."))
                {
                    string[] parts = host.Split('.');
                    int second;
                    if (parts.Length == 4 && int.TryParse(parts[1], out second) &&
                        second >= 16 && second <= 31)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        /// <summary>Язык можно менять вручную (N) только вне среды Yandex.</summary>
        public static bool CanToggleManually { get { return !SdkControlsLanguage; } }

        /// <summary>
        /// Собранный билд открыт локально (localhost, 127.0.0.1, локальная сеть) —
        /// это режим проверки, а не площадка Яндекс Игр.
        /// </summary>
        public static bool IsLocalTestBuild
        {
            get { return !Application.isEditor && IsLocalTestHost; }
        }

        /// <summary>Инициализация языка из SDK. Вызывается до построения UI.</summary>
        public static void Initialize()
        {
            if (_initialized) return;
            _initialized = true;

            string sdkLang = YG2.isSDKEnabled ? YG2.lang : null;
            if (string.IsNullOrEmpty(sdkLang))
            {
                sdkLang = Application.systemLanguage == SystemLanguage.English ? "en" : "ru";
            }

            Current = ResolveLanguage(sdkLang);

            // SDK может уточнить язык после инициализации (например, при смене языка в Яндекс Играх).
            YG2.onSwitchLang -= OnSdkLanguageChanged;
            YG2.onSwitchLang += OnSdkLanguageChanged;

            // SDK может подключиться позже: тогда язык перестаёт зависеть от N.
            YG2.onGetSDKData -= OnSdkDataReady;
            YG2.onGetSDKData += OnSdkDataReady;
        }

        static void OnSdkLanguageChanged(string code)
        {
            if (!SdkControlsLanguage) return;
            ApplyLanguage(ResolveLanguage(code));
        }

        static void OnSdkDataReady()
        {
            if (!SdkControlsLanguage) return;

            string code = YG2.lang;
            if (string.IsNullOrEmpty(code))
            {
                code = Application.systemLanguage == SystemLanguage.English ? "en" : "ru";
            }
            ApplyLanguage(ResolveLanguage(code));
        }

        static void ApplyLanguage(GameLanguage language)
        {
            if (language == Current) return;
            Current = language;
            if (Changed != null) Changed();
        }

        public static string LanguageCode
        {
            get { return Current == GameLanguage.En ? "en" : "ru"; }
        }

        public static string LanguageName
        {
            get { return Current == GameLanguage.En ? "English" : "Русский"; }
        }

        /// <summary>Ручное переключение. Работает только без Yandex SDK.</summary>
        public static void SetLanguage(GameLanguage language)
        {
            if (SdkControlsLanguage) return;
            ApplyLanguage(language);
        }

        public static void ToggleLanguage()
        {
            if (SdkControlsLanguage) return;
            ApplyLanguage(Current == GameLanguage.Ru ? GameLanguage.En : GameLanguage.Ru);
        }

        static GameLanguage ResolveLanguage(string code)
        {
            if (string.IsNullOrEmpty(code)) return GameLanguage.Ru;
            code = code.Trim().ToLowerInvariant();

            // Английский (включая региональные варианты en-US / en-GB и коды плагина us/as/ai).
            if (code == "en" || code == "us" || code == "as" || code == "ai" ||
                code.StartsWith("en-") || code.StartsWith("en_"))
            {
                return GameLanguage.En;
            }

            // Русский и близкие языки, для которых у нас есть русская версия.
            if (code == "ru" || code == "be" || code == "uk" || code == "kk" ||
                code == "ky" || code == "uz" || code == "tg" || code == "tk" ||
                code == "az" || code == "hy" || code == "ka")
            {
                return GameLanguage.Ru;
            }

            // Остальные языки: игра выходит на русском как на основном рынке.
            return GameLanguage.Ru;
        }

        static string Get(string key)
        {
            string value;
            if (Current == GameLanguage.En)
            {
                if (En.TryGetValue(key, out value)) return value;
                if (Ru.TryGetValue(key, out value)) return value; // безопасный fallback
                return key;
            }

            if (Ru.TryGetValue(key, out value)) return value;
            if (En.TryGetValue(key, out value)) return value;
            return key;
        }

        /// <summary>Текст по ключу.</summary>
        public static string T(string key)
        {
            return Get(key);
        }

        /// <summary>Текст по ключу с подстановкой параметров (string.Format).</summary>
        public static string F(string key, params object[] args)
        {
            string template = Get(key);
            if (args == null || args.Length == 0) return template;
            try
            {
                return string.Format(template, args);
            }
            catch (FormatException)
            {
                return template;
            }
        }

        /// <summary>Склонение числительных. Для английского используются формы one/many.</summary>
        public static string Plural(int n, string oneKey, string fewKey, string manyKey)
        {
            if (Current == GameLanguage.En)
            {
                return T(n == 1 ? oneKey : manyKey);
            }

            int mod10 = n % 10;
            int mod100 = n % 100;
            if (mod10 == 1 && mod100 != 11) return T(oneKey);
            if (mod10 >= 2 && mod10 <= 4 && (mod100 < 12 || mod100 > 14)) return T(fewKey);
            return T(manyKey);
        }

        /// <summary>Имя животного по id с русским fallback для тестовых/временных определений.</summary>
        public static string AnimalName(string id, string fallback)
        {
            if (!string.IsNullOrEmpty(id))
            {
                string key = "animal." + id;
                string value;
                if (Current == GameLanguage.En)
                {
                    if (En.TryGetValue(key, out value)) return value;
                    if (Ru.TryGetValue(key, out value)) return value;
                }
                else if (Ru.TryGetValue(key, out value))
                {
                    return value;
                }
            }
            return fallback;
        }

        static readonly Dictionary<string, string> Ru = new Dictionary<string, string>
        {
            // --- Общее ---
            { "common.back", "НАЗАД" },
            { "common.cancel", "ОТМЕНА" },
            { "common.max", "МАКС" },
            { "common.gold", "золото" },
            { "common.unique", "УНИКАЛЬНЫЙ" },
            { "common.level", "ур. {0}" },
            { "common.level_short", "ур.{0}" },

            // --- Город ---
            { "city.farm_title", "ФЕРМА" },
            { "city.shop_title", "МАГАЗИН" },
            { "city.underground_title", "ПОДПОЛЬНЫЕ БОИ" },
            { "city.arena_title", "АРЕНА" },
            { "city.hint", "Нажми на здание" },

            // --- Магазин ---
            { "shop.title", "МАГАЗИН ЖИВОТНЫХ" },
            { "shop.count", "В инвентаре: {0}/10   ·   магазин: ур. {1}" },
            { "shop.price", "{0} золота" },
            { "shop.buy", "КУПИТЬ" },
            { "shop.stat_health", "ЗДР" },
            { "shop.stat_strength", "СИЛ" },
            { "shop.stat_agility", "ЛОВ" },
            { "shop.stat_stamina", "ВЫН" },
            { "shop.stat_aggression", "АГР" },

            // --- Ферма ---
            { "farm.title", "ФЕРМА" },
            { "farm.inventory", "ИНВЕНТАРЬ" },
            { "farm.drag_hint", "Перетащи в команду" },
            { "farm.unique", "УНИКАЛЬНЫЕ" },
            { "farm.team", "БОЕВАЯ КОМАНДА" },
            { "farm.need_stable", "нужно Стойло" },
            { "farm.team_status", "готовы к бою: {0}/{1}" },
            { "farm.buildings_title", "ЗДАНИЯ ФЕРМЫ · 5 УРОВНЕЙ КАЖДОЕ" },
            { "farm.empty_details", "<color=#8695A8>Выбери животное в инвентаре или в команде.\n\nСтойло даёт боевые слоты: 1 на старте и +1 за каждый уровень. Питомник продаёт животных сразу прокачанными, Школа даёт +10…50% опыта, Ветеринар лечит после боёв.\n\nСинергия микса: собери в отряде все 4 категории (танк, быстрый, тяжёлый, склизкий) — команда получит +10% урона и −10% получаемого урона.</color>" },
            { "farm.unique_reserve", "Резерв уникального" },
            { "farm.unique_empty", "<color=#E05A55><b>{0}</b></color>\nНаграда: <color=#F0B429>{1}</color>\n\n<color=#8695A8>Слот зарезервирован. Обычное животное сюда положить нельзя.\n\nУникальное животное нельзя купить или продать. Его можно ставить в команду и возвращать обратно в этот слот.</color>" },
            { "farm.sell", "ПРОДАТЬ" },
            { "farm.sell_plus", "ПРОДАТЬ +{0}" },
            { "farm.cannot_sell", "НЕЛЬЗЯ ПРОДАТЬ" },
            { "farm.not_for_sale", "НЕ ПРОДАЁТСЯ" },
            { "farm.price_cannot_sell", "<color=#E05A55><b>   ·   нельзя продать</b></color>" },
            { "farm.sell_popup_title", "ПРОДАТЬ ЖИВОТНОЕ?" },
            { "farm.sell_popup_body", "{0}, уровень {1}\n\nЦена продажи: {2} золота\n\nДействие необратимо." },
            { "farm.sell_popup_ok", "ПРОДАТЬ {0}" },
            { "farm.upgrade", "УЛУЧШИТЬ" },
            { "farm.build", "ПОСТРОИТЬ {0}" },
            { "farm.upgrade_cost", "УЛУЧШИТЬ {0}" },
            { "farm.max_level", "МАКС. УРОВЕНЬ" },
            { "farm.slot_locked", "ЗАКРЫТО" },
            { "farm.slot_stable", "СТОЙЛО" },
            { "farm.extra_stable", " · слотов в отряде: {0}" },
            { "farm.extra_kennel", " · животные в магазине: ур. {0}" },
            { "farm.extra_school", " · +{0}% опыта" },

            // --- Здания ---
            { "building.vet", "ВЕТЕРИНАР" },
            { "building.stable", "СТОЙЛО" },
            { "building.school", "ШКОЛА" },
            { "building.kennel", "ПИТОМНИК" },
            { "building.vet.icon", "ВЕТ" },
            { "building.stable.icon", "СТ" },
            { "building.school.icon", "ШК" },
            { "building.kennel.icon", "ПТ" },
            { "building.vet.not_built", "не построена\nлечение после боя" },
            { "building.vet.effect", "лечит {0}% макс. здоровья\nпосле боя серии" },
            { "building.stable.effect", "боевых слотов: {0} / {1}" },
            { "building.stable.no_stable", "\nбез стойла отряд = 0" },
            { "building.stable.per_level", "\n+1 слот за уровень" },
            { "building.school.effect", "+{0}% опыта за бой" },
            { "building.kennel.effect", "животные в магазине:\nур. {0}" },
            { "building.level_max", "ур. {0}/{1} · МАКС" },
            { "building.level_not_built", "не построено" },
            { "building.level", "ур. {0}/{1}" },

            // --- Арена ---
            { "arena.title", "АРЕНА · {0} УРОВНЕЙ" },
            { "arena.how", "КАК РАБОТАЕТ АРЕНА" },
            { "arena.tips", "• Уровень — это серия боёв. Внутри серии здоровье животных сохраняется.\n• Ветеринарная станция на Ферме лечит между боями серии.\n• Победа на 5, 10 и 15 уровнях открывает уникальное животное.\n• Синергия микса: все 4 категории в отряде — +10% урона и −10% получаемого урона." },
            { "arena.level", "УРОВЕНЬ {0}" },
            { "arena.unique", "◆ УНИКАЛЬНЫЙ" },
            { "arena.status_cleared", "ПРОЙДЕН" },
            { "arena.status_available", "ДОСТУПЕН" },
            { "arena.status_locked", "ЗАКРЫТ" },
            { "arena.enemy_bonus", " · ВРАГИ +{0}%" },
            { "arena.battle_label", "{0}×ур. {1}" },
            { "arena.battle_one", "бой" },
            { "arena.battle_few", "боя" },
            { "arena.battle_many", "боёв" },
            { "arena.summary", "{0} {1}: {2}." },
            { "arena.contract_locked", "Подпольный контракт откроется после 3 уровня Арены: 2 победы в Подполье → +{0}% к награде следующего уровня." },
            { "arena.contract_closed", "Подпольный контракт закрыт: 4-й уровень Арены уже пройден." },
            { "arena.contract_ready", "КОНТРАКТ ВЫПОЛНЕН · следующий уровень Арены даст +{0}% опыта и золота." },
            { "arena.contract_active", "КОНТРАКТ АРЕНЫ · победы в Подполье {0}/{1} · следующий уровень даст +{2}%" },
            { "arena.cleared_all", "АРЕНА ПРОЙДЕНА · все 15 уровней пройдены." },
            { "arena.battle_title", "АРЕНА · УРОВЕНЬ {0} · БОЙ {1}/{2}" },
            { "arena.defeat_title", "ПОРАЖЕНИЕ!" },
            { "arena.defeat_body", "Попробуйте собрать другую команду." },
            { "arena.no_team_title", "БОЕВАЯ КОМАНДА НЕ СОБРАНА" },
            { "arena.no_team_body", "В боевой команде нет животных.\n\nПеретащи хотя бы одного бойца из инвентаря в боевую команду на Ферме — и возвращайся на Арену." },
            { "arena.to_farm", "НА ФЕРМУ" },
            { "arena.to_arena", "К АРЕНЕ" },
            { "arena.next_battle", "СЛЕДУЮЩИЙ БОЙ" },
            { "arena.next_battle_note", "\n\nНаграда — после победы в серии. Дальше — следующий бой." },
            { "arena.win_title", "ПОБЕДА" },
            { "arena.level_cleared_title", "УРОВЕНЬ {0} ПРОЙДЕН" },
            { "arena.unique_reward", "\n\n<color=#C77DFF><b>Получено уникальное животное:</b>\n{0}</color>" },

            // --- Подполье ---
            { "underground.title", "ПОДПОЛЬНЫЕ БОИ" },
            { "underground.sub", "Один бой без серии. Противник собирается случайно из 16 базовых животных." },
            { "underground.rewards_title", "НАГРАДЫ" },
            { "underground.rewards_text", "Опыт = {0} × сумма уровней противников × множитель сложности (0.8 / 1.0 / 1.3).\nЗолото = 50% полученного опыта. Опыт делится между всеми животными команды." },
            { "underground.diff_easy", "ПРОСТОЙ" },
            { "underground.diff_normal", "СРЕДНИЙ" },
            { "underground.diff_hard", "СИЛЬНЫЙ" },
            { "underground.diff_easy_sub", "противник слабее тебя" },
            { "underground.diff_normal_sub", "равный бой" },
            { "underground.diff_hard_sub", "противник сильнее" },
            { "underground.composition", "Противник:\n{0} {1}\nуровень {2}" },
            { "underground.animal_one", "животное" },
            { "underground.animal_few", "животных" },
            { "underground.animal_many", "животных" },
            { "underground.reward", "Награда: ×{0}\nк опыту и золоту" },
            { "underground.need_team", "нужна боевая команда" },
            { "underground.go", "В БОЙ" },
            { "underground.contract_locked", "Контракт Арены откроется после 3 уровня Арены: 2 победы здесь → +{0}% к награде следующего уровня." },
            { "underground.contract_closed", "Контракт Арены закрыт: 4-й уровень Арены уже пройден." },
            { "underground.contract_ready", "КОНТРАКТ АРЕНЫ ВЫПОЛНЕН · +{0}% опыта и золота на 4-м уровне Арены." },
            { "underground.contract_active", "КОНТРАКТ АРЕНЫ · победы {0}/{1} → +{2}% к награде 4-го уровня Арены." },
            { "underground.contract_done_toast", "Контракт Арены выполнен: 4-й уровень даст +{0}% опыта и золота." },
            { "underground.contract_progress", "\n\n<color=#F0B429><b>Подпольный контракт: {0}/{1}</b>{2}</color>" },
            { "underground.contract_progress_ready", " · бонус к 4-му уровню Арены готов" },
            { "underground.battle_title", "ПОДПОЛЬЕ · {0} · {1} на {2}" },
            { "underground.defeat_title", "ВЫ ПРОИГРАЛИ!" },
            { "underground.defeat_body", "Попробуйте ещё раз." },
            { "underground.to_underground", "К ПОДПОЛЬЮ" },

            // --- Бой ---
            { "battle.round", "РАУНД {0}" },
            { "battle.player_team", "ТВОЯ КОМАНДА" },
            { "battle.enemy", "ПРОТИВНИК" },
            { "battle.vs", "ПРОТИВ" },
            { "battle.hint", "Автобой · защита — смена цвета · атака — рывок к противнику" },
            { "battle.speed", "СКОРОСТЬ ×{0}" },
            { "battle.log_start", "Бой начинается…" },
            { "battle.round_start_log", "Раунд {0} — бойцы выбирают действия" },
            { "battle.finished", "БОЙ ОКОНЧЕН" },
            { "battle.player_label", "ТВОЯ КОМАНДА · {0}" },
            { "battle.enemy_label", "ПРОТИВНИК · {0}" },
            { "battle.defend_badge", "ЗАЩ" },
            { "battle.level", "ур. {0}" },
            { "battle.dead_level", "ур. {0} · выбыл" },
            { "battle.popup_defend", "ЗАЩИТА" },
            { "battle.popup_stunned", "ОГЛУШЁН" },
            { "battle.popup_miss", "ПРОМАХ" },
            { "battle.popup_dead", "ПОВЕРЖЕН" },
            { "battle.pause", "ПАУЗА" },
            { "battle.close_hint", "Клик вне карточки — закрыть" },
            { "battle.log_defend", "{0}: {1}" },
            { "battle.log_stun_defend", "{0}: оглушён, только защищается" },
            { "battle.log_no_stamina", "{0}: нет выносливости, защищается" },
            { "battle.log_miss", "{0} уворачивается" },
            { "battle.log_vanished", "{0} растворяется — промах" },
            { "battle.log_hit", "{0} получает {1}" },
            { "battle.log_counter", " · контратака {0}" },
            { "battle.log_stunned", " · оглушён" },
            { "battle.log_heal", " · лечение {0}" },
            { "battle.log_death", "{0} повержен" },
            { "battle.log_death_counter", "{0} повержен контратакой" },
            { "battle.log_splash", "{0} задет топотом на {1}" },
            { "battle.finish_win", "Победа!" },
            { "battle.finish_lose", "Поражение" },
            { "battle.finish_limit", "Лимит раундов: победа по остатку здоровья" },
            { "battle.finish_stall", "Бой затянулся: победа по остатку здоровья" },

            // --- Награды и системные сообщения ---
            { "reward.xp", "+{0} опыта" },
            { "reward.ad_bonus", " <color=#F0B429><b>(×{0} бонус рекламы)</b></color>" },
            { "reward.gold", "   ·   +{0} золота" },
            { "reward.new_levels", "\n\nНовый уровень:" },
            { "reward.levelup", "{0} → ур. {1}" },

            // --- Попапы / тосты ---
            { "toast.no_stable", "Сначала построй Стойло на Ферме — без него отряд равен 0." },
            { "toast.no_alive", "В команде нет живых животных. Загляни на Ферму." },
            { "toast.no_team_animals", "В команде нет животных. Загляни на Ферму." },
            { "toast.arena_locked", "Этот уровень Арены ещё закрыт." },
            { "toast.arena_cleared", "Уровень уже пройден — повторное прохождение запрещено." },
            { "toast.no_gold", "Не хватает золота: нужно {0}" },
            { "toast.inventory_full", "Инвентарь заполнен (10/10). Освободи слот на Ферме." },
            { "toast.bought", "Куплен: {0} (ур. {1})" },
            { "toast.unique_not_sell", "Уникальных животных нельзя продать — только убрать в их слот." },
            { "toast.last_animal", "Нельзя продать последнее животное — у тебя не останется ни одного." },
            { "toast.sold", "Продан: {0} (ур. {1}) за {2} золота" },
            { "toast.building_max", "{0}: максимальный уровень." },
            { "toast.building_upgraded", "{0} → ур. {1}{2}" },
            { "toast.language", "Язык: {0}" },
            { "toast.slot_closed", "Слот закрыт: улучши Стойло на Ферме." },
            { "toast.reserved_slot", "Сюда нельзя: слоты уникальных зарезервированы." },
            { "toast.unique_cant_sell", "Уникальных животных нельзя продать." },
            { "toast.last_animal_sell", "Нельзя продать последнее животное — у тебя не останется ни одного." },

            // --- Обучение ---
            { "tutorial.tag", "ОБУЧЕНИЕ" },
            { "tutorial.done", "Обучение пройдено!" },
            { "tutorial.step_farm", "Нажми на Ферму" },
            { "tutorial.step_stable", "Построй Стойло 2-го уровня" },
            { "tutorial.step_shop", "Зайди в Магазин" },
            { "tutorial.step_turtle", "Купи Черепаху" },
            { "tutorial.step_team", "Вернись на Ферму" },
            { "tutorial.step_drag", "Перетащи черепаху в боевой слот" },
            { "tutorial.step_arena", "Открой Арену" },
            { "tutorial.step_fight", "Начни бой на 1 уровне" },
            { "tutorial.step_enemy", "Нажми на животное противника" },
            { "tutorial.step_close", "Нажми в любом месте, чтобы продолжить бой" },
            { "tutorial.step_watch", "Дождись конца боя и получи награду" },

            // --- Реклама ---
            { "ads.boost", "×2 опыт за бой активирован на 3 минуты!" },
            { "ads.not_loaded", "Реклама ещё загружается. Попробуйте чуть позже." },
            { "ads.showing", "Реклама уже показывается." },
            { "ads.loading", "Реклама загружается..." },
            { "ads.cooldown", "Наградная реклама будет доступна через {0}" },
            { "ads.ready", "×2 ОПЫТ" },

            // --- Сохранения ---
            { "save.account", "АККАУНТ" },
            { "save.cloud_uploaded", "Прогресс отправлен в облако." },
            { "save.local_to_cloud", "Локальный прогресс перенесён в облако." },
            { "save.cloud_loaded", "Облачное сохранение загружено." },

            // --- Карточка животного ---
            { "card.level_xp", "Уровень {0}   Опыт {1}/{2}" },
            { "card.health", "Здоровье" },
            { "card.stamina", "Выносливость" },
            { "card.strength", "Сила" },
            { "card.agility", "Ловкость" },
            { "card.aggression", "Агрессивность" },
            { "card.hit", "Попадание" },
            { "card.dodge", "Уворот" },
            { "card.attack", "Атака" },
            { "card.defense", "Защита" },
            { "card.stamina_cost", "Выносливость за атаку: {0}% запаса." },
            { "card.unique_price", "<color=#C77DFF>Выдаётся за прохождение Арены.</color>" },
            { "card.price", "Цена: <color=#F0B429>{0}</color>   ·   продажа: <color=#E05A55>{1}</color>" },

            // --- Категории ---
            { "category.tank", "Танк" },
            { "category.fast", "Быстрый" },
            { "category.heavy", "Тяжёлый" },
            { "category.slimy", "Склизкий" },
            { "category.tank.short", "ТАНК" },
            { "category.fast.short", "БЫСТР" },
            { "category.heavy.short", "ТЯЖ" },
            { "category.slimy.short", "СКЛИЗ" },
            { "category.unique_prefix", "УНИКАЛЬНЫЙ · " },

            // --- Животные ---
            { "animal.turtle", "Черепаха" },
            { "animal.armadillo", "Броненосец" },
            { "animal.porcupine", "Дикобраз" },
            { "animal.beaver", "Бобр" },
            { "animal.panther", "Пантера" },
            { "animal.puma", "Пума" },
            { "animal.lynx", "Рысь" },
            { "animal.cheetah", "Гепард" },
            { "animal.rhino", "Носорог" },
            { "animal.elephant", "Слон" },
            { "animal.gorilla", "Горилла" },
            { "animal.bear", "Бурый медведь" },
            { "animal.snake", "Змея" },
            { "animal.frog", "Лягушка" },
            { "animal.eel", "Угорь" },
            { "animal.salamander", "Саламандра" },
            { "animal.ancient_turtle", "Древняя Черепаха" },
            { "animal.shadow_cat", "Тень-Кот" },
            { "animal.mammoth", "Мамонт" },
            { "animal.kraken", "Кракен" },

            // --- Способности ---
            { "spell.tank.attack.name", "Глухой удар" },
            { "spell.tank.attack.desc", "Урон 100% силы, точность -30%." },
            { "spell.fast.attack.name", "Скоростной удар" },
            { "spell.fast.attack.desc", "Урон 120% силы, точность +20%. Лечит 30% урона и даёт +20% уворота до конца хода." },
            { "spell.heavy.attack.name", "Сокрушающий удар" },
            { "spell.heavy.attack.desc", "Урон 155% силы, точность -25%." },
            { "spell.slimy.attack.name", "Скользкий удар" },
            { "spell.slimy.attack.desc", "Урон 120% силы, точность +12%. Даёт +20% уворота до конца хода." },
            { "spell.tank.defense.name", "Глухая защита" },
            { "spell.tank.defense.desc", "Поглощает 50% урона и возвращает 120% поглощённого." },
            { "spell.fast.defense.name", "Уклонение" },
            { "spell.fast.defense.desc", "Уворот +60% и возврат 20% исходной атаки." },
            { "spell.heavy.defense.name", "Стойка" },
            { "spell.heavy.defense.desc", "Поглощает 40% входящего урона. Действует раунд." },
            { "spell.slimy.defense.name", "Слизь" },
            { "spell.slimy.defense.desc", "Поглощает 50% урона, уворот +55%. Возвращает 40% исходной атаки." },
            { "spell.shadow_cat.attack.name", "Удар из тени" },
            { "spell.shadow_cat.attack.desc", "Урон 120% силы, точность +30%. При попадании уворот +20% до конца хода." },
            { "spell.ancient_turtle.attack.name", "Древний таран" },
            { "spell.ancient_turtle.attack.desc", "Урон 110% силы, точность -30%. С шансом 25% оглушает: цель пропускает следующую атаку." },
            { "spell.mammoth.attack.name", "Топот" },
            { "spell.mammoth.attack.desc", "Урон 125% силы, точность -10%. Задевает всех врагов: основная цель 100%, остальные 50%." },
            { "spell.kraken.attack.name", "Хватка щупалец" },
            { "spell.kraken.attack.desc", "Две атаки по 65% силы, точность +15% каждая." },
            { "spell.shadow_cat.defense.name", "Растворение" },
            { "spell.shadow_cat.defense.desc", "Уворот +35%. Первая атака по коту за бой промахивается." },
            { "spell.ancient_turtle.defense.name", "Вечный панцирь" },
            { "spell.ancient_turtle.defense.desc", "Поглощает 45% урона и возвращает 60% поглощённого." },
            { "spell.mammoth.defense.name", "Аура страха" },
            { "spell.mammoth.defense.desc", "Поглощает 30% урона. Снижает агрессию всех врагов на 20% со следующего хода." },
            { "spell.kraken.defense.name", "Чернильная завеса" },
            { "spell.kraken.defense.desc", "Уворот +40%, шанс попадания врагов по Кракену -20% до конца хода." },

            // --- Подсказки уникальных ---
            { "unique.hint_arena5", "АРЕНА 5" },
            { "unique.hint_arena10", "АРЕНА 10" },
            { "unique.hint_arena15", "АРЕНА 15" }
        };

        static readonly Dictionary<string, string> En = new Dictionary<string, string>
        {
            // --- Common ---
            { "common.back", "BACK" },
            { "common.cancel", "CANCEL" },
            { "common.max", "MAX" },
            { "common.gold", "gold" },
            { "common.unique", "UNIQUE" },
            { "common.level", "lv. {0}" },
            { "common.level_short", "lv.{0}" },

            // --- City ---
            { "city.farm_title", "FARM" },
            { "city.shop_title", "SHOP" },
            { "city.underground_title", "UNDERGROUND FIGHTS" },
            { "city.arena_title", "ARENA" },
            { "city.hint", "Tap a building" },

            // --- Shop ---
            { "shop.title", "ANIMAL SHOP" },
            { "shop.count", "Inventory: {0}/10   ·   shop: lvl {1}" },
            { "shop.price", "{0} gold" },
            { "shop.buy", "BUY" },
            { "shop.stat_health", "HP" },
            { "shop.stat_strength", "STR" },
            { "shop.stat_agility", "AGI" },
            { "shop.stat_stamina", "STA" },
            { "shop.stat_aggression", "AGR" },

            // --- Farm ---
            { "farm.title", "FARM" },
            { "farm.inventory", "INVENTORY" },
            { "farm.drag_hint", "Drag to team" },
            { "farm.unique", "UNIQUE" },
            { "farm.team", "BATTLE TEAM" },
            { "farm.need_stable", "Stable required" },
            { "farm.team_status", "ready for battle: {0}/{1}" },
            { "farm.buildings_title", "FARM BUILDINGS · 5 LEVELS EACH" },
            { "farm.empty_details", "<color=#8695A8>Select an animal in the inventory or team.\n\nThe Stable provides battle slots: 1 at the start and +1 per level. The Kennel sells animals already leveled up, the School gives +10…50% XP, and the Vet heals after battles.\n\nMix synergy: have all 4 categories in your team (tank, fast, heavy, slimy) — the team gets +10% damage and −10% damage taken.</color>" },
            { "farm.unique_reserve", "Unique reserve" },
            { "farm.unique_empty", "<color=#E05A55><b>{0}</b></color>\nReward: <color=#F0B429>{1}</color>\n\n<color=#8695A8>This slot is reserved. A regular animal cannot be placed here.\n\nA unique animal cannot be bought or sold. You can put it in your team and return it to this slot.</color>" },
            { "farm.sell", "SELL" },
            { "farm.sell_plus", "SELL +{0}" },
            { "farm.cannot_sell", "CANNOT SELL" },
            { "farm.not_for_sale", "NOT FOR SALE" },
            { "farm.price_cannot_sell", "<color=#E05A55><b>   ·   cannot sell</b></color>" },
            { "farm.sell_popup_title", "SELL ANIMAL?" },
            { "farm.sell_popup_body", "{0}, level {1}\n\nSale price: {2} gold\n\nThis action is irreversible." },
            { "farm.sell_popup_ok", "SELL {0}" },
            { "farm.upgrade", "UPGRADE" },
            { "farm.build", "BUILD {0}" },
            { "farm.upgrade_cost", "UPGRADE {0}" },
            { "farm.max_level", "MAX LEVEL" },
            { "farm.slot_locked", "LOCKED" },
            { "farm.slot_stable", "STABLE" },
            { "farm.extra_stable", " · team slots: {0}" },
            { "farm.extra_kennel", " · shop animals: lv. {0}" },
            { "farm.extra_school", " · +{0}% XP" },

            // --- Buildings ---
            { "building.vet", "VET" },
            { "building.stable", "STABLE" },
            { "building.school", "SCHOOL" },
            { "building.kennel", "KENNEL" },
            { "building.vet.icon", "VET" },
            { "building.stable.icon", "STB" },
            { "building.school.icon", "SCH" },
            { "building.kennel.icon", "KEN" },
            { "building.vet.not_built", "not built\nheals after battle" },
            { "building.vet.effect", "heals {0}% max HP\nafter a series battle" },
            { "building.stable.effect", "battle slots: {0} / {1}" },
            { "building.stable.no_stable", "\nno stable: team = 0" },
            { "building.stable.per_level", "\n+1 slot per level" },
            { "building.school.effect", "+{0}% XP per battle" },
            { "building.kennel.effect", "animals in the shop:\nlv. {0}" },
            { "building.level_max", "lv. {0}/{1} · MAX" },
            { "building.level_not_built", "not built" },
            { "building.level", "lv. {0}/{1}" },

            // --- Arena ---
            { "arena.title", "ARENA · {0} LEVELS" },
            { "arena.how", "HOW THE ARENA WORKS" },
            { "arena.tips", "• A level is a series of battles. Your animals' health carries over between battles in a series.\n• The Vet on the Farm heals between battles in a series.\n• Winning levels 5, 10 and 15 unlocks a unique animal.\n• Mix synergy: all 4 categories in your team — +10% damage and −10% damage taken." },
            { "arena.level", "LEVEL {0}" },
            { "arena.unique", "◆ UNIQUE" },
            { "arena.status_cleared", "CLEARED" },
            { "arena.status_available", "AVAILABLE" },
            { "arena.status_locked", "LOCKED" },
            { "arena.enemy_bonus", " · ENEMIES +{0}%" },
            { "arena.battle_label", "{0}×lv. {1}" },
            { "arena.battle_one", "battle" },
            { "arena.battle_few", "battles" },
            { "arena.battle_many", "battles" },
            { "arena.summary", "{0} {1}: {2}." },
            { "arena.contract_locked", "The Underground contract unlocks after Arena level 3: 2 Underground wins → +{0}% reward for the next level." },
            { "arena.contract_closed", "The Underground contract is closed: Arena level 4 is already cleared." },
            { "arena.contract_ready", "CONTRACT COMPLETE · the next Arena level grants +{0}% XP and gold." },
            { "arena.contract_active", "ARENA CONTRACT · Underground wins {0}/{1} · next level grants +{2}%" },
            { "arena.cleared_all", "ARENA CLEARED · all 15 levels complete." },
            { "arena.battle_title", "ARENA · LEVEL {0} · BATTLE {1}/{2}" },
            { "arena.defeat_title", "DEFEAT!" },
            { "arena.defeat_body", "Try assembling a different team." },
            { "arena.no_team_title", "NO BATTLE TEAM" },
            { "arena.no_team_body", "There are no animals in your battle team.\n\nDrag at least one fighter from the inventory into the battle team on the Farm — then return to the Arena." },
            { "arena.to_farm", "TO FARM" },
            { "arena.to_arena", "TO ARENA" },
            { "arena.next_battle", "NEXT BATTLE" },
            { "arena.next_battle_note", "\n\nReward is granted after the series. Next battle in the series." },
            { "arena.win_title", "VICTORY" },
            { "arena.level_cleared_title", "LEVEL {0} CLEARED" },
            { "arena.unique_reward", "\n\n<color=#C77DFF><b>Unique animal received:</b>\n{0}</color>" },

            // --- Underground ---
            { "underground.title", "UNDERGROUND FIGHTS" },
            { "underground.sub", "One battle, no series. The enemy is assembled randomly from 16 base animals." },
            { "underground.rewards_title", "REWARDS" },
            { "underground.rewards_text", "XP = {0} × sum of enemy levels × difficulty multiplier (0.8 / 1.0 / 1.3).\nGold = 50% of XP earned. XP is split between all team animals." },
            { "underground.diff_easy", "EASY" },
            { "underground.diff_normal", "NORMAL" },
            { "underground.diff_hard", "HARD" },
            { "underground.diff_easy_sub", "weaker enemy" },
            { "underground.diff_normal_sub", "even fight" },
            { "underground.diff_hard_sub", "stronger enemy" },
            { "underground.composition", "Enemy:\n{0} {1}\nlevel {2}" },
            { "underground.animal_one", "animal" },
            { "underground.animal_few", "animals" },
            { "underground.animal_many", "animals" },
            { "underground.reward", "Reward: ×{0}\nto XP and gold" },
            { "underground.need_team", "battle team required" },
            { "underground.go", "FIGHT" },
            { "underground.contract_locked", "The Arena contract unlocks after Arena level 3: 2 wins here → +{0}% reward for the next level." },
            { "underground.contract_closed", "The Arena contract is closed: Arena level 4 is already cleared." },
            { "underground.contract_ready", "ARENA CONTRACT COMPLETE · +{0}% XP and gold on Arena level 4." },
            { "underground.contract_active", "ARENA CONTRACT · wins {0}/{1} → +{2}% reward on Arena level 4." },
            { "underground.contract_done_toast", "Arena contract complete: level 4 grants +{0}% XP and gold." },
            { "underground.contract_progress", "\n\n<color=#F0B429><b>Underground contract: {0}/{1}</b>{2}</color>" },
            { "underground.contract_progress_ready", " · bonus for Arena level 4 ready" },
            { "underground.battle_title", "UNDERGROUND · {0} · {1} vs {2}" },
            { "underground.defeat_title", "YOU LOST!" },
            { "underground.defeat_body", "Try again." },
            { "underground.to_underground", "TO UNDERGROUND" },

            // --- Battle ---
            { "battle.round", "ROUND {0}" },
            { "battle.player_team", "YOUR TEAM" },
            { "battle.enemy", "ENEMY" },
            { "battle.vs", "VS" },
            { "battle.hint", "Auto battle · defense changes color · attack lunges at the enemy" },
            { "battle.speed", "SPEED ×{0}" },
            { "battle.log_start", "The battle begins…" },
            { "battle.round_start_log", "Round {0} — fighters choose actions" },
            { "battle.finished", "BATTLE OVER" },
            { "battle.player_label", "YOUR TEAM · {0}" },
            { "battle.enemy_label", "ENEMY · {0}" },
            { "battle.defend_badge", "DEF" },
            { "battle.level", "lv. {0}" },
            { "battle.dead_level", "lv. {0} · down" },
            { "battle.popup_defend", "DEFEND" },
            { "battle.popup_stunned", "STUNNED" },
            { "battle.popup_miss", "MISS" },
            { "battle.popup_dead", "DEFEATED" },
            { "battle.pause", "PAUSED" },
            { "battle.close_hint", "Click outside the card to close" },
            { "battle.log_defend", "{0}: {1}" },
            { "battle.log_stun_defend", "{0}: stunned, defends only" },
            { "battle.log_no_stamina", "{0}: out of stamina, defends" },
            { "battle.log_miss", "{0} dodges" },
            { "battle.log_vanished", "{0} dissolves — miss" },
            { "battle.log_hit", "{0} takes {1}" },
            { "battle.log_counter", " · counter {0}" },
            { "battle.log_stunned", " · stunned" },
            { "battle.log_heal", " · heal {0}" },
            { "battle.log_death", "{0} is defeated" },
            { "battle.log_death_counter", "{0} is defeated by a counter" },
            { "battle.log_splash", "{0} is hit by the stomp for {1}" },
            { "battle.finish_win", "Victory!" },
            { "battle.finish_lose", "Defeat" },
            { "battle.finish_limit", "Round limit: victory by remaining health" },
            { "battle.finish_stall", "Battle dragged on: victory by remaining health" },

            // --- Rewards / system ---
            { "reward.xp", "+{0} XP" },
            { "reward.ad_bonus", " <color=#F0B429><b>(×{0} ad bonus)</b></color>" },
            { "reward.gold", "   ·   +{0} gold" },
            { "reward.new_levels", "\n\nNew level:" },
            { "reward.levelup", "{0} → lv. {1}" },

            // --- Toasts ---
            { "toast.no_stable", "Build a Stable on the Farm first — without it your team is 0." },
            { "toast.no_alive", "No living animals in the team. Visit the Farm." },
            { "toast.no_team_animals", "No animals in the team. Visit the Farm." },
            { "toast.arena_locked", "This Arena level is still locked." },
            { "toast.arena_cleared", "This level is already cleared — replay is disabled." },
            { "toast.no_gold", "Not enough gold: {0} needed" },
            { "toast.inventory_full", "Inventory is full (10/10). Free a slot on the Farm." },
            { "toast.bought", "Bought: {0} (lv. {1})" },
            { "toast.unique_not_sell", "Unique animals cannot be sold — only returned to their slot." },
            { "toast.last_animal", "You cannot sell your last animal — you would have none left." },
            { "toast.sold", "Sold: {0} (lv. {1}) for {2} gold" },
            { "toast.building_max", "{0}: max level." },
            { "toast.building_upgraded", "{0} → lv. {1}{2}" },
            { "toast.language", "Language: {0}" },
            { "toast.slot_closed", "Slot locked: upgrade the Stable on the Farm." },
            { "toast.reserved_slot", "Not allowed: unique slots are reserved." },
            { "toast.unique_cant_sell", "Unique animals cannot be sold." },
            { "toast.last_animal_sell", "You cannot sell your last animal — you would have none left." },

            // --- Tutorial ---
            { "tutorial.tag", "TUTORIAL" },
            { "tutorial.done", "Tutorial complete!" },
            { "tutorial.step_farm", "Tap the Farm" },
            { "tutorial.step_stable", "Build a level 2 Stable" },
            { "tutorial.step_shop", "Open the Shop" },
            { "tutorial.step_turtle", "Buy a Turtle" },
            { "tutorial.step_team", "Return to the Farm" },
            { "tutorial.step_drag", "Drag the turtle into a battle slot" },
            { "tutorial.step_arena", "Open the Arena" },
            { "tutorial.step_fight", "Start a battle on level 1" },
            { "tutorial.step_enemy", "Tap an enemy animal" },
            { "tutorial.step_close", "Tap anywhere to continue the battle" },
            { "tutorial.step_watch", "Wait for the battle to end and claim your reward" },

            // --- Ads ---
            { "ads.boost", "×2 battle XP activated for 3 minutes!" },
            { "ads.not_loaded", "Ads are still loading. Try again a little later." },
            { "ads.showing", "An ad is already showing." },
            { "ads.loading", "Ad is loading..." },
            { "ads.cooldown", "Rewarded ad available in {0}" },
            { "ads.ready", "×2 XP" },

            // --- Saves ---
            { "save.account", "ACCOUNT" },
            { "save.cloud_uploaded", "Progress uploaded to the cloud." },
            { "save.local_to_cloud", "Local progress moved to the cloud." },
            { "save.cloud_loaded", "Cloud save loaded." },

            // --- Animal card ---
            { "card.level_xp", "Level {0}   XP {1}/{2}" },
            { "card.health", "Health" },
            { "card.stamina", "Stamina" },
            { "card.strength", "Strength" },
            { "card.agility", "Agility" },
            { "card.aggression", "Aggression" },
            { "card.hit", "Hit" },
            { "card.dodge", "Dodge" },
            { "card.attack", "Attack" },
            { "card.defense", "Defense" },
            { "card.stamina_cost", "Stamina per attack: {0}% of max." },
            { "card.unique_price", "<color=#C77DFF>Granted for clearing the Arena.</color>" },
            { "card.price", "Price: <color=#F0B429>{0}</color>   ·   sell: <color=#E05A55>{1}</color>" },

            // --- Categories ---
            { "category.tank", "Tank" },
            { "category.fast", "Fast" },
            { "category.heavy", "Heavy" },
            { "category.slimy", "Slimy" },
            { "category.tank.short", "TANK" },
            { "category.fast.short", "FAST" },
            { "category.heavy.short", "HEAVY" },
            { "category.slimy.short", "SLIMY" },
            { "category.unique_prefix", "UNIQUE · " },

            // --- Animals ---
            { "animal.turtle", "Turtle" },
            { "animal.armadillo", "Armadillo" },
            { "animal.porcupine", "Porcupine" },
            { "animal.beaver", "Beaver" },
            { "animal.panther", "Panther" },
            { "animal.puma", "Puma" },
            { "animal.lynx", "Lynx" },
            { "animal.cheetah", "Cheetah" },
            { "animal.rhino", "Rhino" },
            { "animal.elephant", "Elephant" },
            { "animal.gorilla", "Gorilla" },
            { "animal.bear", "Brown Bear" },
            { "animal.snake", "Snake" },
            { "animal.frog", "Frog" },
            { "animal.eel", "Eel" },
            { "animal.salamander", "Salamander" },
            { "animal.ancient_turtle", "Ancient Turtle" },
            { "animal.shadow_cat", "Shadow Cat" },
            { "animal.mammoth", "Mammoth" },
            { "animal.kraken", "Kraken" },

            // --- Spells ---
            { "spell.tank.attack.name", "Blunt Strike" },
            { "spell.tank.attack.desc", "100% strength damage, −30% accuracy." },
            { "spell.fast.attack.name", "Speed Strike" },
            { "spell.fast.attack.desc", "120% strength damage, +20% accuracy. Heals 30% of damage and grants +20% dodge until end of turn." },
            { "spell.heavy.attack.name", "Crushing Blow" },
            { "spell.heavy.attack.desc", "155% strength damage, −25% accuracy." },
            { "spell.slimy.attack.name", "Slippery Strike" },
            { "spell.slimy.attack.desc", "120% strength damage, +12% accuracy. Grants +20% dodge until end of turn." },
            { "spell.tank.defense.name", "Blunt Guard" },
            { "spell.tank.defense.desc", "Absorbs 50% of damage and returns 120% of the absorbed amount." },
            { "spell.fast.defense.name", "Evasion" },
            { "spell.fast.defense.desc", "+60% dodge and returns 20% of the incoming attack." },
            { "spell.heavy.defense.name", "Stance" },
            { "spell.heavy.defense.desc", "Absorbs 40% of incoming damage. Lasts one round." },
            { "spell.slimy.defense.name", "Slime" },
            { "spell.slimy.defense.desc", "Absorbs 50% of damage, +55% dodge. Returns 40% of the incoming attack." },
            { "spell.shadow_cat.attack.name", "Shadow Strike" },
            { "spell.shadow_cat.attack.desc", "120% strength damage, +30% accuracy. On hit, +20% dodge until end of turn." },
            { "spell.ancient_turtle.attack.name", "Ancient Ram" },
            { "spell.ancient_turtle.attack.desc", "110% strength damage, −30% accuracy. 25% chance to stun: the target skips its next attack." },
            { "spell.mammoth.attack.name", "Stomp" },
            { "spell.mammoth.attack.desc", "125% strength damage, −10% accuracy. Hits all enemies: main target 100%, others 50%." },
            { "spell.kraken.attack.name", "Tentacle Grasp" },
            { "spell.kraken.attack.desc", "Two attacks at 65% strength each, +15% accuracy each." },
            { "spell.shadow_cat.defense.name", "Dissolve" },
            { "spell.shadow_cat.defense.desc", "+35% dodge. The first attack against the cat each battle misses." },
            { "spell.ancient_turtle.defense.name", "Eternal Shell" },
            { "spell.ancient_turtle.defense.desc", "Absorbs 45% of damage and returns 60% of the absorbed amount." },
            { "spell.mammoth.defense.name", "Aura of Fear" },
            { "spell.mammoth.defense.desc", "Absorbs 30% of damage. Reduces all enemies' aggression by 20% from the next turn." },
            { "spell.kraken.defense.name", "Ink Veil" },
            { "spell.kraken.defense.desc", "+40% dodge, enemies' chance to hit the Kraken −20% until end of turn." },

            // --- Unique hints ---
            { "unique.hint_arena5", "ARENA 5" },
            { "unique.hint_arena10", "ARENA 10" },
            { "unique.hint_arena15", "ARENA 15" }
        };
    }
}
