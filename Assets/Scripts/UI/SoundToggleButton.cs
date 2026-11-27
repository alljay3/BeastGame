using UnityEngine;
using UnityEngine.UI;

namespace AnimalArena
{
    /// <summary>Кнопка звука: переключает музыку и эффекты, сохраняет настройку между сессиями.</summary>
    public class SoundToggleButton : MonoBehaviour
    {
        Image _icon;
        Sprite _on;
        Sprite _off;

        public void Init(Image icon, Sprite on, Sprite off)
        {
            _icon = icon;
            _on = on;
            _off = off;
            Refresh();
        }

        public void Click()
        {
            Sfx.ToggleSound();
            Sfx.PlayClick();
            Refresh();
        }

        public void Refresh()
        {
            if (_icon == null) return;

            Sprite sprite = Sfx.IsSoundEnabled ? _on : _off;
            _icon.sprite = sprite;
            _icon.gameObject.SetActive(sprite != null);
        }
    }
}
