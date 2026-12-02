// -----------------------------------------------------------------------------
// SwarmPrototypeEditor.cs
//
// Copyright (c) [2026] Skulmovski Studio. All rights reserved.
// [Skulmovski Studio / https://skulmovski.studio/]
//
// Redistribution or resale outside of its original distribution channel is
// not permitted without written permission from Skulmovski Studio.
// -----------------------------------------------------------------------------

#if UNITY_EDITOR
using System;
using SkulmovskiStudio.VFX_Boids.Swarm_Lite.Editor.MeshTools;
using SkulmovskiStudio.VFX_Boids.Swarm_Lite.Editor.Presets;
using SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Presets;
using UnityEditor;
using UnityEngine;
using SwarmControlCenterWindow = SkulmovskiStudio.VFX_Boids.Swarm_Lite.Editor.ControlCenter.SwarmControlCenterWindow;
using SwarmSystem = SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm.SwarmSystem;

namespace SkulmovskiStudio.VFX_Boids.Swarm_Lite.Editor.Inspectors
{
    [CustomEditor(typeof(SwarmSystem))]
    public sealed partial class SwarmPrototypeEditor : UnityEditor.Editor
    {
        private const string FoldoutStatePrefix = "SkulmovskiStudio.Swarm.PrototypeInspector.";
        private SerializedProperty _presetProperty;
        private bool _presetExpanded;
        private bool _referencesExpanded;
        private bool _meshOrientationExpanded;
        private bool _populationExpanded;
        private bool _spawnExpanded;
        private bool _lifecycleExpanded;
        private bool _boidSettingsExpanded;
        private bool _flockingExpanded;
        private bool _wanderExpanded;
        private bool _motionResponseExpanded;
        private bool _obstacleAvoidanceExpanded;
        private bool _boundsExpanded;
        private bool _debugExpanded;
        private bool _additionalExpanded;

        private enum PresetAction
        {
            None,
            Apply,
            SaveAs,
            Reset
        }

        private static void DrawControlCenterButton(SwarmSystem controller)
        {
            EditorGUILayout.Space(15);
            var previousBackground = GUI.backgroundColor;

            try
            {
                GUI.backgroundColor = EditorGUIUtility.isProSkin
                    ? new Color(0.35f, 0.8f, 0.5f)
                    : new Color(0.55f, 0.85f, 0.65f);

                var style = new GUIStyle(GUI.skin.button)
                {
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };

                if (GUILayout.Button("Open in Swarm Control Center · Lite Edition", style, GUILayout.Height(30)))
                    SwarmControlCenterWindow.Open(controller);
            }
            finally
            {
                GUI.backgroundColor = previousBackground;
            }

            EditorGUILayout.Space(15);
        }

        private void OnEnable()
        {
            serializedObject.Update();

            _presetProperty = serializedObject.FindProperty("preset");
            _presetExpanded = GetFoldout("Preset", true);
            _referencesExpanded = GetFoldout("References", true);
            _meshOrientationExpanded = GetFoldout("MeshOrientation", true);

            if (target is SwarmSystem meshController)
                SwarmMeshOrientationEditorUtility.QueueSync(meshController);

            _populationExpanded = GetFoldout("Population", true);
            _spawnExpanded = GetFoldout("Spawn", true);
            _lifecycleExpanded = GetFoldout("Lifecycle", false);
            _boidSettingsExpanded = GetFoldout("BoidSettings", true);
            _flockingExpanded = GetFoldout("Flocking", true);
            _wanderExpanded = GetFoldout("Wander", true);
            _motionResponseExpanded = GetFoldout("MotionResponse", true);
            _obstacleAvoidanceExpanded = GetFoldout("ObstacleAvoidance", false);
            _boundsExpanded = GetFoldout("Bounds", false);
            _debugExpanded = GetFoldout("Debug", false);
            _additionalExpanded = GetFoldout("Additional", false);
        }

        public override void OnInspectorGUI()
        {
            var controller = (SwarmSystem)target;
            serializedObject.Update();
            DrawControlCenterButton(controller);
            DrawScriptReference();

            var action = DrawMovementPreset();

            DrawReferences();

            var meshSettingsChanged = false;
            var regenerateMesh = false;
            DrawMeshOrientation(controller, ref meshSettingsChanged, ref regenerateMesh);

            DrawControllerSections();
            serializedObject.ApplyModifiedProperties();

            if (meshSettingsChanged || regenerateMesh)
                SwarmMeshOrientationEditorUtility.QueueSync(controller, regenerateMesh);

            QueuePresetAction(controller, action);
        }

        private void DrawBoidSettings()
        {
            using (new EditorGUI.IndentLevelScope())
            {
                DrawFieldGroup("Flocking", ref _flockingExpanded, "Flocking", FlockingFields,
                    true);
                DrawFieldGroup("Wander", ref _wanderExpanded, "Wander", WanderFields, true);
                DrawFieldGroup("MotionResponse", ref _motionResponseExpanded, "Motion Response",
                    MotionResponseFields,
                    true);
                DrawFieldGroup("ObstacleAvoidance", ref _obstacleAvoidanceExpanded, "Obstacle Avoidance",
                    ObstacleAvoidanceFields, true);
            }
        }

        private PresetAction DrawPresetControls()
        {
            if (_presetProperty != null)
                EditorGUILayout.PropertyField(_presetProperty, new GUIContent("Swarm Preset"));

            var selected = _presetProperty != null ? _presetProperty.objectReferenceValue as SwarmPresetAsset : null;
            var action = PresetAction.None;

            EditorGUILayout.Space(2.0f);

            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(selected == null || !selected.IsValid))
                    if (GUILayout.Button("Apply"))
                        action = PresetAction.Apply;

                if (GUILayout.Button("Save As..."))
                    action = PresetAction.SaveAs;

                if (GUILayout.Button("Reset"))
                    action = PresetAction.Reset;
            }

            if (selected && !selected.IsValid)
                EditorGUILayout.HelpBox(selected.ImportError, MessageType.Error);

            return action;
        }

        private static bool DrawFoldout(string key, bool expanded, string label, bool nested = false)
        {
            EditorGUILayout.Space(nested ? 2.0f : 5.0f);
            var next = EditorGUILayout.Foldout(expanded, label, true,
                nested ? EditorStyles.foldout : EditorStyles.foldoutHeader);

            if (next != expanded)
                SessionState.SetBool(FoldoutStatePrefix + key, next);

            return next;
        }

        private static bool GetFoldout(string key, bool defaultValue) =>
            SessionState.GetBool(FoldoutStatePrefix + key, defaultValue);

        private void DrawScriptReference()
        {
            var script = serializedObject.FindProperty("m_Script");

            if (script != null)
                using (new EditorGUI.DisabledScope(true))
                    EditorGUILayout.PropertyField(script);
        }

        private PresetAction DrawMovementPreset()
        {
            var action = PresetAction.None;

            _presetExpanded = DrawFoldout("Preset", _presetExpanded, "Movement Preset");

            if (_presetExpanded)
                using (new EditorGUI.IndentLevelScope())
                    action = DrawPresetControls();

            return action;
        }

        private void DrawReferences()
        {
            _referencesExpanded = DrawFoldout("References", _referencesExpanded, "References");

            if (_referencesExpanded)
            {
                using (new EditorGUI.IndentLevelScope())
                {
                    using (new EditorGUI.DisabledScope(true))
                        DrawField("boidsCompute", "Compute Shader (Automatic)");

                    DrawField("visualEffect", "Visual Effect");
                    DrawField("world", "World");
                    DrawField("playOnEnable", "Play On Enable");
                }
            }
        }

        private void DrawControllerSections()
        {
            DrawFieldGroup("Population", ref _populationExpanded, "Population", PopulationFields,
                false);

            _spawnExpanded = DrawFoldout("Spawn", _spawnExpanded, "Spawn System");

            if (_spawnExpanded)
                DrawSpawnFields();

            _boidSettingsExpanded = DrawFoldout("BoidSettings", _boidSettingsExpanded, "Boid Settings");

            if (_boidSettingsExpanded)
                DrawBoidSettings();

            _lifecycleExpanded = DrawFoldout("Lifecycle", _lifecycleExpanded, "GPU Lifecycle");

            if (_lifecycleExpanded)
                DrawLifecycleFields();

            _boundsExpanded = DrawFoldout("Bounds", _boundsExpanded, "Habitat Volume");

            if (_boundsExpanded)
                DrawVolumeFields();

            DrawFieldGroup("Debug", ref _debugExpanded, "Debug", DebugFields, false);

            if (HasAdditionalFields())
            {
                _additionalExpanded = DrawFoldout("Additional", _additionalExpanded, "Additional Settings");

                if (_additionalExpanded)
                    using (new EditorGUI.IndentLevelScope())
                        DrawAdditionalFields();
            }
        }

        private static void QueuePresetAction(SwarmSystem controller, PresetAction action)
        {
            if (action != PresetAction.None)
            {
                var requested = action;
                EditorApplication.delayCall += () => ApplyRequestedPreset(controller, requested);
                GUIUtility.ExitGUI();
            }
        }

        private static void ApplyRequestedPreset(SwarmSystem controller, PresetAction requested)
        {
            if (!controller)
                return;

            switch (requested)
            {
                case PresetAction.Apply:
                    if (!controller.CanApplyPreset)
                        return;
                    Undo.RecordObject(controller, "Apply Swarm Movement Preset");
                    controller.ApplyPreset();
                    EditorUtility.SetDirty(controller);
                    if (PrefabUtility.IsPartOfPrefabInstance(controller))
                        PrefabUtility.RecordPrefabInstancePropertyModifications(controller);
                    break;
                case PresetAction.SaveAs:
                    SwarmPresetSaveUtility.SaveAs(controller);
                    break;
                case PresetAction.Reset:
                    Undo.RecordObject(controller, "Reset Swarm Movement Settings");
                    controller.ResetMovementToDefaults();
                    EditorUtility.SetDirty(controller);
                    if (PrefabUtility.IsPartOfPrefabInstance(controller))
                        PrefabUtility.RecordPrefabInstancePropertyModifications(controller);
                    break;
                case PresetAction.None:
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        private void DrawFieldGroup(string key, ref bool expanded, string label, string[] fields, bool nested = false)
        {
            expanded = DrawFoldout(key, expanded, label, nested);
            if (expanded)
                DrawIndentedFields(fields);
        }
    }
}
#endif
