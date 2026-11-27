using UnityEngine;
using UnityEngine.UI;

namespace AnimalArena
{
    public class CityScreen : ScreenBase
    {
        Text _progress;

        protected override void Build()
        {
            BuildBackground();

            UiKit.Img(Root, "Sky", 0f, 0f, W, 380f, UiTheme.Hex("#182131"), false);
            UiKit.Img(Root, "Ground", 0f, 900f, W, 180f, UiTheme.Hex("#121820"), false);
            UiKit.Img(Root, "HeaderLine", 0f, 102f, W, 3f, UiTheme.Accent, false);
            UiKit.Label(Root, "Title", "ANIMAL ARENA", 48f, 22f, 900f, 64f, 40, UiTheme.Text,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            GoldLabel = UiKit.Label(Root, "Gold", "ЗОЛОТО: 0", 1180f, 24f, 380f, 56f, 30,
                UiTheme.Accent, TextAnchor.MiddleRight, FontStyle.Bold);

            _progress = UiKit.Label(Root, "Progress", "", 48f, 108f, 1200f, 34f, 20, UiTheme.Muted,
                TextAnchor.MiddleLeft);

            Building(120f, 200f, 800f, 320f, "МАГАЗИН ЖИВОТНЫХ",
                "20 животных. Все покупаются 1 уровня.\nЦена зависит от базовых статов.",
                UiTheme.Hex("#2E7D5B"), Game.ShowShop);

            Building(1000f, 200f, 800f, 320f, "АРЕНА",
                "10 уровней, серии боёв.\nHP сохраняется между боями серии.",
                UiTheme.Hex("#8E5A2B"), Game.ShowArena);

            Building(120f, 560f, 800f, 320f, "ФЕРМА",
                "Инвентарь на 10 животных и 5 боевых слотов.\nПеретаскивай карточки, качай ветеринара.",
                UiTheme.Hex("#2E5E8E"), Game.ShowFarm);

            Building(1000f, 560f, 800f, 320f, "ПОДПОЛЬНЫЕ БОИ",
                "Один бой. Три сложности.\nБыстрый способ добыть опыт и золото.",
                UiTheme.Hex("#7A3E8E"), Game.ShowUnderground);

            UiKit.Label(Root, "Footer",
                "Прототип на грейбоксах · бой полностью автоматический · животные ставятся в команду перетаскиванием",
                48f, 992f, 1400f, 40f, 20, UiTheme.Muted, TextAnchor.MiddleLeft);

            Game.MakeButton(Root, "ДЕМО-КОМАНДА", 1520f, 976f, 340f, 54f, UiTheme.PanelAlt,
                Game.DebugSetupDemoTeam, 20);
        }

        void Building(float x, float y, float w, float h, string title, string description, Color accent,
                      System.Action onClick)
        {
            var bg = UiKit.Img(Root, "Building_" + title, x, y, w, h, UiTheme.Panel);
            UiKit.Img(bg.transform, "Accent", 0f, 0f, 12f, h, accent, false);
            UiKit.Img(bg.transform, "Roof", 0f, 0f, w, 54f, UiTheme.Alpha(accent, 0.25f), false);

            UiKit.Label(bg.transform, "Title", title, 40f, 14f, w - 80f, 46f, 30, UiTheme.Text,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.Label(bg.transform, "Desc", description, 40f, 80f, w - 80f, 140f, 22, UiTheme.Muted,
                TextAnchor.UpperLeft);
            UiKit.Label(bg.transform, "Open", "ОТКРЫТЬ  →", 40f, h - 68f, 300f, 40f, 24, accent,
                TextAnchor.MiddleLeft, FontStyle.Bold);

            var hit = bg.gameObject.AddComponent<UiInteractive>();
            hit.Click = onClick;
        }

        public override void OnShow()
        {
            base.OnShow();
            _progress.text = "Арена: " + Game.Profile.ArenaCleared + "/" + ArenaDatabase.Levels.Count +
                             "   ·   команда: " +
                             Game.Profile.TeamCount + "/5   ·   животных: " + Game.Profile.OwnedCount + "/15";
        }
    }
}
