using System;
using System.Collections.Generic;
using UnityEngine;
using YG;

namespace AnimalArena
{
    /// <summary>
    /// Звуковые эффекты и фоновая музыка.
    ///
    /// Клик собирается вручную из сырого WAV (Resources/ClickPcm.bytes) через
    /// AudioClip.Create + SetData: обычный аудио-импорт Unity при сборке WebGL
    /// превращал этот клип почти в полную тишину.
    /// </summary>
    public class Sfx : MonoBehaviour
    {
        const string ClickResource = "ClickPcm";
        const string SfxFolder = "Sfx/";
        const string MusicFolder = "Music/";
        const string MusicManifest = "Music/tracks";

        const float MusicVolume = 0.32f;
        const float SfxVolume = 0.8f;
        const float ClickVolume = 0.65f;
        const string SoundPrefKey = "AnimalArena.SoundEnabled";

        // Если источник перестал играть не сам (браузер остановил звук при
        // сворачивании вкладки, показал рекламу или заблокировал автозапуск),
        // продолжаем тот же трек. Повторные попытки — не чаще этого интервала.
        const float ResumeRetrySeconds = 0.35f;

        // Трек считается доигравшим, если он был в самом конце. Только в этом
        // случае можно включать следующий — иначе музыка «менялась» бы после
        // рекламы и любого клика по странице Яндекс Игр.
        const float TrackEndTolerance = 0.1f;

        static Sfx _instance;
        static bool? _soundEnabled;

        public static Sfx Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject("Sfx");
                    go.AddComponent<Sfx>();
                }
                return _instance;
            }
        }

        AudioSource _music;
        AudioSource _sfx;

        AudioClip _click;
        AudioClip _victory;
        AudioClip _defeat;
        AudioClip _upgrade;
        AudioClip _purchase;
        AudioClip _defend;
        AudioClip _attack;
        AudioClip _dodge;
        AudioClip _error;

        string[] _musicTracks = new string[0];
        int _lastMusicIndex = -1;

        // Последняя известная позиция текущего трека. Браузер в WebGL может
        // полностью остановить источник (а не поставить на паузу), поэтому
        // позицию храним сами и возобновляем с неё.
        float _lastMusicTime;
        // Музыка поставлена на паузу нами (а не доиграла до конца).
        bool _musicPaused;
        // Трек доиграл до конца — только тогда включаем следующий.
        bool _trackEnded;
        float _nextResumeAttempt;

        bool _started;
        bool _userInteracted;
        bool _focusSuspended;
        bool _appSuspended;
        bool _adSuspended;
        bool _sdkSuspended;

        void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);

            _music = gameObject.AddComponent<AudioSource>();
            _music.playOnAwake = false;
            _music.loop = false;
            _music.spatialBlend = 0f;
            _music.volume = MusicVolume;

            _sfx = gameObject.AddComponent<AudioSource>();
            _sfx.playOnAwake = false;
            _sfx.spatialBlend = 0f;
            _sfx.volume = SfxVolume;
            ApplyMute();

            _click = BuildClickClip();
            _victory = LoadSfx("DM-CGS-18");
            _defeat = LoadSfx("DM-CGS-31");
            _upgrade = LoadSfx("DM-CGS-21");
            _purchase = LoadSfx("DM-CGS-26");
            _defend = LoadSfx("DM-CGS-07");
            _attack = LoadSfx("DM-CGS-20");
            _dodge = LoadSfx("DM-CGS-16");
            _error = LoadSfx("DM-CGS-31");

            LoadMusicManifest();

            // Плагин ставит игру на паузу на время рекламы и сам гасит звук
            // через AudioListener.pause. Событие позволяет узнать об этом сразу.
            YG2.onPauseGame += OnSdkPause;
        }

        void Start()
        {
            _started = true;
            StartMusic();
        }

        void Update()
        {
            if (_music == null) return;

            // Пауза/возобновление считаются по фактическому состоянию каждый кадр:
            // событий фокуса может не быть (браузер сам останавливает звук), а
            // AudioListener.pause меняет плагин рекламы.
            bool suspended = IsMusicSuspended;
            if (suspended != _musicPaused)
            {
                if (suspended) SuspendMusic();
                else RestoreMusic();
            }

            if (!_started || _musicPaused) return;

            if (_music.clip == null)
            {
                StartMusic();
                return;
            }

            if (_music.isPlaying)
            {
                // Пока источник играет, запоминаем позицию и заранее отмечаем
                // естественное окончание: это единственный случай, когда можно
                // включить другой трек.
                _lastMusicTime = _music.time;
                _trackEnded = _music.clip.length > 0f &&
                              _music.time >= _music.clip.length - TrackEndTolerance;
                return;
            }

            // Трек доиграл до конца — включаем следующий.
            if (_trackEnded)
            {
                _trackEnded = false;
                PlayNextMusic();
                return;
            }

            // Источник остановился не сам (реклама, потеря фокуса, блокировка
            // автозапуска) — продолжаем тот же трек с того же места.
            if (Time.unscaledTime < _nextResumeAttempt) return;
            ResumeMusic(_lastMusicTime);
        }

        void OnDestroy()
        {
            YG2.onPauseGame -= OnSdkPause;
            if (_instance == this) _instance = null;
        }

        // --- Публичное API ---

        /// <summary>Включён ли звук игры (музыка и эффекты). Настройка сохраняется в PlayerPrefs.</summary>
        public static bool IsSoundEnabled
        {
            get
            {
                if (!_soundEnabled.HasValue)
                    _soundEnabled = PlayerPrefs.GetInt(SoundPrefKey, 1) != 0;
                return _soundEnabled.Value;
            }
        }

        public static void SetSoundEnabled(bool enabled)
        {
            _soundEnabled = enabled;
            PlayerPrefs.SetInt(SoundPrefKey, enabled ? 1 : 0);
            PlayerPrefs.Save();
            if (_instance != null) _instance.ApplyMute();
        }

        public static void ToggleSound()
        {
            SetSoundEnabled(!IsSoundEnabled);
        }

        void ApplyMute()
        {
            bool muted = !IsSoundEnabled;
            if (_music != null) _music.mute = muted;
            if (_sfx != null) _sfx.mute = muted;
        }

        /// <summary>Первый жест пользователя: снимает блокировку автозапуска звука в браузере.</summary>
        public static void UnlockMusic()
        {
            var sfx = Instance;
            sfx._userInteracted = true;
            sfx.StartMusicIfPossible();
        }

        public static void PlayClick()
        {
            var sfx = Instance;
            sfx._userInteracted = true;
            sfx.Play(sfx._click, ClickVolume);
            sfx.StartMusicIfPossible();
        }

        public static void PlayVictory() { var s = Instance; s.Play(s._victory, SfxVolume); }
        public static void PlayDefeat() { var s = Instance; s.Play(s._defeat, SfxVolume); }
        public static void PlayUpgrade() { var s = Instance; s.Play(s._upgrade, SfxVolume); }
        public static void PlayPurchase() { var s = Instance; s.Play(s._purchase, SfxVolume); }
        public static void PlayDefend() { var s = Instance; s.Play(s._defend, SfxVolume); }
        public static void PlayAttack() { var s = Instance; s.Play(s._attack, SfxVolume); }
        public static void PlayDodge() { var s = Instance; s.Play(s._dodge, SfxVolume); }
        public static void PlayError() { var s = Instance; s.Play(s._error, SfxVolume); }

        // --- Проигрывание ---

        void Play(AudioClip clip, float volume)
        {
            if (clip == null || _sfx == null) return;
            _sfx.PlayOneShot(clip, volume);
        }

        void StartMusicIfPossible()
        {
            StartMusic();
        }

        public void StartMusic()
        {
            // В WebGL браузер не даёт запускать звук до первого действия пользователя.
            if (Application.platform == RuntimePlatform.WebGLPlayer && !_userInteracted) return;
            if (IsMusicSuspended) return;
            if (_music == null || _musicTracks.Length == 0) return;
            if (_music.isPlaying) return;

            // Уже звучавший трек возобновляем с того же места, а не меняем на другой.
            if (_music.clip != null)
            {
                ResumeMusic(_lastMusicTime);
                return;
            }

            PlayNextMusic();
        }

        void PlayNextMusic()
        {
            if (_music == null || _musicTracks.Length == 0) return;

            int index = PickNextMusicIndex();
            var clip = LoadMusicClip(index);

            // Если какой-то трек не импортировался — пробуем остальные.
            if (clip == null)
            {
                for (int i = 0; i < _musicTracks.Length; i++)
                {
                    if (i == index) continue;
                    clip = LoadMusicClip(i);
                    if (clip != null)
                    {
                        index = i;
                        break;
                    }
                }
            }
            if (clip == null) return;

            var previous = _music.clip;
            _music.clip = clip;
            _music.volume = MusicVolume;
            _music.Play();
            _lastMusicIndex = index;
            _lastMusicTime = 0f;
            _trackEnded = false;
            // В WebGL isPlaying может стать true не в тот же кадр. Без паузы
            // Update успел бы «возобновить» трек и сбить его начало.
            _nextResumeAttempt = Time.unscaledTime + ResumeRetrySeconds;

            if (previous != null && previous != clip) Resources.UnloadAsset(previous);
        }

        /// <summary>
        /// Продолжает текущий трек с указанной позиции. Если трек уже доиграл,
        /// он начнётся заново — главное, что музыка не меняется на другую.
        /// </summary>
        void ResumeMusic(float time)
        {
            if (_music == null || _music.isPlaying) return;

            if (_music.clip == null)
            {
                if (_lastMusicIndex < 0)
                {
                    PlayNextMusic();
                    return;
                }
                _music.clip = LoadMusicClip(_lastMusicIndex);
            }
            if (_music.clip == null)
            {
                PlayNextMusic();
                return;
            }

            float maxTime = Mathf.Max(0f, _music.clip.length - 0.05f);
            if (time < 0f || time >= maxTime) time = 0f;

            _music.time = Mathf.Clamp(time, 0f, maxTime);
            _music.UnPause();
            if (!_music.isPlaying) _music.Play();

            _lastMusicTime = time;
            _nextResumeAttempt = Time.unscaledTime + ResumeRetrySeconds;
        }

        int PickNextMusicIndex()
        {
            if (_musicTracks.Length <= 1) return 0;

            int index;
            do
            {
                index = UnityEngine.Random.Range(0, _musicTracks.Length);
            }
            while (index == _lastMusicIndex);

            return index;
        }

        AudioClip LoadMusicClip(int index)
        {
            if (index < 0 || index >= _musicTracks.Length) return null;

            string name = _musicTracks[index];
            var clip = Resources.Load<AudioClip>(MusicFolder + name);
            if (clip == null)
            {
                Debug.LogWarning("[Sfx] Не найден музыкальный трек: " + MusicFolder + name);
            }
            return clip;
        }

        void LoadMusicManifest()
        {
            var manifest = Resources.Load<TextAsset>(MusicManifest);
            if (manifest == null)
            {
                Debug.LogWarning("[Sfx] Не найден список музыки: " + MusicManifest);
                return;
            }

            var tracks = new List<string>();
            string[] lines = manifest.text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim().TrimStart('\uFEFF');
                if (line.Length == 0 || line[0] == '#') continue;
                tracks.Add(line);
            }

            _musicTracks = tracks.ToArray();
        }

        // --- Пауза музыки при рекламе, сворачивании и потере фокуса ---

        /// <summary>
        /// Музыка должна стоять на паузе: реклама, пауза SDK, свёрнутое окно,
        /// потеря фокуса или глобальная пауза звука (AudioListener.pause).
        /// </summary>
        bool IsMusicSuspended
        {
            get
            {
                return _adSuspended || _sdkSuspended || _appSuspended || _focusSuspended ||
                       AudioListener.pause;
            }
        }

        void OnApplicationFocus(bool hasFocus)
        {
            _focusSuspended = !hasFocus;
        }

        void OnApplicationPause(bool paused)
        {
            _appSuspended = paused;
        }

        /// <summary>Плагин поставил игру на паузу (реклама) или снял её.</summary>
        void OnSdkPause(bool paused)
        {
            _sdkSuspended = paused;
        }

        /// <summary>Пауза музыки на время рекламы (независимо от фокуса окна).</summary>
        public static void SetAdPaused(bool paused)
        {
            var sfx = Instance;
            sfx._adSuspended = paused;
        }

        void SuspendMusic()
        {
            if (_music == null) return;

            _musicPaused = true;

            if (_music.isPlaying)
            {
                _lastMusicTime = _music.time;
                _music.Pause();
            }
        }

        void RestoreMusic()
        {
            if (_music == null) return;

            _musicPaused = false;

            if (_music.isPlaying || _music.clip == null) return;
            ResumeMusic(_lastMusicTime);
        }

        // --- Клип нажатия из сырого WAV ---

        static AudioClip BuildClickClip()
        {
            var asset = Resources.Load<TextAsset>(ClickResource);
            if (asset == null)
            {
                Debug.LogWarning("[Sfx] Не найден " + ClickResource + ".bytes — клик будет без звука.");
                return null;
            }

            AudioClip clip;
            string error;
            if (!TryBuildClipFromWav(asset.bytes, "Click", out clip, out error))
            {
                Debug.LogWarning("[Sfx] Не удалось собрать клик из WAV: " + error);
                return null;
            }

            return clip;
        }

        static AudioClip LoadSfx(string name)
        {
            var clip = Resources.Load<AudioClip>(SfxFolder + name);
            if (clip == null) Debug.LogWarning("[Sfx] Не найден звук: " + SfxFolder + name);
            return clip;
        }

        /// <summary>Разбирает WAV (PCM/float) и собирает AudioClip без аудио-импорта Unity.</summary>
        static bool TryBuildClipFromWav(byte[] bytes, string name, out AudioClip clip, out string error)
        {
            clip = null;
            error = null;

            if (bytes == null || bytes.Length < 44)
            {
                error = "файл слишком короткий";
                return false;
            }
            if (ReadAscii(bytes, 0, 4) != "RIFF" || ReadAscii(bytes, 8, 4) != "WAVE")
            {
                error = "это не WAV (нет RIFF/WAVE)";
                return false;
            }

            int format = 1;
            int channels = 0;
            int sampleRate = 0;
            int bitsPerSample = 0;
            int dataOffset = -1;
            int dataLength = 0;

            int pos = 12;
            while (pos + 8 <= bytes.Length)
            {
                string chunkId = ReadAscii(bytes, pos, 4);
                int chunkSize = BitConverter.ToInt32(bytes, pos + 4);
                int payload = pos + 8;

                if (chunkSize < 0) break;

                if (chunkId == "fmt " && payload + 16 <= bytes.Length)
                {
                    format = BitConverter.ToUInt16(bytes, payload);
                    channels = BitConverter.ToUInt16(bytes, payload + 2);
                    sampleRate = BitConverter.ToInt32(bytes, payload + 4);
                    bitsPerSample = BitConverter.ToUInt16(bytes, payload + 14);

                    // WAVE_FORMAT_EXTENSIBLE: реальный формат лежит в SubFormat.
                    if (format == 0xFFFE && payload + 26 <= bytes.Length)
                    {
                        format = BitConverter.ToUInt16(bytes, payload + 24);
                    }
                }
                else if (chunkId == "data")
                {
                    dataOffset = payload;
                    dataLength = Mathf.Min(chunkSize, bytes.Length - payload);
                    break;
                }

                pos = payload + chunkSize + (chunkSize & 1);
            }

            if (dataOffset < 0)
            {
                error = "не найден блок data";
                return false;
            }
            if (channels <= 0 || sampleRate <= 0)
            {
                error = "некорректный fmt-блок";
                return false;
            }

            int bytesPerSample = bitsPerSample / 8;
            if (bytesPerSample <= 0)
            {
                error = "неподдерживаемая разрядность: " + bitsPerSample;
                return false;
            }

            int frameCount = dataLength / (channels * bytesPerSample);
            if (frameCount <= 0)
            {
                error = "в WAV нет сэмплов";
                return false;
            }

            var samples = new float[frameCount * channels];
            int p = dataOffset;
            for (int i = 0; i < samples.Length; i++)
            {
                samples[i] = ReadSample(bytes, p, bitsPerSample, format);
                p += bytesPerSample;
            }

            clip = AudioClip.Create(name, frameCount, channels, sampleRate, false);
            clip.SetData(samples, 0);
            return true;
        }

        static float ReadSample(byte[] bytes, int offset, int bits, int format)
        {
            switch (bits)
            {
                case 8:
                    return (bytes[offset] - 128) / 128f;

                case 16:
                    return (short)(bytes[offset] | (bytes[offset + 1] << 8)) / 32768f;

                case 24:
                {
                    int value = bytes[offset] | (bytes[offset + 1] << 8) | (bytes[offset + 2] << 16);
                    if ((value & 0x800000) != 0) value |= unchecked((int)0xFF000000);
                    return value / 8388608f;
                }

                case 32:
                    if (format == 3) return BitConverter.ToSingle(bytes, offset);
                    return BitConverter.ToInt32(bytes, offset) / 2147483648f;

                default:
                    return 0f;
            }
        }

        static string ReadAscii(byte[] bytes, int offset, int count)
        {
            if (offset < 0 || count <= 0 || offset + count > bytes.Length) return "";
            var chars = new char[count];
            for (int i = 0; i < count; i++) chars[i] = (char)bytes[offset + i];
            return new string(chars);
        }
    }
}
