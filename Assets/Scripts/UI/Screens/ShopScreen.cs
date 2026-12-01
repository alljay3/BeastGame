using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AnimalArena
{
    public class ShopScreen : ScreenBase
    {
        class ShopCard
        {
            public AnimalDefinition Def;
            public Image Background;
            public Text Price;
            public Text Stats;
            public bool Hovered;
            public UiInteractive Hit;
        }

        readonly List<ShopCard> _cards = new List<ShopCard>();
        Text _count;

        protected override void Build()
        {
            BuildBackground();
            BuildHeader(Loc.T("shop.title"));

            _count = UiKit.Label(Root, "Count", "", 60f, 112f, 900f, 32f, 20, UiTheme.Muted,
                TextAnchor.MiddleLeft);

            const float cardW = 420f;
            const float cardH = 190f;
            const float gapX = 20f;
            const float gapY = 16f;
            float startX = (W - (4f * cardW + 3f * gapX)) * 0.5f;
            float startY = 150f;

            var all = AnimalDatabase.Shop;
            for (int i = 0; i < all.Count; i++)
            {
                int col = i % 4;
                int row = i / 4;
                float x = startX + col * (cardW + gapX);
                float y = startY + row * (cardH + gapY);
                _cards.Add(BuildCard(all[i], x, y, cardW, cardH));
            }
        }

        ShopCard BuildCard(AnimalDefinition def, float x, float y, float w, float h)
        {
            var card = new ShopCard { Def = def };
            var bg = UiKit.Img(Root, "Shop_" + def.Id, x, y, w, h, UiTheme.Card);
            card.Background = bg;

            // Цветная полоса показывает статус: обычный → серебряный → золотой → алмазный.
            UiKit.Img(bg.transform, "Accent", 0f, 0f, w, 6f, TierInfo.Color(def.Tier), false);

            UiKit.Portrait(bg.transform, "Art", 16f, 56f, 80f, 80f, def.Id, def.Color);

            Color nameColor = def.IsUnique ? UiTheme.Unique : CategoryInfo.TextColor(def.Category);
            UiKit.Label(bg.transform, "Name", def.Name, 106f, 10f, w - 122f, 30f, 22, nameColor,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.Label(bg.transform, "Cat", def.CategoryLabel, 106f, 40f, w - 122f, 26f, 21,
                nameColor, TextAnchor.MiddleLeft);

            card.Stats = UiKit.Label(bg.transform, "Stats", "", 106f, 66f, w - 122f, 66f, 16, UiTheme.Muted,
                TextAnchor.UpperLeft);
            card.Stats.lineSpacing = 0.86f;

            card.Price = UiKit.Label(bg.transform, "Price", Loc.F("shop.price", def.Price), 16f, h - 44f, 200f, 30f, 22,
                UiTheme.Accent, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.Label(bg.transform, "Buy", Loc.T("shop.buy"), w - 146f, h - 44f, 130f, 30f, 18, UiTheme.Text,
                TextAnchor.MiddleRight, FontStyle.Bold);

            card.Hit = bg.gameObject.AddComponent<UiInteractive>();
            card.Hit.Click = delegate { Buy(card); };
            card.Hit.Enabled = delegate { return Game.Profile.Gold >= def.Price && Game.Profile.HasStorageSpace; };
            card.Hit.HoverEnter = delegate { card.Hovered = true; ApplyCardColor(card); };
            card.Hit.HoverExit = delegate { card.Hovered = false; ApplyCardColor(card); };
            Tutorial.Mark(card.Hit, "shop.animal." + def.Id);
            return card;
        }

        void Buy(ShopCard card)
        {
            if (Game.TryBuyAnimal(card.Def)) Refresh();
        }

        void ApplyCardColor(ShopCard card)
        {
            bool canBuy = Game.Profile.Gold >= card.Def.Price && Game.Profile.HasStorageSpace;
            Color baseColor = canBuy ? UiTheme.Card : Color.Lerp(UiTheme.Card, UiTheme.Bg, 0.55f);
            card.Background.color = canBuy && card.Hovered
                ? Color.Lerp(baseColor, UiTheme.Accent, 0.35f)
                : baseColor;
        }

        public override void Refresh()
        {
            base.Refresh();
            int level = Game.Profile.ShopAnimalLevel;

            if (_count != null)
            {
                _count.text = Loc.F("shop.count", Game.Profile.StorageCount, level);
            }

            float growth = Mathf.Pow(GameConfig.StatGrowthPerLevel, level - 1);

            for (int i = 0; i < _cards.Count; i++)
            {
                var card = _cards[i];
                ApplyCardColor(card);
                card.Price.color = Game.Profile.Gold >= card.Def.Price
                    ? TierInfo.Color(card.Def.Tier)
                    : UiTheme.Bad;

                var stats = card.Def.BaseStats.Scaled(growth);
                card.Stats.text =
                    "<color=" + UiTheme.StatHealthHex + ">" + Loc.T("shop.stat_health") + " " +
                    Mathf.RoundToInt(stats.health) + "</color>" +
                    "   <color=" + UiTheme.StatStrengthHex + ">" + Loc.T("shop.stat_strength") + " " +
                    Mathf.RoundToInt(stats.strength) + "</color>" +
                    "   <color=" + UiTheme.StatAgilityHex + ">" + Loc.T("shop.stat_agility") + " " +
                    Mathf.RoundToInt(stats.agility) + "</color>\n" +
                    "<color=" + UiTheme.StatStaminaHex + ">" + Loc.T("shop.stat_stamina") + " " +
                    Mathf.RoundToInt(stats.stamina) + "</color>" +
                    "   <color=" + UiTheme.StatAggressionHex + ">" + Loc.T("shop.stat_aggression") + " " +
                    Mathf.RoundToInt(stats.aggression) + "</color>";
            }
        }
    }
}
