using UnityEngine;
using UnityEngine.UI;

namespace AnimalArena
{
    public class AnimalDragData
    {
        public SlotKind Kind;
        public int Index;
    }

    /// <summary>Слот инвентаря, боевой слот или резерв уникального. Клик — выбор, drag&drop — перемещение.</summary>
    public class AnimalSlotView : MonoBehaviour, IUiDraggable, IUiDropTarget
    {
        [System.NonSerialized] public FarmScreen Screen;
        public SlotKind Kind;
        public int Index;

        Image _frame;
        Image _body;
        Text _name;
        Text _info;
        Text _empty;
        AnimalInstance _animal;

        public static AnimalSlotView Create(FarmScreen screen, RectTransform parent, SlotKind kind, int index,
                                           float x, float y, float size)
        {
            var root = UiKit.Rect(parent, kind + "Slot" + index, x, y, size, size);
            var view = root.gameObject.AddComponent<AnimalSlotView>();
            view.Screen = screen;
            view.Kind = kind;
            view.Index = index;

            view._frame = UiKit.Img(root, "Frame", 0f, 0f, size, size, UiTheme.Locked);

            var inner = UiKit.Rect(root, "Body", 5f, 5f, size - 10f, size - 10f);
            view._body = inner.gameObject.AddComponent<Image>();
            view._body.sprite = UiKit.Rounded;
            view._body.type = Image.Type.Sliced;
            view._body.color = UiTheme.BgSoft;
            view._body.raycastTarget = false;

            view._name = UiKit.Label(root, "Name", "", 8f, 12f, size - 16f, 44f, 15, UiTheme.Text,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            view._info = UiKit.Label(root, "Info", "", 6f, size - 44f, size - 12f, 36f, 13, UiTheme.Text,
                TextAnchor.MiddleCenter);
            view._empty = UiKit.Label(root, "Empty", "+", 6f, 0f, size - 12f, size, 38, UiTheme.Locked,
                TextAnchor.MiddleCenter, FontStyle.Bold);

            var hit = root.gameObject.AddComponent<UiInteractive>();
            hit.Click = delegate { screen.SelectSlot(view); };
            hit.Draggable = view;
            hit.DropTarget = view;
            return view;
        }

        public void Refresh(AnimalInstance animal, bool selected, bool locked = false)
        {
            _animal = animal;
            bool has = animal != null;
            bool reservedEmpty = Kind == SlotKind.Unique && !has;

            _name.gameObject.SetActive(has);
            _info.gameObject.SetActive(has);

            if (locked)
            {
                _frame.color = UiTheme.Locked;
                _body.color = UiTheme.Hex("#14181F");
                _empty.gameObject.SetActive(true);
                _empty.color = UiTheme.Muted;
                _empty.fontSize = 14;
                _empty.text = "<color=#8695A8><b>ЗАКРЫТО</b></color>\n<color=#5C6675>СТОЙЛО</color>";
                _name.gameObject.SetActive(false);
                _info.gameObject.SetActive(false);
                return;
            }

            if (reservedEmpty)
            {
                // Красная рамка = зарезервировано под уникального, но он ещё не получен.
                _frame.color = selected ? UiTheme.Accent : UiTheme.ReservedFrame;
                _body.color = UiTheme.ReservedBody;
                _empty.gameObject.SetActive(true);
                _empty.color = UiTheme.ReservedText;
                _empty.fontSize = 14;
                _empty.text = "<color=#E05A55><b>" + UniqueName() + "</b></color>\n" +
                              "<color=#8695A8>" + UniqueHint() + "</color>";
                return;
            }

            _empty.gameObject.SetActive(!has);

            Color frameColor;
            if (selected) frameColor = UiTheme.Accent;
            else if (!has) frameColor = UiTheme.Locked;
            else if (animal.Def.IsUnique) frameColor = UiTheme.Unique;
            else frameColor = UiTheme.Alpha(animal.Def.Color, 0.9f);

            _frame.color = frameColor;
            if (!has)
            {
                _body.color = UiTheme.BgSoft;
                _empty.text = "+";
                _empty.color = UiTheme.Locked;
                _empty.fontSize = 38;
                return;
            }

            Color bodyColor = Color.Lerp(animal.Def.Color, UiTheme.Bg, 0.18f);
            if (animal.Def.IsUnique) bodyColor = Color.Lerp(UiTheme.Unique, UiTheme.Bg, 0.62f);
            if (!animal.IsAlive) bodyColor = Color.Lerp(UiTheme.Bad, UiTheme.Bg, 0.6f);
            _body.color = bodyColor;

            _name.text = animal.Def.Name;
            _info.text = "ур." + animal.Level + (animal.IsAlive
                ? "  " + Mathf.CeilToInt(animal.CurrentHP) + "/" + Mathf.RoundToInt(animal.Stats.health)
                : "  мёртв");
        }

        string UniqueName()
        {
            var def = AnimalDatabase.Get(PlayerProfile.UniqueOrder[Index]);
            return def != null ? def.Name : "?";
        }

        string UniqueHint()
        {
            return PlayerProfile.UniqueHints[Index];
        }

        // --- Drag & drop ---

        public object DragPayload
        {
            get
            {
                if (_animal == null) return null;
                return new AnimalDragData { Kind = Kind, Index = Index };
            }
        }

        public Sprite DragIcon { get { return UiKit.Rounded; } }

        public Color DragColor
        {
            get { return _animal != null ? _animal.Def.Color : UiTheme.Card; }
        }

        public string DragLabel
        {
            get { return _animal != null ? _animal.Def.Name : ""; }
        }

        public bool CanAccept(object payload)
        {
            var data = payload as AnimalDragData;
            if (data == null) return false;
            return Screen != null && Screen.Game != null &&
                   Screen.Game.Profile.CanDrop(new SlotRef(data.Kind, data.Index), new SlotRef(Kind, Index));
        }

        public void Accept(object payload)
        {
            var data = payload as AnimalDragData;
            if (data == null) return;
            Screen.HandleDrop(this, data);
        }
    }
}
