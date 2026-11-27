using UnityEngine;
using UnityEngine.UI;

namespace AnimalArena
{
    public class UndergroundScreen : ScreenBase
    {
        class DiffCard
        {
            public int Difficulty;
            public Image Background;
            public Text Composition;
            public Text Reward;
            public Text Hint;
            public UiButtonView Button;
        }

        readonly DiffCard[] _cards = new DiffCard[3];

        protected override void Build()
        {
            BuildImageBackground(GameArt.Arena, 0.55f, new Color(0.20f, 0.03f, 0.04f, 0.58f));
            BuildHeader("ПОДПОЛЬНЫЕ БОИ");

            UiKit.Img(Root, "SubBg", 48f, 112f, 1320f, 38f, new Color(0f, 0f, 0f, 0.38f));
            UiKit.Label(Root, "Sub",
                "Один бой без серии. Противник собирается случайно из всех 20 животных.",
                60f, 116f, 1600f, 34f, 21, UiTheme.Text, TextAnchor.MiddleLeft);

            string[] names = { "ПРОСТОЙ", "СРЕДНИЙ", "СИЛЬНЫЙ" };
            string[] subs = { "противник слабее тебя", "равный бой", "противник сильнее" };
            Color[] colors = { UiTheme.Good, UiTheme.Accent, UiTheme.Bad };

            for (int i = 0; i < 3; i++)
            {
                float x = 80f + i * 600f;
                _cards[i] = BuildCard(i, names[i], subs[i], colors[i], x, 180f, 560f, 520f);
            }

            var info = UiKit.Img(Root, "Info", 80f, 740f, 1760f, 190f, UiTheme.Panel);
            UiKit.Label(info.transform, "Title", "НАГРАДЫ", 28f, 14f, 600f, 32f, 22, UiTheme.Text,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.Label(info.transform, "Text",
                "Опыт = 60 × сумма уровней противников × множитель сложности (0.8 / 1.0 / 1.3).\n" +
                "Золото = 50% полученного опыта. Опыт делится между всеми животными команды.\n" +
                "После победы срабатывает ветеринарная станция (если построена).",
                28f, 54f, 1700f, 120f, 20, UiTheme.Muted, TextAnchor.UpperLeft);
        }

        DiffCard BuildCard(int difficulty, string title, string subtitle, Color accent,
                           float x, float y, float w, float h)
        {
            var card = new DiffCard { Difficulty = difficulty };
            var bg = UiKit.Img(Root, "Diff_" + difficulty, x, y, w, h, UiTheme.Card);
            card.Background = bg;

            UiKit.Img(bg.transform, "Accent", 0f, 0f, w, 8f, accent, false);
            UiKit.Label(bg.transform, "Title", title, 30f, 26f, w - 60f, 46f, 32, accent,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Label(bg.transform, "Sub", subtitle, 30f, 74f, w - 60f, 30f, 20, UiTheme.Muted,
                TextAnchor.MiddleCenter);

            card.Composition = UiKit.Label(bg.transform, "Comp", "", 30f, 140f, w - 60f, 120f, 24,
                UiTheme.Text, TextAnchor.MiddleCenter);
            card.Reward = UiKit.Label(bg.transform, "Reward", "", 30f, 272f, w - 60f, 90f, 20,
                UiTheme.Muted, TextAnchor.UpperCenter);
            card.Hint = UiKit.Label(bg.transform, "Hint", "", 30f, 366f, w - 60f, 30f, 17,
                UiTheme.Muted, TextAnchor.MiddleCenter);

            card.Button = UiKit.Button(bg.transform, "В БОЙ", 90f, 420f, w - 180f, 68f, accent,
                delegate { Game.StartUnderground(card.Difficulty); }, 28);

            return card;
        }

        public override void Refresh()
        {
            base.Refresh();

            for (int i = 0; i < _cards.Length; i++)
            {
                var card = _cards[i];
                int count;
                int level;
                float multiplier;
                string name;
                Game.GetUndergroundSetup(card.Difficulty, out count, out level, out multiplier, out name);

                card.Composition.text = "Противник:\n" + count + " " + Plural(count, "животное", "животных", "животных") +
                                        "\nуровень " + level;
                card.Reward.text = "Награда: ×" + multiplier.ToString("0.0") + "\nк опыту и золоту";

                bool canFight = Game.Profile.TeamAliveCount > 0;
                card.Button.SetInteractable(canFight);
                card.Hint.text = canFight ? "" : "нужна боевая команда";
            }
        }

        static string Plural(int n, string one, string few, string many)
        {
            int mod10 = n % 10;
            int mod100 = n % 100;
            if (mod10 == 1 && mod100 != 11) return one;
            if (mod10 >= 2 && mod10 <= 4 && (mod100 < 12 || mod100 > 14)) return few;
            return many;
        }
    }
}
