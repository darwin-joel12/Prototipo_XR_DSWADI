// -----------------------------------------------------------------------------
// SwarmControlCenterWindow.UI.cs
//
// Copyright (c) [2026] Skulmovski Studio. All rights reserved.
// [Skulmovski Studio / https://skulmovski.studio/]
//
// Redistribution or resale outside of its original distribution channel is
// not permitted without written permission from Skulmovski Studio.
// -----------------------------------------------------------------------------

#if UNITY_EDITOR
using System;
using SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm.Utilities;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace SkulmovskiStudio.VFX_Boids.Swarm_Lite.Editor.ControlCenter
{
    public sealed partial class SwarmControlCenterWindow
    {
        private void InfoRows(VisualElement parent, params (string Title, Func<string> Value)[] rows)
        {
            foreach (var row in rows)
                Info(parent, row.Title, row.Value);
        }

        private void LabeledFields(VisualElement parent, params (string Name, string Label)[] fields)
        {
            foreach (var field in fields)
                Field(parent, field.Name, field.Label);
        }

        private void EnumActions<T>(VisualElement parent, Action<T> create, Func<bool> canCreate) where T : Enum
        {
            foreach (T value in Enum.GetValues(typeof(T)))
            {
                var captured = value;
                var button = ActionButton(parent, value.ToString(), () => create(captured));

                _refresh.Add(() => button.SetEnabled(canCreate()));
            }
        }

        private VisualElement Section(string title, string description = null, bool open = true)
        {
            var key = "Swarm.Center." + activeTab + "." + title;

            var foldout = new Foldout
            {
                text = title,
                value = SessionState.GetBool(key, open)
            };

            foldout.AddToClassList("swarm-ui-settings-foldout");
            foldout.RegisterValueChangedCallback(evt =>
            {
                if (evt.target == foldout)
                    SessionState.SetBool(key, evt.newValue);
            });

            _content.Add(foldout);

            if (!string.IsNullOrEmpty(description))
                Note(foldout, description);

            return foldout;
        }

        private void Fields(VisualElement parent, params string[] names)
        {
            foreach (var name1 in names)
                Field(parent, name1);
        }

        private void When(VisualElement element, Func<bool> predicate)
        {
            _refresh.Add(Update);
            Update();
            return;

            void Update() => element.style.display = predicate() ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private Button ActionButton(VisualElement parent, string text, Action action, bool primary = false)
        {
            var button = new Button(() =>
            {
                if (controller)
                    action();
            })
            {
                text = text
            };

            button.AddToClassList("swarm-ui-action-button");

            if (primary)
                button.AddToClassList("swarm-ui-action-button--primary");

            parent.Add(button);
            return button;
        }

        private static void Note(VisualElement parent, string text) =>
            Text(parent, text, "swarm-ui-settings-note", "swarm-note");

        private VisualElement Icon(VisualElement parent, string className, string file)
        {
            var icon = Element(parent, className);

            icon.style.backgroundImage =
                new StyleBackground(
                    AssetDatabase.LoadAssetAtPath<Texture2D>(_uiPath + SwarmPaths.TexturesFolder + file));
            icon.pickingMode = PickingMode.Ignore;

            return icon;
        }

        private static VisualElement Element(VisualElement parent, params string[] classes)
        {
            var element = new VisualElement();

            foreach (var value in classes)
                element.AddToClassList(value);

            parent.Add(element);
            return element;
        }

        private static Label Text(VisualElement parent, string text, params string[] classes)
        {
            var label = new Label(text);

            foreach (var value in classes)
                label.AddToClassList(value);

            parent.Add(label);
            return label;
        }
    }
}
#endif
