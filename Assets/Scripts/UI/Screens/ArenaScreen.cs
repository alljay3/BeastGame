using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AnimalArena
{
    public class ArenaScreen : ScreenBase
    {
        class LevelCard
        {
            public int Index;
            public Image Background;
            public Text Status;
            public Text Summary;
            public UiInteractive Hit;
        }

        readonly List<LevelCard> _cards = new List<LevelCard>();
        Text _contractText;

        protected override void Build()
        {
            int total = ArenaDatabase.Levels.Count;
            BuildImageBackground(GameArt.Arena, 0.62f);
            BuildHeader(Loc.F("arena.title", total));

            const float cardW = 340f;
            const float cardH = 180f;
            const float gapX = 18f;
            const float gapY = 16f;
            float startX = (W - (5f * cardW + 4f * gapX)) * 0.5f;
            const float startY = 146f;

            var levels = ArenaDatabase.Levels;
            for (int i = 0; i < levels.Count; i++)
            {
                int col = i % 5;
                int row = i / 5;
                _cards.Add(BuildCard(levels[i], startX + col * (cardW + gapX),
                    startY + row * (cardH + gapY), cardW, cardH));
            }

            var info = UiKit.Img(Root, "Info", 74f, 742f, 1772f, 258f, UiTheme.Panel);
            UiKit.Label(info.transform, "Title", Loc.T("arena.how"), 28f, 16f, 800f, 32f, 23,
                UiTheme.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.Label(info.transform, "Tip", Loc.T("arena.tips"),
                28f, 58f, 1716f, 148f, 19, UiTheme.Muted, TextAnchor.UpperLeft);

            _contractText = UiKit.Label(info.transform, "Contract", "", 28f, 214f, 1716f, 32f, 19,
                UiTheme.Accent, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.AllowShrink(_contractText, 14);
        }

        LevelCard BuildCard(ArenaLevel level, float x, float y, float w, float h)
        {
            var card = new LevelCard { Index = level.Index };
            var bg = UiKit.Img(Root, "Arena_" + level.Index, x, y, w, h, UiTheme.Card);
            card.Background = bg;

            var num = UiKit.Label(bg.transform, "Num", Loc.F("arena.level", level.Index + 1), 18f, 8f, 150f, 30f, 23,
                UiTheme.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.AllowShrink(num, 17);
            if (BattleMath.IsUniqueArenaLevel(level.Index))
            {
                var unique = UiKit.Label(bg.transform, "Unique", Loc.T("arena.unique"), 168f, 8f, w - 186f, 30f, 20,
                    UiTheme.Unique, TextAnchor.MiddleRight, FontStyle.Bold);
                UiKit.AllowShrink(unique, 14);
            }
            card.Summary = UiKit.Label(bg.transform, "Summary", level.Summary, 18f, 42f, w - 36f, 84f, 24,
                UiTheme.Muted, TextAnchor.UpperLeft);
            UiKit.AllowShrink(card.Summary, 16);
            card.Status = UiKit.Label(bg.transform, "Status", "", 18f, h - 46f, w - 36f, 32f, 19,
                UiTheme.Accent, TextAnchor.MiddleLeft, FontStyle.Bold);

            card.Hit = bg.gameObject.AddComponent<UiInteractive>();
            card.Hit.Click = delegate { Game.StartArenaLevel(card.Index); };
            Tutorial.Mark(card.Hit, "arena.level." + card.Index);
            return card;
        }

        public override void Refresh()
        {
            base.Refresh();
            RefreshContractText();

            for (int i = 0; i < _cards.Count; i++)
            {
                var card = _cards[i];
                bool cleared = card.Index < Game.Profile.ArenaCleared;
                bool available = card.Index == Game.Profile.ArenaCleared;
                // Пройденные уровни больше не кликабельны: повторное прохождение запрещено.
                bool unlocked = available;

                if (cleared)
                {
                    card.Status.text = Loc.T("arena.status_cleared");
                    card.Status.color = UiTheme.Good;
                    card.Background.color = UiTheme.PanelAlt;
                }
                else if (available)
                {
                    card.Status.text = Loc.T("arena.status_available");
                    card.Status.color = UiTheme.Accent;
                    card.Background.color = UiTheme.Card;
                }
                else
                {
                    card.Status.text = Loc.T("arena.status_locked");
                    card.Status.color = UiTheme.Bad;
                    card.Background.color = Color.Lerp(UiTheme.Card, UiTheme.Bg, 0.55f);
                }

                float enemyPower = ArenaDatabase.Levels[card.Index].EnemyStatMultiplier;
                if (enemyPower > 1.01f)
                {
                    card.Status.text += Loc.F("arena.enemy_bonus",
                        Mathf.RoundToInt((enemyPower - 1f) * 100f));
                }

                card.Hit.Enabled = delegate { return unlocked; };
            }
        }

        void RefreshContractText()
        {
            if (_contractText == null) return;

            var profile = Game.Profile;
            if (profile.ArenaCleared < GameConfig.UndergroundContractFromLevel)
            {
                _contractText.color = UiTheme.Muted;
                _contractText.text = Loc.F("arena.contract_locked",
                    Mathf.RoundToInt(GameConfig.UndergroundContractBonus * 100f));
                return;
            }

            if (profile.ArenaCleared >= ArenaDatabase.Levels.Count)
            {
                _contractText.color = UiTheme.Good;
                _contractText.text = Loc.T("arena.cleared_all");
                return;
            }

            if (!profile.UndergroundContractActive)
            {
                _contractText.color = UiTheme.Muted;
                _contractText.text = Loc.T("arena.contract_closed");
                return;
            }

            int wins = Mathf.Min(profile.UndergroundWinsSinceArenaClear,
                GameConfig.UndergroundContractBattles);
            if (profile.UndergroundContractReady)
            {
                _contractText.color = UiTheme.Good;
                _contractText.text = Loc.F("arena.contract_ready",
                    Mathf.RoundToInt(GameConfig.UndergroundContractBonus * 100f));
            }
            else
            {
                _contractText.color = UiTheme.Accent;
                _contractText.text = Loc.F("arena.contract_active", wins,
                    GameConfig.UndergroundContractBattles,
                    Mathf.RoundToInt(GameConfig.UndergroundContractBonus * 100f));
            }
        }
    }
}
