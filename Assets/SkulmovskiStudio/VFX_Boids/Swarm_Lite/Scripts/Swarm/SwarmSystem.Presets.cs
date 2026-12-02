// -----------------------------------------------------------------------------
// SwarmSystem.Presets.cs
//
// Copyright (c) [2026] Skulmovski Studio. All rights reserved.
// [Skulmovski Studio / https://skulmovski.studio/]
//
// Redistribution or resale outside of its original distribution channel is
// not permitted without written permission from Skulmovski Studio.
// -----------------------------------------------------------------------------

using SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Presets;
using UnityEngine;

namespace SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm
{
    public partial class SwarmSystem
    {
        [SerializeField, HideInInspector] private SwarmPresetAsset preset;

        private const string DefaultPresetGuid = "529ee3a4948d435aa5d63cb9458a60da";

        private void ApplyPresetData(SwarmPresetData data)
        {
            if (data == null)
                return;

            data.Validate();
            CancelAllRuntimeAnimations();
            ApplyFlockingPresetData(data);
            ApplyWanderPresetData(data);
            ApplyAvoidancePresetData(data);
        }

#if UNITY_EDITOR
        public SwarmPresetData EditorCapturePresetData() =>
            new SwarmPresetData
            {
                neighborRadius = neighborRadius,
                separationRadius = separationRadius,
                cohesionWeight = cohesionWeight,
                alignmentWeight = alignmentWeight,
                separationWeight = separationWeight,
                maxSpeed = maxSpeed,
                maxForce = maxForce,

                wanderStrength = wanderStrength,
                wanderFrequency = wanderFrequency,
                wanderPersistence = wanderPersistence,
                accelerationResponse = accelerationResponse,
                speedMultiplierMin = speedMultiplierMin,
                speedMultiplierMax = speedMultiplierMax,

                obstacleAgentRadius = obstacleAgentRadius,
                obstacleDetectionDistance = obstacleDetectionDistance,
                obstacleProbeAngle = obstacleProbeAngle,
                obstacleMaxTurnRate = obstacleMaxTurnRate,
                obstacleMinSpeedFactor = obstacleMinSpeedFactor
            };

        public void EditorAssignPreset(SwarmPresetAsset value) => preset = value;
#endif

        private void ApplyFlockingPresetData(SwarmPresetData data)
        {
            neighborRadius = data.neighborRadius;
            separationRadius = data.separationRadius;
            cohesionWeight = data.cohesionWeight;
            alignmentWeight = data.alignmentWeight;
            separationWeight = data.separationWeight;
            maxSpeed = data.maxSpeed;
            maxForce = data.maxForce;
        }

        private void ApplyWanderPresetData(SwarmPresetData data)
        {
            wanderStrength = data.wanderStrength;
            wanderFrequency = data.wanderFrequency;
            wanderPersistence = data.wanderPersistence;
            accelerationResponse = data.accelerationResponse;
            speedMultiplierMin = data.speedMultiplierMin;
            speedMultiplierMax = data.speedMultiplierMax;
        }

        private void ApplyAvoidancePresetData(SwarmPresetData data)
        {
            obstacleAgentRadius = data.obstacleAgentRadius;
            obstacleDetectionDistance = data.obstacleDetectionDistance;
            obstacleProbeAngle = data.obstacleProbeAngle;
            obstacleMaxTurnRate = data.obstacleMaxTurnRate;
            obstacleMinSpeedFactor = data.obstacleMinSpeedFactor;
        }
    }
}
