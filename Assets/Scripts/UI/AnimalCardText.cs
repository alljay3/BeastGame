using System.Text;
using UnityEngine;

namespace AnimalArena
{
    /// <summary>Текст карточки животного: статы, способности, цена. Общий для Фермы и боя.</summary>
    public static class AnimalCardText
    {
        public static string Build(AnimalInstance animal, bool showPrice)
        {
            string body = BuildStats(animal) + "\n\n" + BuildSkills(animal);
            if (!showPrice) return body;

            string price = BuildPrice(animal);
            return string.IsNullOrEmpty(price) ? body : body + "\n\n" + price;
        }

        /// <summary>Тип, уровень и опыт, все статы.</summary>
        public static string BuildStats(AnimalInstance animal)
        {
            var s = animal.Stats;
            var sb = new StringBuilder();

            Color categoryColor = animal.Def.IsUnique
                ? UiTheme.Unique
                : CategoryInfo.TextColor(animal.Def.Category);
            sb.Append("<color=").Append(UiTheme.ToHex(categoryColor)).Append(">")
              .Append(animal.Def.CategoryLabel).Append("</color>");
            sb.Append("\n<color=#8695A8>")
              .Append(Loc.F("card.level_xp", animal.Level, Mathf.RoundToInt(animal.Xp),
                  Mathf.RoundToInt(animal.XpToNext)))
              .Append("</color>\n\n");

            sb.Append("<color=").Append(UiTheme.StatHealthHex).Append(">")
              .Append(Loc.T("card.health")).Append(": ")
              .Append(Mathf.CeilToInt(animal.CurrentHP)).Append(" / ")
              .Append(Mathf.RoundToInt(s.health)).Append("</color>\n");
            sb.Append("<color=").Append(UiTheme.StatStaminaHex).Append(">")
              .Append(Loc.T("card.stamina")).Append(": ")
              .Append(Mathf.CeilToInt(animal.CurrentStamina)).Append(" / ")
              .Append(Mathf.RoundToInt(s.stamina)).Append("</color>\n");
            sb.Append("<color=").Append(UiTheme.StatStrengthHex).Append(">")
              .Append(Loc.T("card.strength")).Append(": ")
              .Append(Mathf.RoundToInt(s.strength)).Append("</color>")
              .Append("   <color=").Append(UiTheme.StatAgilityHex).Append(">")
              .Append(Loc.T("card.agility")).Append(": ")
              .Append(Mathf.RoundToInt(s.agility)).Append("</color>\n");
            sb.Append("<color=").Append(UiTheme.StatAggressionHex).Append(">")
              .Append(Loc.T("card.aggression")).Append(": ")
              .Append(Mathf.RoundToInt(s.aggression)).Append("</color>\n");
            sb.Append("<color=").Append(UiTheme.StatAgilityHex).Append(">")
              .Append(Loc.T("card.hit")).Append(": ")
              .Append(Mathf.RoundToInt(s.HitChance)).Append("%</color>   ")
              .Append("<color=").Append(UiTheme.StatAgilityHex).Append(">")
              .Append(Loc.T("card.dodge")).Append(": ")
              .Append(Mathf.RoundToInt(s.DodgeChance)).Append("%</color>");

            return sb.ToString();
        }

        /// <summary>Информация об атаке и защите.</summary>
        public static string BuildSkills(AnimalInstance animal)
        {
            var sb = new StringBuilder();
            sb.Append("<color=#F0B429><b>").Append(Loc.T("card.attack")).Append(" — ")
              .Append(Spells.AttackName(animal.Def))
              .Append("</b></color>\n<color=#8695A8>")
              .Append(Spells.AttackDescription(animal.Def)).Append("</color>\n\n");

            sb.Append("<color=#3FA7D6><b>").Append(Loc.T("card.defense")).Append(" — ")
              .Append(Spells.DefenseName(animal.Def))
              .Append("</b></color>\n<color=#8695A8>")
              .Append(Spells.DefenseDescription(animal.Def)).Append("</color>");

            sb.Append("\n\n<color=#8695A8>")
              .Append(Loc.F("card.stamina_cost",
                  Mathf.RoundToInt(Spells.StaminaCostFactor(animal.Def) * 100f)))
              .Append("</color>");
            return sb.ToString();
        }

        /// <summary>Цена и продажа; для уникальных — пометка о награде за Арену.</summary>
        public static string BuildPrice(AnimalInstance animal)
        {
            if (animal.Def.IsUnique)
            {
                return Loc.T("card.unique_price");
            }

            return Loc.F("card.price", animal.Def.Price, animal.SellPrice);
        }
    }
}
