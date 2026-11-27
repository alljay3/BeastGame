using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace AnimalArena
{
    public class FarmScreen : ScreenBase
    {
        const float SlotSize = 130f;
        const float SlotStep = 142f;

        class BuildingCard
        {
            public FarmBuilding Type;
            public Image Background;
            public Text Effect;
            public Text Level;
            public UiButtonView Button;
        }

        AnimalSlotView[] _storageViews;
        AnimalSlotView[] _teamViews;
        AnimalSlotView[] _uniqueViews;
        readonly BuildingCard[] _cards = new BuildingCard[FarmBuildingInfo.Count];

        Text _detailsTitle;
        Text _detailsBody;
        UiButtonView _healButton;
        UiButtonView _sellButton;
        Text _healCaption;
        Text _teamStatus;
        Text _teamTitle;

        SlotRef? _selected;

        protected override void Build()
        {
            BuildBackground();
            BuildHeader("ФЕРМА · ИНВЕНТАРЬ, ЗДАНИЯ И КОМАНДА");

            // --- Инвентарь ---
            var inventory = UiKit.Img(Root, "Inventory", 60f, 136f, 800f, 340f, UiTheme.Panel);
            UiKit.Label(inventory.transform, "Title", "ИНВЕНТАРЬ · 10 СЛОТОВ", 24f, 10f, 460f, 32f, 21,
                UiTheme.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.Label(inventory.transform, "Hint", "перетащи в команду →", 380f, 10f, 396f, 32f, 16,
                UiTheme.Muted, TextAnchor.MiddleRight);

            _storageViews = new AnimalSlotView[GameConfig.StorageSlots];
            for (int i = 0; i < GameConfig.StorageSlots; i++)
            {
                float x = 21f + (i % 5) * SlotStep;
                float y = 52f + (i / 5) * SlotStep;
                _storageViews[i] = AnimalSlotView.Create(this, inventory.rectTransform, SlotKind.Storage, i, x, y, SlotSize);
            }

            // --- Резерв уникальных ---
            var uniquePanel = UiKit.Img(Root, "UniqueReserve", 60f, 490f, 800f, 190f,
                Color.Lerp(UiTheme.Panel, UiTheme.ReservedFrame, 0.10f));
            UiKit.Label(uniquePanel.transform, "Title", "РЕЗЕРВ УНИКАЛЬНЫХ · 4 СЛОТА", 24f, 10f, 520f, 32f, 21,
                UiTheme.ReservedText, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.Label(uniquePanel.transform, "Hint", "награды за Арену", 520f, 10f, 256f, 32f, 16,
                UiTheme.Muted, TextAnchor.MiddleRight);

            _uniqueViews = new AnimalSlotView[PlayerProfile.UniqueOrder.Length];
            for (int i = 0; i < PlayerProfile.UniqueOrder.Length; i++)
            {
                _uniqueViews[i] = AnimalSlotView.Create(this, uniquePanel.rectTransform, SlotKind.Unique, i,
                    21f + i * SlotStep, 52f, SlotSize);
            }

            // --- Команда ---
            var team = UiKit.Img(Root, "Team", 60f, 696f, 800f, 180f, UiTheme.Panel);
            _teamTitle = UiKit.Label(team.transform, "Title", "БОЕВАЯ КОМАНДА", 24f, 8f, 520f, 32f, 21,
                UiTheme.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
            _teamStatus = UiKit.Label(team.transform, "Status", "", 380f, 8f, 396f, 32f, 16,
                UiTheme.Accent, TextAnchor.MiddleRight);

            _teamViews = new AnimalSlotView[GameConfig.TeamSlots];
            for (int i = 0; i < GameConfig.TeamSlots; i++)
            {
                _teamViews[i] = AnimalSlotView.Create(this, team.rectTransform, SlotKind.Team, i,
                    21f + i * SlotStep, 44f, SlotSize);
            }

            // --- Детали животного ---
            var details = UiKit.Img(Root, "Details", 900f, 136f, 960f, 470f, UiTheme.Panel);
            _detailsTitle = UiKit.Label(details.transform, "Name", "—", 24f, 16f, 620f, 40f, 30,
                UiTheme.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
            _detailsBody = UiKit.Label(details.transform, "Body", "", 24f, 62f, 908f, 392f, 18,
                UiTheme.Text, TextAnchor.UpperLeft);
            _detailsBody.lineSpacing = 1.02f;

            _sellButton = UiKit.Button(details.transform, "ПРОДАТЬ", 700f, 14f, 236f, 44f,
                UiTheme.Alpha(UiTheme.Bad, 0.7f), SellSelected, 18);

            // --- Здания Фермы ---
            UiKit.Label(Root, "BuildingsTitle", "ЗДАНИЯ ФЕРМЫ · 5 УРОВНЕЙ КАЖДОЕ", 900f, 588f, 700f, 26f, 18,
                UiTheme.Muted, TextAnchor.MiddleLeft, FontStyle.Bold);

            for (int i = 0; i < FarmBuildingInfo.Count; i++)
            {
                _cards[i] = BuildBuildingCard(FarmBuildingInfo.All[i], 900f + i * 244f, 616f, 228f, 254f);
            }

            // --- Футер: лечение и сброс ---
            UiKit.Label(Root, "Footer",
                "Стойло открывает слоты отряда. Питомник продаёт прокачанных животных. Школа даёт опыт.",
                60f, 890f, 990f, 34f, 18, UiTheme.Muted, TextAnchor.MiddleLeft);

            _healButton = UiKit.Button(Root, "ПОЛЕЧИТЬ КОМАНДУ", 1060f, 882f, 330f, 52f,
                UiTheme.PanelAlt, delegate { if (Game.TryRestHeal()) Refresh(); }, 19);
            _healCaption = _healButton.Caption;

            UiKit.Button(Root, "СБРОСИТЬ ПРОГРЕСС", 1410f, 886f, 280f, 44f,
                UiTheme.Alpha(UiTheme.Bad, 0.65f), delegate
                {
                    Game.ResetProgress();
                    _selected = null;
                    Refresh();
                }, 15);
        }

        BuildingCard BuildBuildingCard(FarmBuilding type, float x, float y, float w, float h)
        {
            var card = new BuildingCard { Type = type };
            var bg = UiKit.Img(Root, "Building_" + type, x, y, w, h, UiTheme.Panel);
            card.Background = bg;

            Color accent = FarmBuildingInfo.Color(type);
            UiKit.Img(bg.transform, "Accent", 0f, 0f, w, 6f, accent, false);
            UiKit.Label(bg.transform, "Name", FarmBuildingInfo.Name(type), 12f, 12f, w - 24f, 24f, 17,
                UiTheme.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
            card.Effect = UiKit.Label(bg.transform, "Effect", "", 12f, 40f, w - 24f, 78f, 14,
                UiTheme.Muted, TextAnchor.UpperLeft);
            card.Level = UiKit.Label(bg.transform, "Level", "", 12f, 122f, w - 24f, 24f, 15,
                accent, TextAnchor.MiddleLeft, FontStyle.Bold);

            card.Button = UiKit.Button(bg.transform, "УЛУЧШИТЬ", 12f, 196f, w - 24f, 46f, UiTheme.PanelAlt,
                delegate { Game.TryUpgradeBuilding(card.Type); }, 16);

            return card;
        }

        public override void OnShow()
        {
            base.OnShow();

            if (!_selected.HasValue || Game.Profile.Get(_selected.Value) == null)
            {
                _selected = null;
                int capacity = Game.Profile.TeamCapacity;
                for (int i = 0; i < capacity; i++)
                {
                    if (Game.Profile.Team[i] != null)
                    {
                        _selected = new SlotRef(SlotKind.Team, i);
                        break;
                    }
                }
                if (!_selected.HasValue)
                {
                    for (int i = 0; i < GameConfig.StorageSlots; i++)
                    {
                        if (Game.Profile.Storage[i] != null)
                        {
                            _selected = new SlotRef(SlotKind.Storage, i);
                            break;
                        }
                    }
                }
            }
        }

        public void SelectSlot(AnimalSlotView view)
        {
            var slot = new SlotRef(view.Kind, view.Index);

            if (view.Kind == SlotKind.Team && view.Index >= Game.Profile.TeamCapacity)
            {
                Game.Toast("Слот закрыт: улучши Стойло на Ферме.");
                return;
            }

            if (Game.Profile.Get(slot) == null && view.Kind != SlotKind.Unique) return;
            _selected = slot;
            Refresh();
        }

        public void HandleDrop(AnimalSlotView target, AnimalDragData data)
        {
            var from = new SlotRef(data.Kind, data.Index);
            var to = new SlotRef(target.Kind, target.Index);

            if (!Game.Profile.MoveAnimal(from, to))
            {
                if (to.Kind == SlotKind.Team && to.Index >= Game.Profile.TeamCapacity)
                    Game.Toast("Слот закрыт: улучши Стойло на Ферме.");
                else
                    Game.Toast("Сюда нельзя: слоты уникальных зарезервированы.");
                return;
            }

            _selected = to;
            Refresh();
            Game.RefreshCurrent();
        }

        void SellSelected()
        {
            if (!_selected.HasValue) return;
            SlotRef slot = _selected.Value;
            AnimalInstance animal = Game.Profile.Get(slot);
            if (animal == null) return;

            if (animal.Def.IsUnique)
            {
                Game.Toast("Уникальных животных нельзя продать.");
                return;
            }

            int price = Game.GetSellPrice(animal);
            Game.ShowPopup("ПРОДАТЬ ЖИВОТНОЕ?",
                animal.Def.Name + ", уровень " + animal.Level + "\n\n" +
                "Цена продажи: " + price + " золота\n(50% базовой цены за уровень, начиная с уровня получения)\n\n" +
                "Действие необратимо.",
                "ПРОДАТЬ " + price,
                delegate
                {
                    if (Game.TrySellAnimal(slot))
                    {
                        _selected = null;
                        Refresh();
                    }
                },
                UiTheme.Bad, delegate { }, "ОТМЕНА");
        }

        /// <summary>Проверка ручного хит-теста UI (используется автотестом).</summary>
        public string DebugHitTest()
        {
            var slot = _teamViews[0];
            var rt = slot.GetComponent<RectTransform>();
            Vector3 center = rt.TransformPoint(new Vector3(rt.rect.width * 0.5f, -rt.rect.height * 0.5f, 0f));
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(null, center);
            var hit = UiInteractive.Hit(screen, null);
            if (hit == null) return "FAIL: no hit at " + screen;
            if (hit.DropTarget == null) return "FAIL: hit without drop target (" + hit.name + ")";
            return "OK: hit " + hit.name + " at " + screen;
        }

        public override void Refresh()
        {
            base.Refresh();

            int capacity = Game.Profile.TeamCapacity;

            for (int i = 0; i < _storageViews.Length; i++)
            {
                bool selected = _selected.HasValue && _selected.Value.Kind == SlotKind.Storage && _selected.Value.Index == i;
                _storageViews[i].Refresh(Game.Profile.Storage[i], selected);
            }

            for (int i = 0; i < _teamViews.Length; i++)
            {
                bool selected = _selected.HasValue && _selected.Value.Kind == SlotKind.Team && _selected.Value.Index == i;
                bool locked = i >= capacity;
                _teamViews[i].Refresh(Game.Profile.Team[i], selected, locked);
            }

            for (int i = 0; i < _uniqueViews.Length; i++)
            {
                bool selected = _selected.HasValue && _selected.Value.Kind == SlotKind.Unique && _selected.Value.Index == i;
                _uniqueViews[i].Refresh(Game.Profile.UniqueSlots[i], selected);
            }

            _teamTitle.text = "БОЕВАЯ КОМАНДА · " + capacity + "/" + GameConfig.TeamSlots + " СЛОТОВ";
            _teamStatus.text = capacity == 0
                ? "нужно Стойло"
                : "готовы к бою: " + Game.Profile.TeamAliveCount + "/" + Game.Profile.TeamCount;

            AnimalInstance animal = _selected.HasValue ? Game.Profile.Get(_selected.Value) : null;
            bool emptyUnique = animal == null && _selected.HasValue && _selected.Value.Kind == SlotKind.Unique;

            _detailsTitle.text = animal != null ? animal.Def.Name : (emptyUnique ? "Резерв уникального" : "—");
            _detailsTitle.color = animal != null
                ? (animal.Def.IsUnique ? UiTheme.Unique : UiTheme.Text)
                : (emptyUnique ? UiTheme.ReservedText : UiTheme.Muted);

            if (animal != null) _detailsBody.text = BuildDetails(animal);
            else if (emptyUnique) _detailsBody.text = BuildEmptyUniqueHint(_selected.Value.Index);
            else _detailsBody.text = BuildEmptyDetails();

            if (animal != null && !animal.Def.IsUnique)
            {
                _sellButton.SetCaption("ПРОДАТЬ +" + animal.SellPrice);
                _sellButton.SetInteractable(true);
            }
            else if (animal != null && animal.Def.IsUnique)
            {
                _sellButton.SetCaption("НЕ ПРОДАЁТСЯ");
                _sellButton.SetInteractable(false);
            }
            else
            {
                _sellButton.SetCaption("ПРОДАТЬ");
                _sellButton.SetInteractable(false);
            }

            for (int i = 0; i < _cards.Length; i++)
            {
                var card = _cards[i];
                int level = Game.Profile.GetBuildingLevel(card.Type);
                bool max = level >= FarmBuildingInfo.MaxLevel;
                int cost = max ? 0 : FarmBuildingInfo.Cost(card.Type, level + 1);

                card.Effect.text = FarmBuildingInfo.EffectText(card.Type, level);
                card.Level.text = FarmBuildingInfo.ShortLevelText(card.Type, level);
                card.Button.SetCaption(max ? "МАКС. УРОВЕНЬ" : (level == 0 ? "ПОСТРОИТЬ " : "УЛУЧШИТЬ ") + cost);
                card.Button.SetInteractable(!max && Game.Profile.Gold >= cost);
                card.Background.color = max
                    ? Color.Lerp(UiTheme.Panel, FarmBuildingInfo.Color(card.Type), 0.16f)
                    : UiTheme.Panel;
            }

            int healCost = Game.Profile.RestHealCost;
            _healButton.SetInteractable(Game.Profile.TeamCount > 0 && Game.Profile.Gold >= healCost);
            _healCaption.text = "ПОЛЕЧИТЬ КОМАНДУ (" + healCost + ")";
        }

        string BuildEmptyDetails()
        {
            return "<color=#8695A8>Выбери животное в инвентаре или в команде.\n\n" +
                   "Стойло открывает боевые слоты: без него отряд равен 0. " +
                   "Питомник продаёт животных сразу прокачанными, Школа даёт +10…50% опыта, " +
                   "Ветеринар лечит после боёв.\n\n" +
                   "Продажа: 50% базовой цены за уровень, начиная с уровня получения.</color>";
        }

        string BuildEmptyUniqueHint(int index)
        {
            string id = PlayerProfile.UniqueOrder[index];
            var def = AnimalDatabase.Get(id);
            string name = def != null ? def.Name : "?";
            return "<color=#E05A55><b>" + name + "</b></color>\n" +
                   "Награда: <color=#F0B429>" + PlayerProfile.UniqueHints[index] + "</color>\n\n" +
                   "<color=#8695A8>Слот зарезервирован. Обычное животное сюда положить нельзя.\n\n" +
                   "Уникальное животное нельзя купить или продать. Его можно ставить в команду " +
                   "и возвращать обратно в этот слот.</color>";
        }

        string BuildDetails(AnimalInstance animal)
        {
            var s = animal.Stats;
            var sb = new StringBuilder();

            sb.Append(animal.Def.CategoryLabel);
            sb.Append("\n<color=#8695A8>Уровень ").Append(animal.Level).Append("   Опыт ")
              .Append(Mathf.RoundToInt(animal.Xp)).Append("/").Append(Mathf.RoundToInt(animal.XpToNext))
              .Append("</color>\n\n");

            sb.Append("Здоровье: ").Append(Mathf.CeilToInt(animal.CurrentHP)).Append(" / ")
              .Append(Mathf.RoundToInt(s.health)).Append("\n");
            sb.Append("Выносливость: ").Append(Mathf.CeilToInt(animal.CurrentStamina)).Append(" / ")
              .Append(Mathf.RoundToInt(s.stamina)).Append("\n");
            sb.Append("Сила: ").Append(Mathf.RoundToInt(s.strength))
              .Append("   Ловкость: ").Append(Mathf.RoundToInt(s.agility)).Append("\n");
            sb.Append("Агрессивность: ").Append(Mathf.RoundToInt(s.aggression)).Append("\n");
            sb.Append("Попадание: ").Append(Mathf.RoundToInt(s.HitChance)).Append("%   Уворот: ")
              .Append(Mathf.RoundToInt(s.DodgeChance)).Append("%\n\n");

            sb.Append("<color=#F0B429><b>Атака — ").Append(Spells.AttackName(animal.Def))
              .Append("</b></color>\n<color=#8695A8>")
              .Append(Spells.AttackDescription(animal.Def)).Append("</color>\n\n");

            sb.Append("<color=#3FA7D6><b>Защита — ").Append(Spells.DefenseName(animal.Def))
              .Append("</b></color>\n<color=#8695A8>")
              .Append(Spells.DefenseDescription(animal.Def)).Append("</color>\n\n");

            if (animal.Def.IsUnique)
            {
                sb.Append("<color=#C77DFF>Уникальное животное: нельзя купить или продать.\n");
                sb.Append("Выдаётся за прохождение Арены и живёт в своём слоте.</color>");
            }
            else
            {
                sb.Append("Цена: <color=#F0B429>").Append(animal.Def.Price)
                  .Append("</color>   ·   продажа: <color=#E05A55>").Append(animal.SellPrice).Append("</color>");
            }
            return sb.ToString();
        }
    }
}
