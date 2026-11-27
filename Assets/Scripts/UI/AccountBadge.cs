using UnityEngine;
using UnityEngine.UI;
using YG;

namespace AnimalArena
{
    /// <summary>
    /// Кнопка аккаунта в левом верхнем углу города.
    /// Показывает, куда сохраняется прогресс, и открывает диалог входа в аккаунт платформы.
    /// </summary>
    public class AccountBadge : MonoBehaviour
    {
        Image _bg;
        Text _label;
        Color _baseColor;
        float _nextRefresh;

        public void Init(Image bg, Text label)
        {
            _bg = bg;
            _label = label;
            _baseColor = bg != null ? bg.color : UiTheme.PanelAlt;
            Refresh();
        }

        void Update()
        {
            if (Time.unscaledTime < _nextRefresh) return;
            _nextRefresh = Time.unscaledTime + 0.5f;
            Refresh();
        }

        void Refresh()
        {
            if (_label == null) return;

            if (!YG2.isSDKEnabled)
            {
                _label.text = "ПОДКЛЮЧЕНИЕ...";
                _label.color = UiTheme.Muted;
                return;
            }

            if (SaveManager.IsAuthorized)
            {
                _label.text = "ОБЛАКО · " + Shorten(SaveManager.AccountName);
                _label.color = UiTheme.Accent;
            }
            else
            {
                _label.text = "ВОЙТИ · ЛОКАЛЬНО";
                _label.color = UiTheme.Text;
            }
        }

        public void Click()
        {
            if (!YG2.isSDKEnabled)
            {
                if (GameRoot.Instance != null)
                    GameRoot.Instance.Toast("Подключение к платформе ещё идёт...");
                return;
            }

            if (SaveManager.IsAuthorized)
            {
                SaveManager.SaveNow();
                if (GameRoot.Instance != null)
                    GameRoot.Instance.Toast("Прогресс сохранён в облаке.");
                return;
            }

            SaveManager.NotifyAuthDialogOpened();
            YG2.OpenAuthDialog();

            if (GameRoot.Instance != null)
                GameRoot.Instance.Toast("Войдите в аккаунт, чтобы включить облачные сохранения.");
        }

        public void SetHovered(bool hovered)
        {
            if (_bg != null)
                _bg.color = hovered ? Color.Lerp(_baseColor, UiTheme.Accent, 0.35f) : _baseColor;
        }

        static string Shorten(string text)
        {
            if (string.IsNullOrEmpty(text)) return "АККАУНТ";
            return text.Length <= 16 ? text : text.Substring(0, 15) + "…";
        }
    }
}
