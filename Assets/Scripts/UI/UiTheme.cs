using UnityEngine;

namespace AnimalArena
{
    /// <summary>Палитра интерфейса.</summary>
    public static class UiTheme
    {
        public static readonly Color Bg = Hex("#10141B");
        public static readonly Color BgSoft = Hex("#161C26");
        public static readonly Color Panel = Hex("#1B2330");
        public static readonly Color PanelAlt = Hex("#232D3D");
        public static readonly Color Card = Hex("#2A3547");
        public static readonly Color CardHover = Hex("#34435A");
        public static readonly Color Accent = Hex("#F0B429");
        public static readonly Color AccentDark = Hex("#9C6E08");
        public static readonly Color Text = Hex("#E9EFF7");
        public static readonly Color Muted = Hex("#8695A8");
        public static readonly Color Good = Hex("#4FBF6A");
        public static readonly Color Bad = Hex("#E05A55");
        public static readonly Color Defend = Hex("#3FA7D6");
        public static readonly Color Unique = Hex("#C77DFF");

        // --- Статусы животных (витрина магазина) ---
        public static readonly Color TierNormal = Hex("#A9B7C8");
        public static readonly Color TierSilver = Hex("#D9E4F0");
        public static readonly Color TierGold = Hex("#F0B429");
        public static readonly Color TierDiamond = Hex("#5BE7F0");
        public static readonly Color HpBar = Hex("#4FBF6A");
        public static readonly Color StaminaBar = Hex(StatStaminaHex);
        public static readonly Color Locked = Hex("#39414F");

        // --- Цвета названий животных по категориям (текст карточек) ---
        public static readonly Color CategoryTextTank = Hex("#2F8F46");   // тёмно-зелёный
        public static readonly Color CategoryTextHeavy = Hex("#E05A55");  // красный
        public static readonly Color CategoryTextSlimy = Hex("#3FA7D6");  // голубой
        public static readonly Color CategoryTextFast = Hex("#E0A24A");   // леопардовый

        // --- Цвета статов (единые для карточек, магазина и боя) ---
        /// <summary>Здоровье (ХП) — красный.</summary>
        public const string StatHealthHex = "#E5484D";
        /// <summary>Выносливость — светло-оранжевый.</summary>
        public const string StatStaminaHex = "#FFB35C";
        /// <summary>Сила — розовый.</summary>
        public const string StatStrengthHex = "#FF7FB8";
        /// <summary>Ловкость — зелёный.</summary>
        public const string StatAgilityHex = "#57C96B";
        /// <summary>Агрессивность — тёмно-оранжевый.</summary>
        public const string StatAggressionHex = "#C9762A";

        public static readonly Color StatHealth = Hex(StatHealthHex);
        public static readonly Color StatStamina = Hex(StatStaminaHex);
        public static readonly Color StatStrength = Hex(StatStrengthHex);
        public static readonly Color StatAgility = Hex(StatAgilityHex);
        public static readonly Color StatAggression = Hex(StatAggressionHex);

        public static readonly Color ReservedFrame = Hex("#C43B3B");
        public static readonly Color ReservedBody = Hex("#33181B");
        public static readonly Color ReservedText = Hex("#E8797A");

        // Полосы по краям экрана для нестандартных пропорций — в тон зелени города.
        public static readonly Color LetterboxTop = Hex("#6B8A1B");
        public static readonly Color LetterboxBottom = Hex("#3C5509");

        public static Color Hex(string hex)
        {
            Color color;
            if (ColorUtility.TryParseHtmlString(hex, out color)) return color;
            return Color.magenta;
        }

        public static Color Alpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        /// <summary>Цвет в HTML-формате для rich text Unity.</summary>
        public static string ToHex(Color color)
        {
            return "#" + ColorUtility.ToHtmlStringRGB(color);
        }
    }
}
