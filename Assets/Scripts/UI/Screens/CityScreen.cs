using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AnimalArena
{
    /// <summary>Карта города: картинка деревни + кликабельные здания с жёлтым выделением.</summary>
    public class CityScreen : ScreenBase
    {
        class Hotspot
        {
            public RectTransform Root;
            public Image Fill;
            public Image[] Borders;
            public string Title;
        }

        readonly List<Hotspot> _spots = new List<Hotspot>();
        RectTransform _hoverBar;
        Text _hoverTitle;

        protected override void Build()
        {
            var village = GameArt.Village;
            if (village != null) UiKit.ImgSprite(Root, "Village", 0f, 0f, W, H, village, false);
            else UiKit.Img(Root, "Background", 0f, 0f, W, H, UiTheme.Bg, false);

            // Прозрачная верхняя панель: без названия игры, только золото (иконка + сумма).
            GoldLabel = UiKit.GoldCounter(Root, "Gold", 1880f, 20f, 44f, 30);
            BuildRewardedAdIcon();
            BuildSoundToggle();

            // Здания на картинке: амбар = ферма, лавка = магазин, яма = подполье, камень = арена.
            AddSpot(Loc.T("city.farm_title"), 150f, 112f, 366f, 282f, Game.ShowFarm, "city.farm");
            AddSpot(Loc.T("city.shop_title"), 1284f, 159f, 413f, 282f, Game.ShowShop, "city.shop");
            AddSpot(Loc.T("city.underground_title"), 131f, 581f, 450f, 375f, Game.ShowUnderground, "city.underground");
            AddSpot(Loc.T("city.arena_title"), 1265f, 478f, 451f, 366f, Game.ShowArena, "city.arena");

            // Подсказка внизу слева.
            UiKit.Img(Root, "HintBg", 24f, 984f, 700f, 56f, new Color(0f, 0f, 0f, 0.42f));
            UiKit.Label(Root, "Hint", Loc.T("city.hint"), 40f, 994f, 700f, 40f, 27,
                UiTheme.Text, TextAnchor.MiddleLeft, FontStyle.Bold);

            // Панель с названием здания при наведении.
            _hoverBar = UiKit.Img(Root, "HoverBar", 560f, 976f, 800f, 70f,
                new Color(0.05f, 0.06f, 0.08f, 0.88f)).rectTransform;
            var blocker = _hoverBar.gameObject.AddComponent<UiInteractive>();
            blocker.Click = null;
            _hoverTitle = UiKit.Label(_hoverBar, "HoverTitle", "", 20f, 8f, 760f, 54f, 30, UiTheme.Accent,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            _hoverBar.gameObject.SetActive(false);
        }

        /// <summary>Значок наградной рекламы (×2 опыт) слева от счётчика золота.</summary>
        void BuildRewardedAdIcon()
        {
            // Крупный значок рекламы в освободившемся левом верхнем углу.
            var bg = UiKit.Img(Root, "RewardedAdButtonBg", 24f, 16f, 112f, 112f,
                new Color(0f, 0f, 0f, 0.42f));
            Color baseColor = bg.color;

            var hit = bg.gameObject.AddComponent<UiInteractive>();
            hit.Click = Ads.ShowRewardedFromIcon;
            hit.HoverEnter = delegate { bg.color = Color.Lerp(baseColor, UiTheme.Accent, 0.35f); };
            hit.HoverExit = delegate { bg.color = baseColor; };

            Image iconImage;
            var icon = GameArt.AdIcon;
            if (icon != null)
            {
                iconImage = UiKit.ImgSprite(Root, "RewardedAdIcon", 32f, 24f, 88f, 88f, icon, true);
            }
            else
            {
                iconImage = UiKit.Img(Root, "RewardedAdIcon", 38f, 30f, 80f, 80f, UiTheme.Accent);
            }

            var status = UiKit.Label(Root, "RewardedAdStatus", "", 148f, 16f, 160f, 112f, 34,
                UiTheme.Accent, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.AllowShrink(status, 24);
            var view = bg.gameObject.AddComponent<RewardedAdIcon>();
            view.Init(iconImage, status);
        }

        /// <summary>Кнопка звука рядом с рекламой: тот же размер, что и значок рекламы.</summary>
        void BuildSoundToggle()
        {
            var bg = UiKit.Img(Root, "SoundToggleBg", 320f, 16f, 112f, 112f,
                new Color(0f, 0f, 0f, 0.42f));
            Color baseColor = bg.color;

            var icon = UiKit.ImgSprite(bg.transform, "SoundToggleIcon", 12f, 12f, 88f, 88f,
                GameArt.SoundOn, true);
            var view = bg.gameObject.AddComponent<SoundToggleButton>();
            view.Init(icon, GameArt.SoundOn, GameArt.SoundOff);

            var hit = bg.gameObject.AddComponent<UiInteractive>();
            hit.Click = view.Click;
            hit.HoverEnter = delegate { bg.color = Color.Lerp(baseColor, UiTheme.Accent, 0.35f); };
            hit.HoverExit = delegate { bg.color = baseColor; };
            // Звук не блокируется обучением: выключить его можно на первом же шаге.
            Tutorial.Mark(hit, Tutorial.SoundId);
        }

        void AddSpot(string title, float x, float y, float w, float h, Action onClick, string tutorialId)
        {
            var spot = new Hotspot
            {
                Title = title,
                Root = UiKit.Rect(Root, "Spot_" + title, x, y, w, h)
            };

            // Жёлтое выделение: лёгкая заливка + тонкая рамка по краям.
            spot.Fill = UiKit.Img(spot.Root, "Fill", 0f, 0f, w, h, UiTheme.Alpha(UiTheme.Accent, 0.10f));
            var accent = UiTheme.Alpha(UiTheme.Accent, 0.95f);
            spot.Borders = new[]
            {
                UiKit.Img(spot.Root, "Top", 0f, 0f, w, 3f, accent, false),
                UiKit.Img(spot.Root, "Bottom", 0f, h - 3f, w, 3f, accent, false),
                UiKit.Img(spot.Root, "Left", 0f, 0f, 3f, h, accent, false),
                UiKit.Img(spot.Root, "Right", w - 3f, 0f, 3f, h, accent, false)
            };

            var hit = spot.Root.gameObject.AddComponent<UiInteractive>();
            hit.Click = onClick;
            hit.HoverEnter = delegate { ShowSpot(spot); };
            hit.HoverExit = delegate { HideSpot(spot); };
            Tutorial.Mark(hit, tutorialId);

            SetSpotVisible(spot, false);
            _spots.Add(spot);
        }

        void ShowSpot(Hotspot spot)
        {
            for (int i = 0; i < _spots.Count; i++) SetSpotVisible(_spots[i], _spots[i] == spot);
            _hoverTitle.text = spot.Title;
            _hoverBar.gameObject.SetActive(true);
        }

        void HideSpot(Hotspot spot)
        {
            SetSpotVisible(spot, false);
            for (int i = 0; i < _spots.Count; i++)
            {
                if (_spots[i].Root != null && IsSpotVisible(_spots[i])) return;
            }
            _hoverBar.gameObject.SetActive(false);
        }

        static void SetSpotVisible(Hotspot spot, bool visible)
        {
            if (spot.Fill != null) spot.Fill.gameObject.SetActive(visible);
            if (spot.Borders == null) return;
            for (int i = 0; i < spot.Borders.Length; i++)
            {
                if (spot.Borders[i] != null) spot.Borders[i].gameObject.SetActive(visible);
            }
        }

        static bool IsSpotVisible(Hotspot spot)
        {
            return spot.Fill != null && spot.Fill.gameObject.activeSelf;
        }

        public override void OnShow()
        {
            base.OnShow();
            _hoverBar.gameObject.SetActive(false);
            for (int i = 0; i < _spots.Count; i++) SetSpotVisible(_spots[i], false);
        }
    }
}
