// -----------------------------------------------------------------------------
// SwarmControlCenterWindow.Fields.cs
//
// Copyright (c) [2026] Skulmovski Studio. All rights reserved.
// [Skulmovski Studio / https://skulmovski.studio/]
//
// Redistribution or resale outside of its original distribution channel is
// not permitted without written permission from Skulmovski Studio.
// -----------------------------------------------------------------------------

#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using SkulmovskiStudio.VFX_Boids.Swarm_Lite.Editor.MeshTools;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.VFX;
using Object = UnityEngine.Object;
using SwarmSystem = SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm.SwarmSystem;

namespace SkulmovskiStudio.VFX_Boids.Swarm_Lite.Editor.ControlCenter
{
    public sealed partial class SwarmControlCenterWindow
    {
        private VisualElement Field(VisualElement parent, string name, string label = null)
        {
            var property = _settings.FindProperty(name);

            if (property == null)
                return new VisualElement();

            var block = Element(parent, "swarm-field-block");
            var row = Element(block, "swarm-field-row");

            row.RegisterCallback<TooltipEvent>(evt => evt.StopImmediatePropagation(), TrickleDown.TrickleDown);
            Text(row, label ?? property.displayName, "swarm-field-label");
            var input = CreatePropertyInput(property, name);

            input.AddToClassList("swarm-input");
            row.Add(input);

            if (property.propertyType != SerializedPropertyType.Enum && input is IBindable bindable)
            {
                bindable.bindingPath = name;
                input.Bind(_settings);
            }

            if (name == "sourceMesh")
                input.RegisterCallback<ChangeEvent<Object>>(_ =>
                    SwarmMeshOrientationEditorUtility.QueueSync(controller));

            AddHint(block, name);
            return block;
        }

        private VisualElement CreatePropertyInput(SerializedProperty property, string name)
        {
            VisualElement input;

            switch (property.propertyType)
            {
                case SerializedPropertyType.Boolean:
                    input = new Toggle();
                    input.AddToClassList("swarm-toggle");
                    break;
                case SerializedPropertyType.Integer:
                    input = NumericInput(property, name, true);
                    break;
                case SerializedPropertyType.Float:
                    input = NumericInput(property, name, false);
                    break;
                case SerializedPropertyType.Vector3:
                    input = VectorInput(property);
                    break;
                case SerializedPropertyType.ObjectReference:
                    var info = typeof(SwarmSystem).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
                    input = new ObjectField
                    {
                        objectType = info?.FieldType ?? typeof(Object),
                        allowSceneObjects = !EditorUtility.IsPersistent(controller)
                    };
                    break;
                case SerializedPropertyType.Enum:
                    var dropdown = CreateEnumDropdown(property, name);
                    input = dropdown.Element;
                    ClosePopups.Add(dropdown.Close);
                    _refresh.Add(() => dropdown.SetValueWithoutNotify(_settings.FindProperty(name).enumValueIndex));
                    break;
                default:
                    input = new PropertyField(property, "");
                    break;
            }

            return input;
        }

        private SwarmStyledDropdown<int> CreateEnumDropdown(SerializedProperty property, string name)
        {
            var labels = property.enumDisplayNames;
            var dropdown = new SwarmStyledDropdown<int>(
                _root,
                Enumerable.Range(0, labels.Length),
                property.enumValueIndex,
                index => index >= 0 && index < labels.Length ? labels[index] : "",
                index =>
                {
                    if (controller == null)
                        return;

                    _settings.Update();
                    _settings.FindProperty(name).enumValueIndex = index;
                    _settings.ApplyModifiedProperties();

                    if (IsMeshAxisProperty(name))
                        SwarmMeshOrientationEditorUtility.QueueSync(controller);

                    UpdateStatus();
                }
            );

            return dropdown;
        }

        private static VisualElement VectorInput(SerializedProperty property)
        {
            var vector = new VisualElement();

            vector.AddToClassList("swarm-vector");

            foreach (var axis in new[]
                     {
                         "x",
                         "y",
                         "z"
                     }
                    )
            {
                AddVectorAxis(vector, property, axis);
            }

            return vector;
        }

        private static void AddVectorAxis(VisualElement vector, SerializedProperty property, string axis)
        {
            var field = new FloatField(axis.ToUpperInvariant())
            {
                isDelayed = true
            };

            field.RegisterValueChangedCallback(evt =>
            {
                var value = float.IsNaN(evt.newValue) || float.IsInfinity(evt.newValue)
                    ? evt.previousValue
                    : evt.newValue;

                if (property.name == "boundsSize")
                    value = Mathf.Max(0.01f, value);

                if (value.Equals(evt.newValue))
                    return;

                evt.StopImmediatePropagation();
                field.value = value;
            });
            field.AddToClassList("swarm-vector-axis");
            field.EnableInClassList("swarm-vector-axis--first", axis == "x");
            vector.Add(field);
            field.BindProperty(property.FindPropertyRelative(axis));
        }

        private VisualElement NumericInput(SerializedProperty property, string name, bool integer)
        {
            NumericLimits(name, out var min, out var max);

            if (float.IsNegativeInfinity(min) || float.IsPositiveInfinity(max))
                return integer ? (VisualElement)IntegerInput(name) : FloatInput(name);

            var row = new VisualElement();

            row.AddToClassList("swarm-range");
            Text(row, min.ToString("0.###"), "swarm-range-endpoint");

            if (integer)
            {
                AddIntegerRangeSlider(row, property, min, max);
            }
            else
            {
                AddFloatRangeSlider(row, property, min, max);
            }

            Text(row, max.ToString("0.###"), "swarm-range-endpoint");

            var number = integer ? (VisualElement)IntegerInput(name) : FloatInput(name);

            number.AddToClassList("swarm-range-number");
            row.Add(number);
            ((IBindable)number).bindingPath = name;
            number.Bind(_settings);

            return row;
        }

        private void AddIntegerRangeSlider(VisualElement row, SerializedProperty property, float min, float max)
        {
            var slider = new SliderInt(Mathf.CeilToInt(min), Mathf.FloorToInt(max));

            slider.AddToClassList("swarm-range-slider");
            row.Add(slider);
            slider.BindProperty(property);
            AddSliderFill(slider, () => Mathf.InverseLerp(min, max, slider.value));
        }

        private void AddFloatRangeSlider(VisualElement row, SerializedProperty property, float min, float max)
        {
            var slider = new Slider(min, max);

            slider.AddToClassList("swarm-range-slider");
            row.Add(slider);
            slider.BindProperty(property);
            AddSliderFill(slider, () => Mathf.InverseLerp(min, max, slider.value));
        }

        private void AddSliderFill(VisualElement slider, Func<float> progress)
        {
            var surface = new VisualElement
            {
                pickingMode = PickingMode.Ignore
            };

            surface.AddToClassList("swarm-slider-surface");
            slider.hierarchy.Add(surface);

            var rail = Element(surface, "swarm-slider-rail");

            rail.pickingMode = PickingMode.Ignore;

            var fill = Element(rail, "swarm-slider-fill");

            fill.pickingMode = PickingMode.Ignore;

            var thumb = Element(rail, "swarm-slider-thumb");

            thumb.pickingMode = PickingMode.Ignore;

            slider.RegisterCallback<ChangeEvent<float>>(_ => Update());
            slider.RegisterCallback<ChangeEvent<int>>(_ => Update());
            _refresh.Add(Update);
            Update();
            return;

            void Update()
            {
                var position1 = Length.Percent(Mathf.Clamp01(progress()) * 100f);

                fill.style.width = position1;
                thumb.style.left = position1;
            }
        }

        private static void NumericLimits(string name, out float min, out float max)
        {
            var info = typeof(SwarmSystem).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            var range = info?.GetCustomAttribute<RangeAttribute>();
            var minimum = info?.GetCustomAttribute<MinAttribute>();

            min = range?.min ?? (minimum?.min ?? float.NegativeInfinity);
            max = range?.max ?? float.PositiveInfinity;
        }

        private static FloatField FloatInput(string name)
        {
            NumericLimits(name, out var min, out var max);

            var field = new FloatField
            {
                isDelayed = true
            };

            field.RegisterValueChangedCallback(evt =>
            {
                var value = float.IsNaN(evt.newValue) || float.IsInfinity(evt.newValue)
                    ? evt.previousValue
                    : Mathf.Clamp(evt.newValue, min, max);

                if (value.Equals(evt.newValue))
                    return;

                evt.StopImmediatePropagation();
                field.value = value;
            });

            return field;
        }

        private static IntegerField IntegerInput(string name)
        {
            NumericLimits(name, out var min, out var max);

            var field = new IntegerField
            {
                isDelayed = true
            };

            field.RegisterValueChangedCallback(evt =>
            {
                var value = evt.newValue;

                if (!float.IsNegativeInfinity(min))
                    value = Mathf.Max(value, Mathf.CeilToInt(min));

                if (!float.IsPositiveInfinity(max))
                    value = Mathf.Min(value, Mathf.FloorToInt(max));

                if (value == evt.newValue)
                    return;

                evt.StopImmediatePropagation();
                field.value = value;
            });

            return field;
        }

        private bool Bool(string name1) => _settings.FindProperty(name1).boolValue;
        private int EnumIndex(string name1) => _settings.FindProperty(name1).enumValueIndex;
        private Object Reference(string name1) => _settings.FindProperty(name1).objectReferenceValue;

        private bool SupportsMesh() =>
            Reference("visualEffect") is VisualEffect vfx && vfx &&
            vfx.visualEffectAsset && vfx.HasMesh(Shader.PropertyToID("Mesh"));

        private static bool IsMeshAxisProperty(string name) => name is "meshForwardAxis" or "meshUpAxis";
    }
}
#endif
