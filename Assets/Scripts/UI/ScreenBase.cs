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

        protected void RefreshGold()
        {
            if (GoldLabel != null) GoldLabel.text = "ЗОЛОТО: " + Game.Profile.Gold;
        }

        /// <summary>Шапка экрана: заголовок, золото, кнопка «Назад».</summary>
        protected void BuildHeader(string title)
        {
            UiKit.Img(Root, "Header", 0f, 0f, W, 104f, UiTheme.Panel, false);
            UiKit.Img(Root, "HeaderLine", 0f, 102f, W, 3f, UiTheme.Accent, false);
            UiKit.Label(Root, "HeaderTitle", title, 48f, 18f, 1100f, 64f, 36, UiTheme.Text,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            GoldLabel = UiKit.Label(Root, "Gold", "ЗОЛОТО: 0", 1180f, 24f, 380f, 56f, 30,
                UiTheme.Accent, TextAnchor.MiddleRight, FontStyle.Bold);
            Game.MakeButton(Root, "НАЗАД", 1600f, 24f, 240f, 56f, UiTheme.PanelAlt, Game.ShowCity);
        }
    }
}
