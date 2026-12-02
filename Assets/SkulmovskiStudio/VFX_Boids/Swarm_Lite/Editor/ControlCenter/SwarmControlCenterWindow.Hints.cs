// -----------------------------------------------------------------------------
// SwarmControlCenterWindow.Hints.cs
//
// Copyright (c) [2026] Skulmovski Studio. All rights reserved.
// [Skulmovski Studio / https://skulmovski.studio/]
//
// Redistribution or resale outside of its original distribution channel is
// not permitted without written permission from Skulmovski Studio.
// -----------------------------------------------------------------------------

#if UNITY_EDITOR

using System.Collections.Generic;
using UnityEditor;
using UnityEngine.UIElements;

namespace SkulmovskiStudio.VFX_Boids.Swarm_Lite.Editor.ControlCenter
{
    public sealed partial class SwarmControlCenterWindow
    {
        private void BuildHintsButton(VisualElement footerRow)
        {
            _hintsButton = new Button(ToggleHints);
            _hintsButton.AddToClassList("swarm-hints-button");
            Text(_hintsButton, "?", "swarm-hints-icon").pickingMode = PickingMode.Ignore;
            _hintsButtonLabel = Text(_hintsButton, "", "swarm-hints-button-label");
            _hintsButtonLabel.pickingMode = PickingMode.Ignore;
            footerRow.Add(_hintsButton);
        }

        private void AddHint(VisualElement parent, string key, bool fullWidth = false)
        {
            if (!FieldHints.TryGetValue(key, out var hint))
                return;

            var description = Text(parent, hint, "swarm-field-hint");

            description.EnableInClassList("swarm-field-hint--wide", fullWidth);
            description.style.display = _showHints ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void ToggleHints()
        {
            _showHints = !_showHints;

            EditorPrefs.SetBool(HintsKey, _showHints);

            _root.Query<Label>(className: "swarm-field-hint").ForEach(label =>
                label.style.display = _showHints ? DisplayStyle.Flex : DisplayStyle.None);

            UpdateHintsButton();
        }

        private void UpdateHintsButton()
        {
            _hintsButton.EnableInClassList("swarm-hints-button--active", _showHints);
            _hintsButtonLabel.text = _showHints ? "Hints: On" : "Hints: Off";
        }

        private static readonly Dictionary<string, string> FieldHints = new Dictionary<string, string>
        {
            {
                "visualEffect",
                "Visual Effect component used to draw this swarm. It needs a compatible Swarm VFX Graph."
            },
            {
                "world",
                "Supplies obstacles to this swarm. Other swarms can share the same world."
            },
            {
                "preset",
                "Saved movement and obstacle-avoidance response settings. Choose Apply Preset to load them; assigning a preset alone does not apply it. Volumes, routes, zones and visuals are not included."
            },
            {
                "sourceMesh",
                "Mesh used by graphs that expose Mesh. Leave empty to use the graph's default; orientation changes create a separate copy. Fish and wing animation require suitable vertex-color masks on the mesh."
            },
            {
                "meshForwardAxis",
                "The direction the nose points in the source mesh. The prepared copy turns this axis towards +Z."
            },
            {
                "meshUpAxis",
                "The top of the source mesh. Must be perpendicular to Forward; the prepared copy turns it towards +Y."
            },
            {
                "neighborRadius",
                "How far each boid looks for neighbours. Larger values make more of the flock move together."
            },
            {
                "separationRadius",
                "Distance at which boids push away from each other. Cannot exceed Neighbor Radius."
            },
            {
                "cohesionWeight",
                "Pull towards the centre of nearby boids. Higher values keep the flock closer together."
            },
            {
                "alignmentWeight",
                "How strongly boids turn towards their neighbours' average heading. Each boid keeps its own speed limit."
            },
            {
                "separationWeight",
                "Strength of the push between close neighbours. Increase it if boids bunch up."
            },
            {
                "maxSpeed",
                "Base speed limit in world units per second. Each boid's speed multiplier adjusts this limit."
            },
            {
                "maxForce",
                "Base steering limit for cohesion, alignment and separation. Their weights can increase the result; this is not a total acceleration cap. Also affects obstacle braking. Wander and boundary return use separate strengths."
            },
            {
                "accelerationResponse",
                "Multiplies flocking and wander acceleration. Higher values change velocity faster. Does not directly scale boundary return, obstacle avoidance."
            },
            {
                "speedMultiplierMin",
                "Lowest individual speed multiplier. Set both multipliers to 1 for a shared speed limit."
            },
            {
                "speedMultiplierMax",
                "Highest individual speed multiplier. Each boid keeps its own value within this range."
            },
            {
                "wanderStrength",
                "Adds small changes of direction to each boid's movement. Set to 0 to turn wander off."
            },
            {
                "wanderFrequency",
                "How quickly the wander pattern changes. At 0, each boid's target wander direction stays fixed."
            },
            {
                "wanderPersistence",
                "Smooths changes in wander direction, in seconds. Higher values give longer, smoother turns; 0 removes smoothing."
            },
            {
                "obstacleAgentRadius",
                "Extra clearance around obstacles for each boid. Increase it to keep large meshes away from surfaces."
            },
            {
                "obstacleDetectionDistance",
                "Minimum distance to look ahead for obstacles. Boids look farther when their turning radius requires it."
            },
            {
                "obstacleProbeAngle",
                "Angle of the eight avoidance probes around the forward direction, in degrees. Wider angles search farther to the sides."
            },
            {
                "obstacleMaxTurnRate",
                "Maximum turn rate during obstacle avoidance, in degrees per second. Lower values need more room to turn."
            },
            {
                "obstacleMinSpeedFactor",
                "Lowest avoidance speed as a fraction of the boid's speed limit. Lower values allow tighter, slower manoeuvres."
            },
            {
                "volumeShape",
                "Shape of the living region: Box, Sphere, Capsule or Cylinder."
            },
            {
                "volumeUseRotation",
                "Use the controller's rotation. Off keeps the shape aligned to the world."
            },
            {
                "boundsSize",
                "Full width, height and depth of the box in world units. Transform scale does not resize the volume."
            },
            {
                "volumeRadius",
                "Sphere radius, or the cross-section radius of a capsule or cylinder, in world units. Transform scale does not resize the volume."
            },
            {
                "volumeHeight",
                "Full height along local Y, in world units. Capsule height includes both rounded ends; the effective height is at least twice the radius. Transform scale does not resize the volume."
            },
            {
                "volumeAllowTemporaryExit",
                "Allow boids to cross the boundary. Return steering starts as soon as they leave, and outward steering is also weakened with distance. This does not set an allowed travel distance. Off keeps positions inside a valid volume."
            },
            {
                "volumeReturnGrowth",
                "How quickly return acceleration strengthens with distance outside. Return starts immediately and is capped at eight times Max Boundary Force. Soft Margin and Steering Strength also affect it; this is not a return delay."
            },
            {
                "boundsMargin",
                "Inside, controls how early boundary steering starts, limited to fit simple shapes. With Temporary Exit, outward steering is gradually suppressed over this distance outside (minimum 0.25 units); larger margins also slow return-force growth. This is not extra permitted space."
            },
            {
                "boundsWeight",
                "Multiplies steering away from the edge, capped by Max Boundary Force. With Temporary Exit, also multiplies return outside, where values below 1 are treated as 1. Lower Max Boundary Force to weaken that return."
            },
            {
                "boundsMaxForce",
                "Normal boundary acceleration limit. With Temporary Exit, return outside uses this as its base and can grow up to eight times this value. Separate from the movement Max Force setting."
            },
            {
                "boundsLookAhead",
                "Seconds ahead used to predict a boid's position near the boundary. Larger values start the turn sooner."
            },
            {
                "drawBounds",
                "Show the volume outline in the Scene view."
            },
            {
                "drawMargin",
                "Show the inner soft-boundary guide for simple volumes. This guide does not change steering."
            },
            {
                "boidCount",
                "Total boids released per restart, up to 1000. Changing capacity rebuilds the simulation; dead slots are not reused."
            },
            {
                "playOnEnable",
                "Automatically start a fresh swarm when its component is enabled. Turn this off before enabling the object for manual Play/Stop control."
            },
            {
                "initialSpeed",
                "Speed at birth in world units per second. Movement steering and speed limits take over during simulation."
            },
            {
                "lifetimeEnabled",
                "Let boids die when their age reaches their assigned lifetime. Age is tracked from spawn even while this is off, so enabling it can kill older boids immediately."
            },
            {
                "lifetimeMin",
                "Lower lifetime limit in seconds. Each boid uses a repeatable value between Min and Max. Changing the limits preserves existing ages; matching limits give every boid the same lifespan."
            },
            {
                "lifetimeMax",
                "Upper lifetime limit in seconds. Lowering the limits can kill existing boids immediately. Expired slots stay empty until the swarm restarts."
            },
            {
                "lifecyclePollsPerSecond",
                "How often the CPU requests a GPU alive count. Higher values update the overview sooner; they do not change when boids die."
            },
            {
                "logAllBoidsDead",
                "Write one Console message when capacity has been fully spawned and no boids remain alive. Resets on restart."
            },
            {
                "overview.ALIVE",
                "Boids still alive. The GPU count arrives asynchronously, so recent deaths may take a moment to appear."
            },
            {
                "overview.CAPACITY",
                "Total boids this run can release. Deaths do not free slots for another batch."
            }
        };
    }
}
#endif
