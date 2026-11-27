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
        Text _progress;

        protected override void Build()
        {
            int total = ArenaDatabase.Levels.Count;
            BuildBackground();
            BuildHeader("АРЕНА · " + total + " УРОВНЕЙ");

            _progress = UiKit.Label(Root, "Progress", "", 60f, 110f, 1400f, 32f, 21, UiTheme.Muted,
                TextAnchor.MiddleLeft);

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
                "• Уровень — это серия боёв. Внутри серии HP животных сохраняется.\n" +
                "• Ветеринарная станция на Ферме лечит после каждого боя серии (10% макс. HP за уровень).\n" +
                "• После победы в серии команда полностью исцеляется, открывается следующий уровень.\n" +
                "• Пройденные уровни можно перепроходить для опыта и золота; награда как за первый проход.\n" +
                "• Поражение в серии: команда исцеляется, серия сбрасывается — прокачай команду в Подполье.\n" +
                "• На уровнях 5, 10 и 15 в составе врага есть уникальные животные. За первое прохождение\n" +
                "  этих уровней уникальные достаются тебе (5 — Тень-Кот, 10 — Черепаха и Мамонт, 15 — Кракен).\n" +
                "• Уровень врагов подтягивается к средней команде (не выше таблицы) — гринд не обнуляет сложность.",
                28f, 58f, 1716f, 190f, 19, UiTheme.Muted, TextAnchor.UpperLeft);
        }

        LevelCard BuildCard(ArenaLevel level, float x, float y, float w, float h)
        {
            var card = new LevelCard { Index = level.Index };
            var bg = UiKit.Img(Root, "Arena_" + level.Index, x, y, w, h, UiTheme.Card);
            card.Background = bg;

            UiKit.Label(bg.transform, "Num", "УРОВЕНЬ " + (level.Index + 1), 18f, 10f, w - 36f, 30f, 23,
                UiTheme.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
            if (BattleMath.IsUniqueArenaLevel(level.Index))
            {
                UiKit.Label(bg.transform, "Unique", "★ УНИКАЛЬНЫЙ", w - 154f, 12f, 136f, 24f, 13,
                    UiTheme.Unique, TextAnchor.MiddleRight, FontStyle.Bold);
            }
            card.Summary = UiKit.Label(bg.transform, "Summary", level.Summary, 18f, 44f, w - 36f, 72f, 16,
                UiTheme.Muted, TextAnchor.UpperLeft);
            card.Status = UiKit.Label(bg.transform, "Status", "", 18f, h - 46f, w - 36f, 32f, 19,
                UiTheme.Accent, TextAnchor.MiddleLeft, FontStyle.Bold);

            card.Hit = bg.gameObject.AddComponent<UiInteractive>();
            card.Hit.Click = delegate { Game.StartArenaLevel(card.Index); };
            return card;
        }

        public override void Refresh()
        {
            base.Refresh();

            int total = ArenaDatabase.Levels.Count;
            _progress.text = "Пройдено уровней: " + Game.Profile.ArenaCleared + "/" + total +
                             "   ·   в команде: " + Game.Profile.TeamAliveCount + "/" + Game.Profile.TeamCount +
                             " боеспособных";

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
                    card.Status.color = UiTheme.Muted;
                    card.Background.color = Color.Lerp(UiTheme.Card, UiTheme.Bg, 0.55f);
                }

                card.Hit.Enabled = delegate { return unlocked && Game.Profile.TeamAliveCount > 0; };
            }
        }
    }
}
