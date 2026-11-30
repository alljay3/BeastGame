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
        Text _contractText;

        protected override void Build()
        {
            BuildImageBackground(GameArt.Arena, 0.55f, new Color(0.20f, 0.03f, 0.04f, 0.58f));
            BuildHeader(Loc.T("underground.title"));

            UiKit.Img(Root, "SubBg", 48f, 112f, 1320f, 38f, new Color(0f, 0f, 0f, 0.38f));
            UiKit.Label(Root, "Sub", Loc.T("underground.sub"),
                60f, 116f, 1600f, 34f, 21, UiTheme.Text, TextAnchor.MiddleLeft);

            string[] names =
            {
                Loc.T("underground.diff_easy"),
                Loc.T("underground.diff_normal"),
                Loc.T("underground.diff_hard")
            };
            string[] subs =
            {
                Loc.T("underground.diff_easy_sub"),
                Loc.T("underground.diff_normal_sub"),
                Loc.T("underground.diff_hard_sub")
            };
            Color[] colors = { UiTheme.Good, UiTheme.Accent, UiTheme.Bad };

            for (int i = 0; i < 3; i++)
            {
                float x = 80f + i * 600f;
                _cards[i] = BuildCard(i, names[i], subs[i], colors[i], x, 180f, 560f, 520f);
            }

            var info = UiKit.Img(Root, "Info", 80f, 740f, 1760f, 190f, UiTheme.Panel);
            UiKit.Label(info.transform, "Title", Loc.T("underground.rewards_title"), 28f, 14f, 600f, 32f, 22, UiTheme.Text,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.Label(info.transform, "Text",
                Loc.F("underground.rewards_text", GameConfig.XpRewardBase.ToString("0")),
                28f, 52f, 1700f, 96f, 20, UiTheme.Muted, TextAnchor.UpperLeft);

            _contractText = UiKit.Label(info.transform, "Contract", "", 28f, 148f, 1700f, 30f, 19,
                UiTheme.Accent, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.AllowShrink(_contractText, 14);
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

            card.Button = UiKit.Button(bg.transform, Loc.T("underground.go"), 90f, 420f, w - 180f, 68f, accent,
                delegate { Game.StartUnderground(card.Difficulty); }, 28);

            return card;
        }

        public override void Refresh()
        {
            base.Refresh();
            RefreshContractText();

            for (int i = 0; i < _cards.Length; i++)
            {
                var card = _cards[i];
                int count;
                int level;
                float multiplier;
                string name;
                Game.GetUndergroundSetup(card.Difficulty, out count, out level, out multiplier, out name);

                string animals = Loc.Plural(count, "underground.animal_one",
                    "underground.animal_few", "underground.animal_many");
                card.Composition.text = Loc.F("underground.composition", count, animals, level);
                card.Reward.text = Loc.F("underground.reward", multiplier.ToString("0.0"));

                bool canFight = Game.Profile.TeamAliveCount > 0;
                card.Button.SetInteractable(canFight);
                card.Hint.text = canFight ? "" : Loc.T("underground.need_team");
            }
        }

        void RefreshContractText()
        {
            if (_contractText == null) return;

            var profile = Game.Profile;
            int bonus = Mathf.RoundToInt(GameConfig.UndergroundContractBonus * 100f);

            if (profile.ArenaCleared < GameConfig.UndergroundContractFromLevel)
            {
                _contractText.color = UiTheme.Muted;
                _contractText.text = Loc.F("underground.contract_locked", bonus);
                return;
            }

            if (!profile.UndergroundContractActive)
            {
                _contractText.color = UiTheme.Muted;
                _contractText.text = Loc.T("underground.contract_closed");
                return;
            }

            if (profile.UndergroundContractReady)
            {
                _contractText.color = UiTheme.Good;
                _contractText.text = Loc.F("underground.contract_ready", bonus);
                return;
            }

            int wins = Mathf.Min(profile.UndergroundWinsSinceArenaClear,
                GameConfig.UndergroundContractBattles);
            _contractText.color = UiTheme.Accent;
            _contractText.text = Loc.F("underground.contract_active", wins,
                GameConfig.UndergroundContractBattles, bonus);
        }

    }
}
