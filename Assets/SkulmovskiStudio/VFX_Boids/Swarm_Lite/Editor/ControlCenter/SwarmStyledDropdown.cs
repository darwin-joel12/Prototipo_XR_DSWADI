// -----------------------------------------------------------------------------
// SwarmStyledDropdown.cs
//
// Copyright (c) [2026] Skulmovski Studio. All rights reserved.
// [Skulmovski Studio / https://skulmovski.studio/]
//
// Redistribution or resale outside of its original distribution channel is
// not permitted without written permission from Skulmovski Studio.
// -----------------------------------------------------------------------------

#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace SkulmovskiStudio.VFX_Boids.Swarm_Lite.Editor.ControlCenter
{
    internal static class SwarmStyledDropdownPopupRegistry
    {
        private static readonly Dictionary<VisualElement, Action> CloseByRoot = new();

        public static void Register(VisualElement root, Action close)
        {
            if (root == null || close == null)
                return;

            if (CloseByRoot.TryGetValue(root, out var current) && current != close)
                current?.Invoke();

            CloseByRoot[root] = close;
        }

        public static void Unregister(VisualElement root, Action close)
        {
            if (root == null || close == null)
                return;

            if (CloseByRoot.TryGetValue(root, out var current) && current == close)
                CloseByRoot.Remove(root);
        }
    }

    internal sealed class SwarmStyledDropdown<T>
    {
        public const string Version = "1.2.3";
        private readonly VisualElement _root;
        private readonly List<T> _values;
        private readonly Func<T, string> _format;
        private readonly Action<T> _onChanged;
        private VisualElement _popup;
        private EventCallback<PointerDownEvent> _closeHandler;

        public VisualElement Element { get; }

        private Label Label { get; }

        private T Value { get; set; }

        public SwarmStyledDropdown(VisualElement root, IEnumerable<T> values, T initialValue, Func<T, string> format,
            Action<T> onChanged = null, string tooltip = null)
        {
            _root = root ?? throw new ArgumentNullException(nameof(root));
            _values = values != null ? new List<T>(values) : throw new ArgumentNullException(nameof(values));
            _format = format ?? (value => value is null ? string.Empty : value.ToString());
            _onChanged = onChanged;
            Value = initialValue;
            Element = new VisualElement();
            Element.AddToClassList("swarm-ui-dropdown");

            if (!string.IsNullOrEmpty(tooltip))
                Element.tooltip = tooltip;

            Label = new Label(_format(Value));
            Label.AddToClassList("swarm-ui-dropdown-label");
            Element.Add(Label);

            var chevron = new VisualElement();

            chevron.AddToClassList("swarm-ui-dropdown-chevron");
            Element.Add(chevron);
            Element.RegisterCallback<ClickEvent>(_ =>
            {
                if (Element.enabledSelf)
                    Show();
            });
            Element.focusable = true;
            Element.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.keyCode is KeyCode.Return or KeyCode.Space)
                {
                    Show();
                    evt.StopPropagation();
                }
                else if (evt.keyCode == KeyCode.Escape)
                    Close();
            });
        }

        public void SetValueWithoutNotify(T value)
        {
            Value = value;
            Label.text = _format(value);
        }

        public void SetEnabled(bool enabled)
        {
            Element.SetEnabled(enabled);

            if (!enabled)
                Close();
        }

        private void Show()
        {
            Close();
            SwarmStyledDropdownPopupRegistry.Register(_root, Close);
            var popup = BuildPopupContent();

            PositionPopup(popup);

            RegisterOutsideClickHandler();
        }

        private VisualElement BuildPopupContent()
        {
            var popup = new VisualElement();

            popup.AddToClassList("swarm-ui-dropdown-popup");
            var options = new ScrollView(ScrollViewMode.Vertical);

            options.style.maxHeight = 280;
            popup.Add(options);
            var comparer = EqualityComparer<T>.Default;

            foreach (var value in _values)
            {
                AddPopupOption(options, comparer, value);
            }

            return popup;
        }

        private void AddPopupOption(ScrollView options, EqualityComparer<T> comparer, T value)
        {
            var captured = value;
            var item = new Label(_format(value));

            item.AddToClassList("swarm-ui-dropdown-popup-item");
            var selected = comparer.Equals(Value, value);

            item.EnableInClassList("swarm-ui-dropdown-popup-item--selected", selected);
            item.RegisterCallback<ClickEvent>(_ =>
            {
                SetValueWithoutNotify(captured);
                Close();
                _onChanged?.Invoke(captured);
            });
            options.Add(item);
        }

        private void PositionPopup(VisualElement popup)
        {
            _root.Add(popup);
            popup.style.position = Position.Absolute;
            var anchorBoundsInRoot = _root.WorldToLocal(Element.worldBound);

            popup.style.left = anchorBoundsInRoot.x;
            var desiredHeight = Mathf.Min(_values.Count * 26f + 10f, 290f);
            var availableBelow = _root.layout.height - anchorBoundsInRoot.yMax - 8;

            popup.style.top = availableBelow >= desiredHeight
                ? anchorBoundsInRoot.yMax + 2
                : Mathf.Max(8, anchorBoundsInRoot.yMin - desiredHeight);
            popup.style.width = anchorBoundsInRoot.width;
            _popup = popup;
        }

        private void RegisterOutsideClickHandler()
        {
            _closeHandler = evt =>
            {
                if (_popup == null)
                    return;

                if (IsPointerInsideDropdown(evt))
                    return;

                Close();
            };
            _root.RegisterCallback(_closeHandler, TrickleDown.TrickleDown);
        }

        public void Close()
        {
            SwarmStyledDropdownPopupRegistry.Unregister(_root, Close);

            if (_popup != null)
            {
                _popup.RemoveFromHierarchy();
                _popup = null;
            }

            if (_closeHandler == null)
                return;

            _root.UnregisterCallback(_closeHandler, TrickleDown.TrickleDown);
            _closeHandler = null;
        }

        private bool IsPointerInsideDropdown(PointerDownEvent evt) =>
            evt.target is VisualElement target && (_popup.Contains(target) || Element.Contains(target));
    }
}
#endif
