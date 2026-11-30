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

        protected override void Build()
        {
            int total = ArenaDatabase.Levels.Count;
            BuildImageBackground(GameArt.Arena, 0.62f);
            BuildHeader("АРЕНА · " + total + " УРОВНЕЙ");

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
            UiKit.Label(info.transform, "Title", "КАК РАБОТАЕТ АРЕНА", 28f, 16f, 800f, 32f, 23,
                UiTheme.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.Label(info.transform, "Tip",
                "• Уровень — это серия боёв. Внутри серии здоровье животных сохраняется.\n" +
                "• Ветеринарная станция на Ферме лечит между боями серии.\n" +
                "• Победа на 5, 10 и 15 уровнях открывает уникальное животное.",
                28f, 62f, 1716f, 180f, 19, UiTheme.Muted, TextAnchor.UpperLeft);
        }

        LevelCard BuildCard(ArenaLevel level, float x, float y, float w, float h)
        {
            var card = new LevelCard { Index = level.Index };
            var bg = UiKit.Img(Root, "Arena_" + level.Index, x, y, w, h, UiTheme.Card);
            card.Background = bg;

            var num = UiKit.Label(bg.transform, "Num", "УРОВЕНЬ " + (level.Index + 1), 18f, 8f, 150f, 30f, 23,
                UiTheme.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.AllowShrink(num, 17);
            if (BattleMath.IsUniqueArenaLevel(level.Index))
            {
                var unique = UiKit.Label(bg.transform, "Unique", "◆ УНИКАЛЬНЫЙ", 168f, 8f, w - 186f, 30f, 20,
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

            for (int i = 0; i < _cards.Count; i++)
            {
                var card = _cards[i];
                bool cleared = card.Index < Game.Profile.ArenaCleared;
                bool available = card.Index == Game.Profile.ArenaCleared;
                bool unlocked = card.Index <= Game.Profile.ArenaCleared;

                if (cleared)
                {
                    card.Status.text = "ПРОЙДЕН · ПОВТОР";
                    card.Status.color = UiTheme.Good;
                    card.Background.color = UiTheme.PanelAlt;
                }
                else if (available)
                {
                    card.Status.text = "ДОСТУПЕН";
                    card.Status.color = UiTheme.Accent;
                    card.Background.color = UiTheme.Card;
                }
                else
                {
                    card.Status.text = "ЗАКРЫТ";
                    card.Status.color = UiTheme.Bad;
                    card.Background.color = Color.Lerp(UiTheme.Card, UiTheme.Bg, 0.55f);
                }

                card.Hit.Enabled = delegate { return unlocked; };
            }
        }
    }
}
