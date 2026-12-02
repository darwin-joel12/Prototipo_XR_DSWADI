// -----------------------------------------------------------------------------
// SwarmControlCenterWindow.Panels.cs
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
using SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm.Space;
using SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm.Utilities;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using UnityEngine.VFX;

namespace SkulmovskiStudio.VFX_Boids.Swarm_Lite.Editor.ControlCenter
{
    public sealed partial class SwarmControlCenterWindow
    {
        private void Metric(VisualElement parent, string title, Func<string> value)
        {
            var box = Element(parent, "swarm-metric");

            Text(box, title, "swarm-ui-table-header-label");
            var label = Text(box, value(), "swarm-metric-value");

            AddHint(box, "overview." + title, true);
            _refresh.Add(() => label.text = value());
        }

        private void BuildMovement(bool open = true)
        {
            var flocking = Section("Flocking", "How boids gather, align and keep their distance.", open);

            Fields(flocking, "neighborRadius", "separationRadius", "cohesionWeight", "alignmentWeight",
                "separationWeight");

            var motion = Section("Motion", null, open);

            Fields(motion, "maxSpeed", "maxForce", "accelerationResponse", "speedMultiplierMin", "speedMultiplierMax");

            var wander = Section("Wander", null, open);

            Fields(wander, "wanderStrength", "wanderFrequency", "wanderPersistence");

            var avoidance = Section("Obstacle Avoidance", null, false);

            Fields(avoidance, "obstacleAgentRadius", "obstacleDetectionDistance", "obstacleProbeAngle",
                "obstacleMaxTurnRate", "obstacleMinSpeedFactor");
        }

        private void BuildSetup()
        {
            var connections = Section("Connections");

            Fields(connections, "visualEffect", "world", "playOnEnable");

            BuildMeshOrientationSettings();
        }

        private void BuildVisualSettings()
        {
            var section = Section("Visual Settings");

            Field(section, "visualEffect", "Visual Effect");
            Note(section, "Set the boid mesh in Setup > Mesh orientation. " +
                          "Adjust all other visuals on the Visual Effect " +
                          "component: size, colors, textures, animation.");

            var select = ActionButton(section, "Select VFX Object", () =>
            {
                if (!(Reference("visualEffect") is VisualEffect vfx) || vfx == null)
                    return;

                Selection.activeGameObject = vfx.gameObject;
                EditorGUIUtility.PingObject(vfx.gameObject);
            });

            _refresh.Add(() =>
                select.SetEnabled(Reference("visualEffect") && !EditorUtility.IsPersistent(Reference("visualEffect"))));
        }

        private void BuildGuides()
        {
            var debug = Section("Scene Guides", null, false);

            Fields(debug, "drawBounds", "drawMargin");
        }

        private void BuildPopulation()
        {
            var population = Section("Population", "Capacity changes rebuild the simulation.");

            Field(population, "boidCount", "Capacity");

            BuildSpawn();
            BuildLifecycle();
        }

        private void BuildPreset()
        {
            var preset = Section("Movement Preset");

            Field(preset, "preset", "Preset");

            var row = Element(preset, "swarm-actions");
            var apply = ActionButton(row, "Apply Preset",
                () => EditController("Apply Swarm Movement Preset", controller.ApplyPreset), true);

            _refresh.Add(() => apply.SetEnabled(controller.CanApplyPreset));

            ActionButton(row, "Save As…", () => SwarmPresetSaveUtility.SaveAs(controller));
            ActionButton(row, "Reset Movement",
                () => EditController("Reset Swarm Movement", controller.ResetMovementToDefaults));
        }

        private void EditController(string undo, Action action)
        {
            Undo.RecordObject(controller, undo);
            action();
            EditorUtility.SetDirty(controller);

            if (PrefabUtility.IsPartOfPrefabInstance(controller))
                PrefabUtility.RecordPrefabInstancePropertyModifications(controller);

            _settings.Update();
            UpdateStatus();
        }

        private void BuildSpawn()
        {
            var spawn = Section("Spawn",
                "The entire population appears immediately inside the habitat volume, with random initial directions.");
            Field(spawn, "initialSpeed", "Initial Speed");
        }

        private void BuildLifecycle()
        {
            BuildLifetimeSettings();
            BuildPopulationMonitoring();
        }

        private VisualElement Group(VisualElement parent, string title)
        {
            var group = Element(parent, "swarm-settings-group");

            Text(group, title, "swarm-group-title");
            return group;
        }

        private VisualElement ActionRow(VisualElement parent, string title)
        {
            var row = Element(parent, "swarm-field-row", "swarm-action-row");

            Text(row, title, "swarm-field-label");
            return Element(row, "swarm-inline-actions");
        }

        private void BuildSpatial()
        {
            var spatial = Section("Habitat Volume");

            BuildVolumeSettings(spatial);
        }

        private bool CanCreateSceneObjects() =>
            controller && !EditorUtility.IsPersistent(controller) &&
            controller.gameObject.scene.IsValid() &&
            controller.gameObject.scene.isLoaded;

        private void CreateWorld()
        {
            if (!CanCreateSceneObjects())
                return;

            _settings.Update();
            var property = _settings.FindProperty("world");
            if (property == null || property.objectReferenceValue)
                return;

            var go = new GameObject("Swarm World");
            Undo.RegisterCreatedObjectUndo(go, "Create Swarm World");
            SceneManager.MoveGameObjectToScene(go, controller.gameObject.scene);
            go.transform.position = controller.transform.position;
            property.objectReferenceValue = Undo.AddComponent<SwarmWorld>(go);
            _settings.ApplyModifiedProperties();
            Selection.activeGameObject = go;
        }

        private bool CanRegenerateMesh() =>
            !EditorApplication.isPlayingOrWillChangePlaymode && controller.SourceMesh;

        private bool UsesVolumeRotation() => EnumIndex("volumeShape") != 1;

        private bool UsesVolumeRadius() => EnumIndex("volumeShape") > 0 && EnumIndex("volumeShape") < 4;

        private bool UsesVolumeHeight() => EnumIndex("volumeShape") == 2 || EnumIndex("volumeShape") == 3;

        private void BuildMeshOrientationSettings()
        {
            var mesh = Section("Mesh Orientation", "The source mesh remains unchanged.", false);

            When(mesh, SupportsMesh);
            Fields(mesh, "sourceMesh", "meshForwardAxis", "meshUpAxis");
            var meshInfo = Text(mesh, "", "swarm-ui-settings-note", "swarm-note");

            _refresh.Add(() => UpdateMeshOrientationHint(meshInfo));
            var regenerate = ActionButton(mesh, "Regenerate Oriented Mesh",
                () => SwarmMeshOrientationEditorUtility.QueueSync(controller, true));

            _refresh.Add(() => regenerate.SetEnabled(CanRegenerateMesh()));
        }

        private void BuildLifetimeSettings()
        {
            var life = Section("Lifetime", null, false);

            Field(life, "lifetimeEnabled", "Enable Lifetime");
            var lifetime = Element(life, "swarm-conditional");

            Fields(lifetime, "lifetimeMin", "lifetimeMax");
            When(lifetime, () => Bool("lifetimeEnabled"));
        }

        private void BuildPopulationMonitoring()
        {
            var monitoring = Section("Population Monitoring", null, false);

            LabeledFields(monitoring,
                ("lifecyclePollsPerSecond", "Alive Count Polls / s"),
                ("logAllBoidsDead", "Log All Boids Dead"));
        }

        private void BuildVolumeSettings(VisualElement spatial)
        {
            var volume = Element(spatial, "swarm-conditional");

            BuildVolumeGeometry(volume);

            BuildVolumeBoundary(volume);
        }

        private void BuildVolumeGeometry(VisualElement volume)
        {
            var geometry = Group(volume, "Volume Shape");

            Field(geometry, "volumeShape", "Shape");
            When(Field(geometry, "volumeUseRotation", "Use Rotation"), UsesVolumeRotation);
            When(Field(geometry, "boundsSize", "Size"), () => EnumIndex("volumeShape") == 0);
            When(Field(geometry, "volumeRadius", "Radius"), UsesVolumeRadius);
            When(Field(geometry, "volumeHeight", "Height"), UsesVolumeHeight);
        }

        private void BuildVolumeBoundary(VisualElement volume)
        {
            var boundary = Group(volume, "Boundary & Return");

            Field(boundary, "volumeAllowTemporaryExit", "Allow Temporary Exit");
            When(Field(boundary, "volumeReturnGrowth", "Return Growth"), () => Bool("volumeAllowTemporaryExit"));
            LabeledFields(boundary,
                ("boundsMargin", "Soft Margin"),
                ("boundsWeight", "Steering Strength"),
                ("boundsMaxForce", "Max Boundary Force"),
                ("boundsLookAhead", "Look Ahead"));
        }

        private void UpdateMeshOrientationHint(Label meshInfo) =>
            meshInfo.text = !controller.SourceMesh
                ? "Leave Source Mesh empty to use the graph's default mesh."
                : !SwarmMeshOrientation.IsValid(controller.MeshForwardAxis, controller.MeshUpAxis)
                    ? "Forward and Up must use perpendicular axes."
                    : SwarmMeshOrientation.IsCanonical(controller.MeshForwardAxis, controller.MeshUpAxis)
                        ? "Mesh already uses +Z Forward / +Y Up."
                        : "A prepared copy is generated automatically for this orientation.";
    }
}
#endif
