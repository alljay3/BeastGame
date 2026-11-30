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

            sb.Append(animal.Def.CategoryLabel);
            sb.Append("\n<color=#8695A8>Уровень ").Append(animal.Level).Append("   Опыт ")
              .Append(Mathf.RoundToInt(animal.Xp)).Append("/").Append(Mathf.RoundToInt(animal.XpToNext))
              .Append("</color>\n\n");

            sb.Append("<color=").Append(UiTheme.StatHealthHex).Append(">Здоровье: ")
              .Append(Mathf.CeilToInt(animal.CurrentHP)).Append(" / ")
              .Append(Mathf.RoundToInt(s.health)).Append("</color>\n");
            sb.Append("<color=").Append(UiTheme.StatStaminaHex).Append(">Выносливость: ")
              .Append(Mathf.CeilToInt(animal.CurrentStamina)).Append(" / ")
              .Append(Mathf.RoundToInt(s.stamina)).Append("</color>\n");
            sb.Append("<color=").Append(UiTheme.StatStrengthHex).Append(">Сила: ")
              .Append(Mathf.RoundToInt(s.strength)).Append("</color>")
              .Append("   <color=").Append(UiTheme.StatAgilityHex).Append(">Ловкость: ")
              .Append(Mathf.RoundToInt(s.agility)).Append("</color>\n");
            sb.Append("Агрессивность: ").Append(Mathf.RoundToInt(s.aggression)).Append("\n");
            sb.Append("<color=").Append(UiTheme.StatAgilityHex).Append(">Попадание: ")
              .Append(Mathf.RoundToInt(s.HitChance)).Append("%</color>   Уворот: ")
              .Append(Mathf.RoundToInt(s.DodgeChance)).Append("%");

            return sb.ToString();
        }

        /// <summary>Информация об атаке и защите.</summary>
        public static string BuildSkills(AnimalInstance animal)
        {
            var sb = new StringBuilder();
            sb.Append("<color=#F0B429><b>Атака — ").Append(Spells.AttackName(animal.Def))
              .Append("</b></color>\n<color=#8695A8>")
              .Append(Spells.AttackDescription(animal.Def)).Append("</color>\n\n");

            sb.Append("<color=#3FA7D6><b>Защита — ").Append(Spells.DefenseName(animal.Def))
              .Append("</b></color>\n<color=#8695A8>")
              .Append(Spells.DefenseDescription(animal.Def)).Append("</color>");
            return sb.ToString();
        }

        /// <summary>Цена и продажа; для уникальных — пометка о награде за Арену.</summary>
        public static string BuildPrice(AnimalInstance animal)
        {
            if (animal.Def.IsUnique)
            {
                return "<color=#C77DFF>Уникальное животное: нельзя купить или продать.\n" +
                       "Выдаётся за прохождение Арены и живёт в своём слоте.</color>";
            }

            return "Цена: <color=#F0B429>" + animal.Def.Price +
                   "</color>   ·   продажа: <color=#E05A55>" + animal.SellPrice + "</color>";
        }
    }
}
