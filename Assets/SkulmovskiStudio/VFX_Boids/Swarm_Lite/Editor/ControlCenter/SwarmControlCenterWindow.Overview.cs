// -----------------------------------------------------------------------------
// SwarmControlCenterWindow.Overview.cs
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
using System.Linq;
using SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm.Utilities;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.VFX;
using Object = UnityEngine.Object;

namespace SkulmovskiStudio.VFX_Boids.Swarm_Lite.Editor.ControlCenter
{
    public sealed partial class SwarmControlCenterWindow
    {
        private void BuildOverview()
        {
            BuildPopulationCard();
            BuildVisualsCard();
            BuildSpawnCard();
            BuildHabitatCard();
            BuildConfigurationCard();
        }

        private void BuildPopulationCard()
        {
            var summary = OverviewCard("The Flock", 5, "Population");
            var strip = Element(summary, "swarm-ui-summary-strip", "swarm-metrics");

            Metric(strip, "ALIVE", () => controller.AliveBoidCount.ToString());
            Metric(strip, "CAPACITY", () => controller.SpawnCapacity.ToString());
        }

        private void BuildVisualsCard()
        {
            var visuals = OverviewCard("Visuals & Behaviour", 1, "Setup");

            InfoRows(visuals,
                ("VFX Graph", VfxGraphName),
                ("VFX object", () => ObjectName(Reference("visualEffect"))),
                ("Mesh", MeshSummary),
                ("World", () => ObjectName(Reference("world"))),
                ("Movement Preset", MovementPresetSummary),
                ("Speed limit", () => Number("maxSpeed") + " units / s"));
        }

        private void BuildSpawnCard()
        {
            var spawn = OverviewCard("Spawning & Lifetime", 5, "Population");

            InfoRows(spawn,
                ("Location", () => "Inside habitat volume"),
                ("Spawn", () => "All at once"),
                ("Initial speed", () => Number("initialSpeed") + " units / s"),
                ("Lifetime", LifetimeSummary));
        }

        private void BuildHabitatCard()
        {
            var space = OverviewCard("Where It Lives", 3, "Space");

            InfoRows(space,
                ("Navigation", NavigationSummary),
                ("Habitat", SpaceSummary),
                ("World position", () => VectorText(HabitatPosition())),
                ("Boundary", BoundarySummary));
        }

        private void BuildConfigurationCard()
        {
            var status = OverviewCard("Configuration Check", 1, "Setup");
            var message = Text(status, "", "swarm-overview-status");

            _refresh.Add(() => UpdateConfigurationMessage(message));
        }

        private VisualElement OverviewCard(string title, int category, string action)
        {
            var card = Element(_content, "swarm-overview-card");
            var header = Element(card, "swarm-card-header");

            Text(header, title, "swarm-card-title");
            Element(header, "spacer");
            ActionButton(header, action + " →", () => Navigate(category));
            return card;
        }

        private void Info(VisualElement parent, string title, Func<string> value)
        {
            var row = Element(parent, "swarm-info-row");

            Text(row, title, "swarm-info-label");
            var label = Text(row, value(), "swarm-info-value");

            _refresh.Add(() => label.text = value());
        }

        private string VfxGraphName() =>
            Reference("visualEffect") is VisualEffect vfx && vfx && vfx.visualEffectAsset
                ? vfx.visualEffectAsset.name
                : "Not assigned";

        private string MeshSummary()
        {
            if (!SupportsMesh())
                return "Graph does not expose Mesh";

            if (controller.SourceMesh)
                return controller.SourceMesh.name;

            var vfx = (VisualEffect)Reference("visualEffect");
            var mesh = vfx.GetMesh(Shader.PropertyToID("Mesh"));

            return mesh ? mesh.name + " (graph default)" : "Graph default is empty";
        }

        private string MovementPresetSummary() =>
            controller.Preset ? controller.Preset.name + " (assigned)" : "Custom settings";

        private string LifetimeSummary() =>
            Bool("lifetimeEnabled")
                ? Number("lifetimeMin") + "–" + Number("lifetimeMax") + " s from spawn"
                : "Unlimited";

        private string NavigationSummary() => EnumText("volumeShape") + " volume";

        private string BoundarySummary() => Bool("volumeAllowTemporaryExit")
            ? "Temporary exit allowed · soft return"
            : "Contained inside volume";

        private void UpdateConfigurationMessage(Label message)
        {
            var warnings = ConfigurationWarnings();

            message.text = warnings.Count == 0
                ? "Required connections and the current habitat look ready."
                : string.Join("\n", warnings.Select(warning => "• " + warning));
            message.EnableInClassList("swarm-warning", warnings.Count > 0);
        }

        private string EnumText(string name)
        {
            var property = _settings.FindProperty(name);
            var index = property.enumValueIndex;

            return index >= 0 && index < property.enumDisplayNames.Length
                ? property.enumDisplayNames[index]
                : "Unknown";
        }

        private string Number(string name) => _settings.FindProperty(name).floatValue.ToString("0.##");

        private static string ObjectName(Object value) => value ? value.name : "Not assigned";

        private static string VectorText(Vector3 value) => $"{value.x:0.##}, {value.y:0.##}, {value.z:0.##}";

        private string SpaceSummary()
        {
            switch (EnumIndex("volumeShape"))
            {
                case 0:
                    return "Size " + VectorText(_settings.FindProperty("boundsSize").vector3Value);
                case 1:
                    return "Radius " + Number("volumeRadius");
                case 2:
                case 3:
                    return "Radius " + Number("volumeRadius") + " · height " + Number("volumeHeight");
                default:
                    return "Unknown volume shape";
            }
        }

        private Vector3 HabitatPosition() => controller.transform.position;

        private List<string> ConfigurationWarnings()
        {
            var warnings = new List<string>();

            if (!(Reference("visualEffect") is VisualEffect vfx) || !vfx || !vfx.visualEffectAsset)
                warnings.Add("Assign a Visual Effect with a VFX Graph in Setup.");
            else if (!vfx.isActiveAndEnabled)
                warnings.Add("The selected Visual Effect is disabled.");

            if (!Reference("boidsCompute"))
                warnings.Add("The automatic compute shader reference is missing.");

            if (HasInvalidMeshOrientation())
                warnings.Add("Mesh Forward and Up axes must be perpendicular.");

            return warnings;
        }

        private bool HasInvalidMeshOrientation() =>
            SupportsMesh() && controller.SourceMesh &&
            !SwarmMeshOrientation.IsValid(controller.MeshForwardAxis, controller.MeshUpAxis);
    }
}
#endif
