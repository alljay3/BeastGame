using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AnimalArena
{
    public interface IUiDraggable
    {
        object DragPayload { get; }
        Sprite DragIcon { get; }
        Color DragColor { get; }
        string DragLabel { get; }
    }

    public interface IUiDropTarget
    {
        bool CanAccept(object payload);
        void Accept(object payload);
    }

    /// <summary>
    /// Кликабельная/перетаскиваемая область. UI собирается кодом, поэтому вместо
    /// uGUI-событий используется простой ручной хит-тест (см. UiPointer).
    /// </summary>
    public class UiInteractive : MonoBehaviour
    {
        public Action Click;
        public Action HoverEnter;
        public Action HoverExit;
        public Func<bool> Enabled;
        public IUiDraggable Draggable;
        public IUiDropTarget DropTarget;
        /// <summary>Идентификатор для обучения (см. <see cref="Tutorial"/>). Пусто — элемент не размечен.</summary>
        public string TutorialId;

        static readonly List<UiInteractive> Registered = new List<UiInteractive>();
        RectTransform _rect;

        public bool IsEnabled
        {
            get { return isActiveAndEnabled && (Enabled == null || Enabled()); }
        }

        void Awake()
        {
            _rect = transform as RectTransform;
        }

        void OnEnable()
        {
            if (!Registered.Contains(this)) Registered.Add(this);
        }

        void OnDisable()
        {
            Registered.Remove(this);
        }

        public static UiInteractive Hit(Vector2 screenPoint, UiInteractive exclude)
        {
            for (int i = Registered.Count - 1; i >= 0; i--)
            {
                var target = Registered[i];
                if (target == null)
                {
                    Registered.RemoveAt(i);
                    continue;
                }
                if (target == exclude) continue;
                if (!target.isActiveAndEnabled) continue;

                if (target._rect == null) target._rect = target.transform as RectTransform;
                if (target._rect == null) continue;

                if (!RectTransformUtility.RectangleContainsScreenPoint(target._rect, screenPoint, null)) continue;

                // Во время обучения всё, что не является текущей целью, не реагирует на ввод.
                if (Tutorial.Blocks(target)) return null;

                return target;
            }
            return null;
        }
    }

    /// <summary>Ручной ввод указателя: клики + drag&drop без EventSystem.</summary>
    public class UiPointer : MonoBehaviour
    {
        public RectTransform DragLayer;

        UiInteractive _pressed;
        UiInteractive _hovered;
        Vector2 _pressPosition;
        bool _dragging;
        object _payload;
        Image _ghost;
        RectTransform _ghostRect;

        void Update()
        {
            // Во время рекламы не даём кликать по игре под рекламным окном.
            if (Ads.IsShowing)
            {
                if (_dragging) CancelDrag();
                _pressed = null;
                SetHovered(null);
                return;
            }

            Pointer pointer = Pointer.current;
            if (pointer == null)
            {
                if (_dragging) CancelDrag();
                SetHovered(null);
                return;
            }

            Vector2 position = pointer.position.ReadValue();
            bool pressed = pointer.press.wasPressedThisFrame;
            bool released = pointer.press.wasReleasedThisFrame;

            UpdateHover(position);

            if (pressed)
            {
                Sfx.UnlockMusic();
                _pressPosition = position;
                _pressed = UiInteractive.Hit(position, null);
                if (_pressed != null && !_pressed.IsEnabled) _pressed = null;
            }

            if (_pressed != null && !_dragging && _pressed.IsEnabled && _pressed.Draggable != null)
            {
                if ((position - _pressPosition).sqrMagnitude > 144f) StartDrag(_pressed);
            }

            if (_dragging) UpdateGhost(position);

            if (released)
            {
                if (_dragging) EndDrag(position);
                else if (_pressed != null && _pressed.IsEnabled)
                {
                    var hit = UiInteractive.Hit(position, null);
                    if (hit == _pressed && _pressed.Click != null)
                    {
                        Sfx.PlayClick();
                        _pressed.Click();
                    }
                }
                _pressed = null;
            }
            else if (!pointer.press.isPressed)
            {
                if (_dragging) CancelDrag();
                _pressed = null;
            }
        }

        void UpdateHover(Vector2 screenPosition)
        {
            var hit = UiInteractive.Hit(screenPosition, null);
            SetHovered(hit);
        }

        void SetHovered(UiInteractive target)
        {
            if (_hovered == target) return;

            if (_hovered != null && _hovered.HoverExit != null) _hovered.HoverExit();
            _hovered = target;
            if (_hovered != null && _hovered.HoverEnter != null) _hovered.HoverEnter();
        }

        void StartDrag(UiInteractive source)
        {
            if (source == null || source.Draggable == null) return;
            object payload = source.Draggable.DragPayload;
            if (payload == null) return;

            _dragging = true;
            _payload = payload;

            _ghost = UiKit.Img(DragLayer, "DragGhost", 0f, 0f, 150f, 150f, source.Draggable.DragColor, true);
            _ghostRect = _ghost.rectTransform;
            _ghostRect.anchorMin = new Vector2(0.5f, 0.5f);
            _ghostRect.anchorMax = new Vector2(0.5f, 0.5f);
            _ghostRect.pivot = new Vector2(0.5f, 0.5f);
            _ghost.color = UiTheme.Alpha(source.Draggable.DragColor, 0.92f);

            UiKit.Label(_ghost.transform, "GhostLabel", source.Draggable.DragLabel,
                8f, 8f, 134f, 134f, 20, UiTheme.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        void UpdateGhost(Vector2 screenPosition)
        {
            if (_ghostRect == null) return;
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(DragLayer, screenPosition, null, out local);
            _ghostRect.anchoredPosition = local;
        }

        void EndDrag(Vector2 screenPosition)
        {
            var target = UiInteractive.Hit(screenPosition, _pressed);
            if (target != null && target.DropTarget != null && target.DropTarget.CanAccept(_payload))
            {
                target.DropTarget.Accept(_payload);
            }
            CancelDrag();
        }

        void CancelDrag()
        {
            _dragging = false;
            _payload = null;
            if (_ghost != null)
            {
                Destroy(_ghost.gameObject);
                _ghost = null;
                _ghostRect = null;
            }
        }
    }
}
