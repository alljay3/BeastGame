using UnityEngine;
using UnityEngine.UI;

namespace AnimalArena
{
    /// <summary>Базовый экран: строит свой UI кодом и обновляет данные при показе.</summary>
    public abstract class ScreenBase
    {
        public const float W = 1920f;
        public const float H = 1080f;

        public GameRoot Game;
        public RectTransform Root;
        protected Text GoldLabel;

        public void Create(GameRoot game, string name)
        {
            Game = game;
            Root = UiKit.Rect(game.ScreenLayer, name, 0f, 0f, W, H);
            Build();
            Root.gameObject.SetActive(false);
        }

        protected abstract void Build();

        public virtual void OnShow() { }

        public virtual void Refresh()
        {
            RefreshGold();
        }

        public void Show()
        {
            Root.gameObject.SetActive(true);
            OnShow();
            Refresh();
        }

        public void Hide()
        {
            Root.gameObject.SetActive(false);
        }

        protected void BuildBackground()
        {
            UiKit.Img(Root, "Background", 0f, 0f, W, H, UiTheme.Bg, false);
        }

        /// <summary>Фон-локация: спрайт на весь экран + затемнение для читаемости UI.</summary>
        protected void BuildImageBackground(Sprite sprite, float scrim = 0.45f, Color? scrimColor = null)
        {
            if (sprite != null) UiKit.ImgSprite(Root, "ArtBackground", 0f, 0f, W, H, sprite, false);
            else UiKit.Img(Root, "Background", 0f, 0f, W, H, UiTheme.Bg, false);

            UiKit.Img(Root, "Scrim", 0f, 0f, W, H, scrimColor ?? new Color(0f, 0f, 0f, scrim), false);
        }

        protected void RefreshGold()
        {
            if (GoldLabel != null) GoldLabel.text = Game.Profile.Gold.ToString();
        }

        /// <summary>Прозрачная шапка экрана: заголовок, золото (иконка + сумма) и кнопка «Назад».</summary>
        protected void BuildHeader(string title)
        {
            var titleLabel = UiKit.Label(Root, "HeaderTitle", title, 48f, 18f, 1100f, 64f, 36, UiTheme.Text,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.AddShadow(titleLabel);

            GoldLabel = UiKit.GoldCounter(Root, "Gold", 1580f, 24f, 44f, 30);
            var back = Game.MakeButton(Root, Loc.T("common.back"), 1600f, 24f, 240f, 56f, UiTheme.PanelAlt, Game.ShowCity);
            Tutorial.Mark(back.Hit, "screen.back");
        }
    }
}
