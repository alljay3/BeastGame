using System.Collections.Generic;
using UnityEngine;

namespace AnimalArena
{
    public enum SlotKind
    {
        Storage,
        Team,
        Unique
    }

    /// <summary>Ссылка на слот: обычный инвентарь (10), боевой слот (5) или резерв уникального (4).</summary>
    public struct SlotRef
    {
        public SlotKind Kind;
        public int Index;

        public SlotRef(SlotKind kind, int index)
        {
            Kind = kind;
            Index = index;
        }

        public bool IsTeam { get { return Kind == SlotKind.Team; } }
        public bool IsUnique { get { return Kind == SlotKind.Unique; } }

        public override string ToString()
        {
            return Kind + "[" + Index + "]";
        }
    }

    /// <summary>Состояние игрока: золото, инвентарь, команда, уникальные слоты, улучшения и прогресс Арены.</summary>
    public class PlayerProfile
    {
        /// <summary>Порядок зарезервированных слотов и условие получения.</summary>
        public static readonly string[] UniqueOrder = { "shadow_cat", "ancient_turtle", "mammoth", "kraken" };

        /// <summary>Подсказка, на каком уровне Арены выдаётся уникальное животное.</summary>
        public static string UniqueHint(int index)
        {
            switch (index)
            {
                case 0: return Loc.T("unique.hint_arena5");
                case 1:
                case 2: return Loc.T("unique.hint_arena10");
                default: return Loc.T("unique.hint_arena15");
            }
        }

        public int Gold = GameConfig.StartingGold;
        public readonly AnimalInstance[] Storage = new AnimalInstance[GameConfig.StorageSlots];
        public readonly AnimalInstance[] Team = new AnimalInstance[GameConfig.TeamSlots];
        public readonly AnimalInstance[] UniqueSlots = new AnimalInstance[UniqueOrder.Length];
        public int VetLevel; // 0..5
        public int StableLevel = 1; // 0..5 — размер отряда; стойло доступно сразу с 1-го уровня
        public int SchoolLevel; // 0..5 — бонус к опыту
        public int KennelLevel; // 0..5 — уровень покупаемых животных
        public int ArenaCleared; // сколько уровней Арены пройдено
        public int ActiveArenaLevel = -1; // индекс текущего уровня серии, -1 = серии нет
        public int ActiveBattleIndex;
        /// <summary>Побед в Подполье с момента последнего пройденного уровня Арены.</summary>
        public int UndergroundWinsSinceArenaClear;

        /// <summary>Контракт действует только перед 4-м уровнем Арены (после 3 пройденных).</summary>
        public bool UndergroundContractActive
        {
            get { return ArenaCleared == GameConfig.UndergroundContractFromLevel; }
        }

        /// <summary>Контракт выполнен: 4-й уровень Арены даст бонус к опыту и золоту.</summary>
        public bool UndergroundContractReady
        {
            get
            {
                return UndergroundContractActive &&
                       UndergroundWinsSinceArenaClear >= GameConfig.UndergroundContractBattles;
            }
        }

        public void RecordUndergroundWin()
        {
            UndergroundWinsSinceArenaClear++;
        }

        public int TeamCapacity
        {
            get { return Mathf.Clamp(StableLevel, 0, GameConfig.TeamSlots); }
        }

        public float XpBonus
        {
            get { return SchoolLevel * GameConfig.SchoolXpPerLevel; }
        }

        public int ShopAnimalLevel
        {
            get
            {
                return Mathf.Clamp(KennelLevel + 1, 1, Mathf.Min(GameConfig.KennelMaxAnimalLevel,
                                                                 GameConfig.MaxAnimalLevel));
            }
        }

        public int GetBuildingLevel(FarmBuilding building)
        {
            switch (building)
            {
                case FarmBuilding.Vet: return VetLevel;
                case FarmBuilding.Stable: return StableLevel;
                case FarmBuilding.School: return SchoolLevel;
                default: return KennelLevel;
            }
        }

        public void SetBuildingLevel(FarmBuilding building, int level)
        {
            level = Mathf.Clamp(level, 0, FarmBuildingInfo.MaxLevel);
            switch (building)
            {
                case FarmBuilding.Vet: VetLevel = level; break;
                case FarmBuilding.Stable: StableLevel = level; break;
                case FarmBuilding.School: SchoolLevel = level; break;
                default: KennelLevel = level; break;
            }
        }

        public IEnumerable<AnimalInstance> AllOwned
        {
            get
            {
                for (int i = 0; i < Storage.Length; i++) if (Storage[i] != null) yield return Storage[i];
                for (int i = 0; i < Team.Length; i++) if (Team[i] != null) yield return Team[i];
                for (int i = 0; i < UniqueSlots.Length; i++) if (UniqueSlots[i] != null) yield return UniqueSlots[i];
            }
        }

        public int OwnedCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Storage.Length; i++) if (Storage[i] != null) n++;
                for (int i = 0; i < Team.Length; i++) if (Team[i] != null) n++;
                for (int i = 0; i < UniqueSlots.Length; i++) if (UniqueSlots[i] != null) n++;
                return n;
            }
        }

        public int StorageCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Storage.Length; i++) if (Storage[i] != null) n++;
                return n;
            }
        }

        public int UniqueCount
        {
            get
            {
                int n = 0;
                foreach (var animal in AllOwned) if (animal.Def.IsUnique) n++;
                return n;
            }
        }

        public bool HasStorageSpace
        {
            get
            {
                for (int i = 0; i < Storage.Length; i++) if (Storage[i] == null) return true;
                return false;
            }
        }

        public int TeamCount
        {
            get
            {
                int n = 0;
                int capacity = TeamCapacity;
                for (int i = 0; i < capacity; i++) if (Team[i] != null) n++;
                return n;
            }
        }

        public int TeamAliveCount
        {
            get
            {
                int n = 0;
                int capacity = TeamCapacity;
                for (int i = 0; i < capacity; i++) if (Team[i] != null && Team[i].IsAlive) n++;
                return n;
            }
        }

        public List<AnimalInstance> GetTeamAlive()
        {
            var list = new List<AnimalInstance>();
            int capacity = TeamCapacity;
            for (int i = 0; i < capacity; i++)
            {
                if (Team[i] != null && Team[i].IsAlive) list.Add(Team[i]);
            }
            return list;
        }

        public float TeamAverageLevel
        {
            get
            {
                float sum = 0f;
                int n = 0;
                int capacity = TeamCapacity;
                for (int i = 0; i < capacity; i++)
                {
                    if (Team[i] == null) continue;
                    sum += Team[i].Level;
                    n++;
                }
                return n == 0 ? 1f : sum / n;
            }
        }

        public static int UniqueSlotIndex(string defId)
        {
            for (int i = 0; i < UniqueOrder.Length; i++)
            {
                if (UniqueOrder[i] == defId) return i;
            }
            return -1;
        }

        public static int UniqueSlotIndex(AnimalInstance animal)
        {
            return animal == null || !animal.Def.IsUnique ? -1 : UniqueSlotIndex(animal.Def.Id);
        }

        public bool HasUnique(string defId)
        {
            foreach (var animal in AllOwned)
            {
                if (animal.Def.Id == defId) return true;
            }
            return false;
        }

        /// <summary>Выдаёт уникальное животное в его зарезервированный слот. Повторно не выдаёт.</summary>
        public bool GrantUnique(string defId)
        {
            int index = UniqueSlotIndex(defId);
            if (index < 0) return false;
            if (HasUnique(defId)) return false;

            var def = AnimalDatabase.Get(defId);
            if (def == null) return false;

            UniqueSlots[index] = AnimalInstance.CreateForPlayer(def, ShopAnimalLevel);
            return true;
        }

        public bool AddToStorage(AnimalInstance animal)
        {
            if (animal == null || animal.Def.IsUnique) return false;
            for (int i = 0; i < Storage.Length; i++)
            {
                if (Storage[i] == null)
                {
                    Storage[i] = animal;
                    return true;
                }
            }
            return false;
        }

        public AnimalInstance Get(SlotRef r)
        {
            switch (r.Kind)
            {
                case SlotKind.Team:
                    return r.Index >= 0 && r.Index < Team.Length ? Team[r.Index] : null;
                case SlotKind.Unique:
                    return r.Index >= 0 && r.Index < UniqueSlots.Length ? UniqueSlots[r.Index] : null;
                default:
                    return r.Index >= 0 && r.Index < Storage.Length ? Storage[r.Index] : null;
            }
        }

        public void Set(SlotRef r, AnimalInstance value)
        {
            switch (r.Kind)
            {
                case SlotKind.Team:
                    if (r.Index >= 0 && r.Index < Team.Length) Team[r.Index] = value;
                    break;
                case SlotKind.Unique:
                    if (r.Index >= 0 && r.Index < UniqueSlots.Length) UniqueSlots[r.Index] = value;
                    break;
                default:
                    if (r.Index >= 0 && r.Index < Storage.Length) Storage[r.Index] = value;
                    break;
            }
        }

        /// <summary>
        /// Можно ли перетащить животное из слота from в слот to.
        /// Обычные — только в обычный инвентарь/команду; уникальные — только в свой слот или команду.
        /// </summary>
        public bool CanDrop(SlotRef from, SlotRef to)
        {
            if (from.Kind == to.Kind && from.Index == to.Index) return false;

            AnimalInstance a = Get(from);
            if (a == null) return false;

            if (to.Kind == SlotKind.Unique)
            {
                if (!a.Def.IsUnique) return false;
                if (UniqueSlotIndex(a) != to.Index) return false;
                return UniqueSlots[to.Index] == null;
            }

            if (a.Def.IsUnique && to.Kind == SlotKind.Storage) return false;

            AnimalInstance b = Get(to);
            if (to.Kind == SlotKind.Storage) return true;

            // to = Team — только в открытые Стойлом слоты.
            if (to.Index >= TeamCapacity) return false;
            if (b == null) return true;
            if (b.Def.IsUnique)
            {
                int home = UniqueSlotIndex(b);
                return home >= 0 && UniqueSlots[home] == null;
            }

            // b обычный: уходит в from (если from — обычный слот/команда) или в свободный инвентарь
            if (from.Kind != SlotKind.Unique) return true;
            return HasStorageSpace;
        }

        /// <summary>Перетаскивание с учётом правил уникальных животных. Возвращает false, если ход запрещён.</summary>
        public bool MoveAnimal(SlotRef from, SlotRef to)
        {
            if (!CanDrop(from, to)) return false;

            AnimalInstance a = Get(from);
            AnimalInstance b = Get(to);

            if (b == null)
            {
                Set(to, a);
                Set(from, null);
                return true;
            }

            if (from.Kind == SlotKind.Team || to.Kind == SlotKind.Team)
            {
                if (b.Def.IsUnique)
                {
                    int home = UniqueSlotIndex(b);
                    if (home < 0) return false;
                    UniqueSlots[home] = b;
                    Set(from, null);
                    Set(to, a);
                    return true;
                }

                if (from.Kind == SlotKind.Unique)
                {
                    Set(from, null);
                    Set(to, a);
                    return AddToStorage(b);
                }

                Set(from, b);
                Set(to, a);
                return true;
            }

            Set(from, b);
            Set(to, a);
            return true;
        }

        /// <summary>
        /// Можно ли продать животное из слота. Нельзя продать уникальное, а также последнее
        /// обычное животное, если уникальных у игрока нет — иначе он останется без животных.
        /// </summary>
        public bool CanSellAnimal(SlotRef slot)
        {
            AnimalInstance animal = Get(slot);
            if (animal == null || animal.Def.IsUnique) return false;
            if (OwnedCount <= 1 && UniqueCount == 0) return false;
            return true;
        }

        public int SellAnimal(SlotRef slot)
        {
            if (!CanSellAnimal(slot)) return 0;

            AnimalInstance animal = Get(slot);
            int price = animal.SellPrice;
            Set(slot, null);
            Gold += price;
            return price;
        }

        public void ApplyVetHeal()
        {
            if (VetLevel <= 0) return;
            float heal = GameConfig.VetHealPerLevel * VetLevel;
            for (int i = 0; i < Team.Length; i++)
            {
                if (Team[i] != null) Team[i].HealPercentOfMax(heal);
            }
        }

        public void RestoreTeamFully()
        {
            for (int i = 0; i < Team.Length; i++)
            {
                if (Team[i] != null) Team[i].RestoreFully();
            }
        }

        public int VetUpgradeCost
        {
            get
            {
                if (VetLevel >= GameConfig.VetMaxLevel) return 0;
                if (VetLevel == 0) return GameConfig.VetBaseCost;
                return GameConfig.VetBaseCost + GameConfig.VetUpgradeCostStep * VetLevel;
            }
        }

        public void ResetProgress()
        {
            Gold = GameConfig.StartingGold;
            for (int i = 0; i < Storage.Length; i++) Storage[i] = null;
            for (int i = 0; i < Team.Length; i++) Team[i] = null;
            for (int i = 0; i < UniqueSlots.Length; i++) UniqueSlots[i] = null;
            VetLevel = 0;
            StableLevel = 1;
            SchoolLevel = 0;
            KennelLevel = 0;
            ArenaCleared = 0;
            ActiveArenaLevel = -1;
            ActiveBattleIndex = 0;
            UndergroundWinsSinceArenaClear = 0;
        }
    }
}
