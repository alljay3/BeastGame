using System.Text;
using UnityEngine;

namespace AnimalArena
{
    /// <summary>Текст карточки животного: статы, способности, цена. Общий для Фермы и боя.</summary>
    public static class AnimalCardText
    {
        public static string Build(AnimalInstance animal, bool showPrice)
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
              .Append(Mathf.RoundToInt(s.DodgeChance)).Append("%\n\n");

            sb.Append("<color=#F0B429><b>Атака — ").Append(Spells.AttackName(animal.Def))
              .Append("</b></color>\n<color=#8695A8>")
              .Append(Spells.AttackDescription(animal.Def)).Append("</color>\n\n");

            sb.Append("<color=#3FA7D6><b>Защита — ").Append(Spells.DefenseName(animal.Def))
              .Append("</b></color>\n<color=#8695A8>")
              .Append(Spells.DefenseDescription(animal.Def)).Append("</color>");

            if (!showPrice) return sb.ToString();

            sb.Append("\n\n");
            if (animal.Def.IsUnique)
            {
                sb.Append("<color=#C77DFF>Уникальное животное: нельзя купить или продать.\n");
                sb.Append("Выдаётся за прохождение Арены и живёт в своём слоте.</color>");
            }
            else
            {
                sb.Append("Цена: <color=#F0B429>").Append(animal.Def.Price)
                  .Append("</color>   ·   продажа: <color=#E05A55>").Append(animal.SellPrice)
                  .Append("</color> <color=#8695A8>(50% цены)</color>");
            }
            return sb.ToString();
        }
    }
}
