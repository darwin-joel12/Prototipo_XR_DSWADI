// -----------------------------------------------------------------------------
// SwarmSystem.API.cs
//
// Copyright (c) [2026] Skulmovski Studio. All rights reserved.
// [Skulmovski Studio / https://skulmovski.studio/]
//
// Redistribution or resale outside of its original distribution channel is
// not permitted without written permission from Skulmovski Studio.
// -----------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Presets;
using SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm.Space;
using SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm.Utilities;
using SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm.Zones;
using UnityEditor;
using UnityEngine;

namespace SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm
{
    public partial class SwarmSystem
    {
        #region Playback

        [SerializeField, Tooltip("Automatically start a fresh swarm when this component is enabled.")]
        private bool playOnEnable = true;

        /// <summary>
        /// Whether the swarm starts when this component is enabled. Changing this value does not start or
        /// stop the current run.
        /// </summary>
        public bool PlayOnEnable
        {
            get => playOnEnable;
            set => playOnEnable = value;
        }

        /// <summary>
        /// Whether the system is set to run. GPU resources may still need to be created on the next
        /// simulation step.
        /// </summary>
        public bool IsPlaying { get; private set; }

        /// <summary>
        /// Starts a new swarm after Stop. Calling Play again while running leaves the current swarm intact.
        /// The component and its GameObject must be enabled.
        /// </summary>
        public void Play() => StartPlayback();

        /// <summary>
        /// Immediately clears the swarm, cancels parameter transitions and
        /// releases simulation buffers. Does not raise AllBoidsDead.
        /// </summary>
        public void Stop() => StopPlayback();

        /// <summary>
        /// Rebuilds the swarm on the next simulation step, discarding the current population. Does not
        /// start a stopped system.
        /// </summary>
        public void Reinitialize() => _rebuildRequested = true;

        /// <summary>
        /// Sets the capacity to 1-1000 boids and rebuilds the swarm on the next simulation step. Replaces
        /// the current population without starting a stopped system.
        /// </summary>
        public void Reinitialize(int newCapacity)
        {
            if (newCapacity is < 1 or > MaxBoidCount)
                throw new ArgumentOutOfRangeException(nameof(newCapacity));

            boidCount = newCapacity;
            Reinitialize();
        }

        #endregion

        #region Read-only population state

        /// <summary>
        /// Estimated number of living boids from the latest GPU readback, including boids spawned since
        /// that sample.
        /// </summary>
        public int AliveBoidCount { get; private set; }

        /// <summary>
        /// Number of boids spawned during this run, including those that have died. Use AliveBoidCount for
        /// the living population.
        /// </summary>
        public int ActiveBoidCount { get; private set; }

        /// <summary>
        /// Maximum number of boids that can spawn in one run.
        /// </summary>
        public int SpawnCapacity => boidCount;

        /// <summary>
        /// Returns the configured population capacity.
        /// </summary>
        public int GetCapacity() => boidCount;

        /// <summary>
        /// Returns the number of boids spawned in this run. The count does not decrease when boids die.
        /// </summary>
        public int GetSpawnedCount() => ActiveBoidCount;

        /// <summary>
        /// Returns the latest living-boid estimate. GPU readbacks arrive asynchronously, so this value can
        /// lag behind the simulation.
        /// </summary>
        public int GetAliveCount() => AliveBoidCount;

        /// <summary>
        /// Whether every slot in the current population has spawned. Dead slots are not reused
        /// automatically.
        /// </summary>
        public bool IsSpawnComplete => _currentBufferCount > 0 && ActiveBoidCount >= _currentBufferCount;

        #endregion

        #region Movement and avoidance

        /// <summary>
        /// Changes the neighbor and separation radii together, in world units. Both must be at least 0.01,
        /// and separation must not exceed neighbor. Cancels transitions on both radii.
        /// </summary>
        public void SetFlockingRadii(float neighbor, float separation)
        {
            RequireRange(neighbor, 0.01f, float.MaxValue, nameof(neighbor));
            RequireRange(separation, 0.01f, neighbor, nameof(separation));
            CancelParameterAnimation(SwarmFloatParameter.NeighborRadius);
            CancelParameterAnimation(SwarmFloatParameter.SeparationRadius);
            neighborRadius = neighbor;
            separationRadius = separation;
        }

        /// <summary>
        /// Sets the range of per-boid speed multipliers, including for existing boids. Minimum: 0.5-1;
        /// maximum: 1-1.5. Cancels transitions on both limits.
        /// </summary>
        public void SetSpeedVariation(float minimum, float maximum)
        {
            RequireRange(minimum, 0.5f, 1f, nameof(minimum));
            RequireRange(maximum, 1f, 1.5f, nameof(maximum));
            CancelParameterAnimation(SwarmFloatParameter.SpeedMultiplierMin);
            CancelParameterAnimation(SwarmFloatParameter.SpeedMultiplierMax);
            speedMultiplierMin = minimum;
            speedMultiplierMax = maximum;
        }

        /// <summary>
        /// Stops all numeric parameter transitions at their current values.
        /// </summary>
        public void CancelAllAnimations() => CancelAllRuntimeAnimations();

        /// <summary>
        /// Returns the base speed limit before per-boid speed variation, in world units per second.
        /// </summary>
        public float GetMaxSpeed() => GetParameter(SwarmFloatParameter.MaxSpeed);

        /// <summary>
        /// Sets the base speed limit before per-boid speed variation, in world units per second.
        /// </summary>
        /// <param name="value">Finite target value. At least 0.01.</param>
        /// <param name="duration">Transition time in seconds. Use 0 to apply immediately; negative or non-finite values are rejected.</param>
        /// <param name="ease">Interpolation used during the transition.</param>
        public void SetMaxSpeed(float value, float duration = 0f, SwarmEase ease = SwarmEase.Linear) =>
            AnimateParameter(SwarmFloatParameter.MaxSpeed, value, duration, ease);

        /// <summary>
        /// Returns the acceleration limit used for individual flocking steering forces, in world units per
        /// second squared.
        /// </summary>
        public float GetMaxForce() => GetParameter(SwarmFloatParameter.MaxForce);

        /// <summary>
        /// Sets the acceleration limit used for individual flocking steering forces, in world units per
        /// second squared.
        /// </summary>
        /// <param name="value">Finite target value. At least 0.01.</param>
        /// <param name="duration">Transition time in seconds. Use 0 to apply immediately; negative or non-finite values are rejected.</param>
        /// <param name="ease">Interpolation used during the transition.</param>
        public void SetMaxForce(float value, float duration = 0f, SwarmEase ease = SwarmEase.Linear) =>
            AnimateParameter(SwarmFloatParameter.MaxForce, value, duration, ease);

        /// <summary>
        /// Returns the multiplier applied to flocking and wandering acceleration.
        /// </summary>
        public float GetAccelerationResponse() => GetParameter(SwarmFloatParameter.AccelerationResponse);

        /// <summary>
        /// Sets the multiplier applied to flocking and wandering acceleration.
        /// </summary>
        /// <param name="value">Finite target value. Zero or greater. Does not scale volume or obstacle steering.</param>
        /// <param name="duration">Transition time in seconds. Use 0 to apply immediately; negative or non-finite values are rejected.</param>
        /// <param name="ease">Interpolation used during the transition.</param>
        public void SetAccelerationResponse(float value, float duration = 0f, SwarmEase ease = SwarmEase.Linear) =>
            AnimateParameter(SwarmFloatParameter.AccelerationResponse, value, duration, ease);

        /// <summary>
        /// Returns how strongly boids steer toward the center of their nearby neighbors.
        /// </summary>
        public float GetCohesionWeight() => GetParameter(SwarmFloatParameter.Cohesion);

        /// <summary>
        /// Sets how strongly boids steer toward the center of their nearby neighbors.
        /// </summary>
        /// <param name="value">Finite target value. Zero or greater. Zero disables cohesion.</param>
        /// <param name="duration">Transition time in seconds. Use 0 to apply immediately; negative or non-finite values are rejected.</param>
        /// <param name="ease">Interpolation used during the transition.</param>
        public void SetCohesionWeight(float value, float duration = 0f, SwarmEase ease = SwarmEase.Linear) =>
            AnimateParameter(SwarmFloatParameter.Cohesion, value, duration, ease);

        /// <summary>
        /// Returns how strongly boids match the velocities of nearby neighbors.
        /// </summary>
        public float GetAlignmentWeight() => GetParameter(SwarmFloatParameter.Alignment);

        /// <summary>
        /// Sets how strongly boids match the velocities of nearby neighbors.
        /// </summary>
        /// <param name="value">Finite target value. Zero or greater. Zero disables alignment.</param>
        /// <param name="duration">Transition time in seconds. Use 0 to apply immediately; negative or non-finite values are rejected.</param>
        /// <param name="ease">Interpolation used during the transition.</param>
        public void SetAlignmentWeight(float value, float duration = 0f, SwarmEase ease = SwarmEase.Linear) =>
            AnimateParameter(SwarmFloatParameter.Alignment, value, duration, ease);

        /// <summary>
        /// Returns how strongly boids steer away from close neighbors.
        /// </summary>
        public float GetSeparationWeight() => GetParameter(SwarmFloatParameter.Separation);

        /// <summary>
        /// Sets how strongly boids steer away from close neighbors.
        /// </summary>
        /// <param name="value">Finite target value. Zero or greater. Zero disables separation.</param>
        /// <param name="duration">Transition time in seconds. Use 0 to apply immediately; negative or non-finite values are rejected.</param>
        /// <param name="ease">Interpolation used during the transition.</param>
        public void SetSeparationWeight(float value, float duration = 0f, SwarmEase ease = SwarmEase.Linear) =>
            AnimateParameter(SwarmFloatParameter.Separation, value, duration, ease);

        /// <summary>
        /// Returns the distance used to find flocking neighbors, in world units.
        /// </summary>
        public float GetNeighborRadius() => GetParameter(SwarmFloatParameter.NeighborRadius);

        /// <summary>
        /// Sets the distance used to find flocking neighbors, in world units.
        /// </summary>
        /// <param name="value">Finite target value. At least 0.01 and no less than Separation Radius.</param>
        /// <param name="duration">Transition time in seconds. Use 0 to apply immediately; negative or non-finite values are rejected.</param>
        /// <param name="ease">Interpolation used during the transition.</param>
        public void SetNeighborRadius(float value, float duration = 0f, SwarmEase ease = SwarmEase.Linear) =>
            AnimateParameter(SwarmFloatParameter.NeighborRadius, value, duration, ease);

        /// <summary>
        /// Returns the distance at which boids steer away from neighbors, in world units.
        /// </summary>
        public float GetSeparationRadius() => GetParameter(SwarmFloatParameter.SeparationRadius);

        /// <summary>
        /// Sets the distance at which boids steer away from neighbors, in world units.
        /// </summary>
        /// <param name="value">Finite target value. At least 0.01 and no greater than Neighbor Radius.</param>
        /// <param name="duration">Transition time in seconds. Use 0 to apply immediately; negative or non-finite values are rejected.</param>
        /// <param name="ease">Interpolation used during the transition.</param>
        public void SetSeparationRadius(float value, float duration = 0f, SwarmEase ease = SwarmEase.Linear) =>
            AnimateParameter(SwarmFloatParameter.SeparationRadius, value, duration, ease);

        /// <summary>
        /// Returns the strength of wandering motion.
        /// </summary>
        public float GetWanderStrength() => GetParameter(SwarmFloatParameter.WanderStrength);

        /// <summary>
        /// Sets the strength of wandering motion.
        /// </summary>
        /// <param name="value">Finite target value. Zero or greater. Zero disables wandering acceleration.</param>
        /// <param name="duration">Transition time in seconds. Use 0 to apply immediately; negative or non-finite values are rejected.</param>
        /// <param name="ease">Interpolation used during the transition.</param>
        public void SetWanderStrength(float value, float duration = 0f, SwarmEase ease = SwarmEase.Linear) =>
            AnimateParameter(SwarmFloatParameter.WanderStrength, value, duration, ease);

        /// <summary>
        /// Returns the base phase speed of wandering motion, in radians per second.
        /// </summary>
        public float GetWanderFrequency() => GetParameter(SwarmFloatParameter.WanderFrequency);

        /// <summary>
        /// Sets the base phase speed of wandering motion, in radians per second.
        /// </summary>
        /// <param name="value">Finite target value. Zero or greater. Zero stops the wander phase from advancing.</param>
        /// <param name="duration">Transition time in seconds. Use 0 to apply immediately; negative or non-finite values are rejected.</param>
        /// <param name="ease">Interpolation used during the transition.</param>
        public void SetWanderFrequency(float value, float duration = 0f, SwarmEase ease = SwarmEase.Linear) =>
            AnimateParameter(SwarmFloatParameter.WanderFrequency, value, duration, ease);

        /// <summary>
        /// Returns how long wandering motion retains its previous direction, in seconds.
        /// </summary>
        public float GetWanderPersistence() => GetParameter(SwarmFloatParameter.WanderPersistence);

        /// <summary>
        /// Sets how long wandering motion retains its previous direction, in seconds.
        /// </summary>
        /// <param name="value">Finite target value. Zero or greater. Zero disables direction filtering.</param>
        /// <param name="duration">Transition time in seconds. Use 0 to apply immediately; negative or non-finite values are rejected.</param>
        /// <param name="ease">Interpolation used during the transition.</param>
        public void SetWanderPersistence(float value, float duration = 0f, SwarmEase ease = SwarmEase.Linear) =>
            AnimateParameter(SwarmFloatParameter.WanderPersistence, value, duration, ease);

        /// <summary>
        /// Returns the lower limit of per-boid speed variation.
        /// </summary>
        public float GetSpeedMultiplierMin() => GetParameter(SwarmFloatParameter.SpeedMultiplierMin);

        /// <summary>
        /// Sets the lower limit of per-boid speed variation.
        /// </summary>
        /// <param name="value">Finite target value. Between 0.5 and 1.</param>
        /// <param name="duration">Transition time in seconds. Use 0 to apply immediately; negative or non-finite values are rejected.</param>
        /// <param name="ease">Interpolation used during the transition.</param>
        public void SetSpeedMultiplierMin(float value, float duration = 0f, SwarmEase ease = SwarmEase.Linear) =>
            AnimateParameter(SwarmFloatParameter.SpeedMultiplierMin, value, duration, ease);

        /// <summary>
        /// Returns the upper limit of per-boid speed variation.
        /// </summary>
        public float GetSpeedMultiplierMax() => GetParameter(SwarmFloatParameter.SpeedMultiplierMax);

        /// <summary>
        /// Sets the upper limit of per-boid speed variation.
        /// </summary>
        /// <param name="value">Finite target value. Between 1 and 1.5.</param>
        /// <param name="duration">Transition time in seconds. Use 0 to apply immediately; negative or non-finite values are rejected.</param>
        /// <param name="ease">Interpolation used during the transition.</param>
        public void SetSpeedMultiplierMax(float value, float duration = 0f, SwarmEase ease = SwarmEase.Linear) =>
            AnimateParameter(SwarmFloatParameter.SpeedMultiplierMax, value, duration, ease);

        /// <summary>
        /// Returns the clearance kept around obstacles, in world units.
        /// </summary>
        public float GetObstacleAgentRadius() => GetParameter(SwarmFloatParameter.ObstacleAgentRadius);

        /// <summary>
        /// Sets the clearance kept around obstacles, in world units.
        /// </summary>
        /// <param name="value">Finite target value. Zero or greater.</param>
        /// <param name="duration">Transition time in seconds. Use 0 to apply immediately; negative or non-finite values are rejected.</param>
        /// <param name="ease">Interpolation used during the transition.</param>
        public void SetObstacleAgentRadius(float value, float duration = 0f, SwarmEase ease = SwarmEase.Linear) =>
            AnimateParameter(SwarmFloatParameter.ObstacleAgentRadius, value, duration, ease);

        /// <summary>
        /// Returns the minimum obstacle look-ahead distance, in world units.
        /// </summary>
        public float GetObstacleDetectionDistance() =>
            GetParameter(SwarmFloatParameter.ObstacleDetectionDistance);

        /// <summary>
        /// Sets the minimum obstacle look-ahead distance, in world units.
        /// </summary>
        /// <param name="value">Finite target value. At least 0.01. Actual look-ahead can grow to allow enough turning room.</param>
        /// <param name="duration">Transition time in seconds. Use 0 to apply immediately; negative or non-finite values are rejected.</param>
        /// <param name="ease">Interpolation used during the transition.</param>
        public void SetObstacleDetectionDistance(float value, float duration = 0f, SwarmEase ease = SwarmEase.Linear) =>
            AnimateParameter(SwarmFloatParameter.ObstacleDetectionDistance, value, duration, ease);

        /// <summary>
        /// Returns the spread of the eight avoidance probes, in degrees.
        /// </summary>
        public float GetObstacleProbeAngle() => GetParameter(SwarmFloatParameter.ObstacleProbeAngle);

        /// <summary>
        /// Sets the spread of the eight avoidance probes, in degrees.
        /// </summary>
        /// <param name="value">Finite target value. Between 10 and 85.</param>
        /// <param name="duration">Transition time in seconds. Use 0 to apply immediately; negative or non-finite values are rejected.</param>
        /// <param name="ease">Interpolation used during the transition.</param>
        public void SetObstacleProbeAngle(float value, float duration = 0f, SwarmEase ease = SwarmEase.Linear) =>
            AnimateParameter(SwarmFloatParameter.ObstacleProbeAngle, value, duration, ease);

        /// <summary>
        /// Returns the maximum turn rate during obstacle avoidance, in degrees per second.
        /// </summary>
        public float GetObstacleMaxTurnRate() => GetParameter(SwarmFloatParameter.ObstacleMaxTurnRate);

        /// <summary>
        /// Sets the maximum turn rate during obstacle avoidance, in degrees per second.
        /// </summary>
        /// <param name="value">Finite target value. Between 1 and 1080.</param>
        /// <param name="duration">Transition time in seconds. Use 0 to apply immediately; negative or non-finite values are rejected.</param>
        /// <param name="ease">Interpolation used during the transition.</param>
        public void SetObstacleMaxTurnRate(float value, float duration = 0f, SwarmEase ease = SwarmEase.Linear) =>
            AnimateParameter(SwarmFloatParameter.ObstacleMaxTurnRate, value, duration, ease);

        /// <summary>
        /// Returns the lowest speed allowed during obstacle avoidance, as a fraction of the boid's speed
        /// limit.
        /// </summary>
        public float GetObstacleMinSpeedFactor() =>
            GetParameter(SwarmFloatParameter.ObstacleMinSpeedFactor);

        /// <summary>
        /// Sets the lowest speed allowed during obstacle avoidance, as a fraction of the boid's speed
        /// limit.
        /// </summary>
        /// <param name="value">Finite target value. Between 0.05 and 1.</param>
        /// <param name="duration">Transition time in seconds. Use 0 to apply immediately; negative or non-finite values are rejected.</param>
        /// <param name="ease">Interpolation used during the transition.</param>
        public void SetObstacleMinSpeedFactor(float value, float duration = 0f, SwarmEase ease = SwarmEase.Linear) =>
            AnimateParameter(SwarmFloatParameter.ObstacleMinSpeedFactor, value, duration, ease);

        #endregion

        #region Movement presets

        /// <summary>
        /// Movement preset assigned to this system.
        /// </summary>
        public SwarmPresetAsset Preset => preset;

        /// <summary>
        /// Whether the assigned movement preset exists and contains valid settings.
        /// </summary>
        public bool CanApplyPreset => preset && preset.IsValid;

        /// <summary>
        /// Applies the assigned movement preset and cancels numeric transitions without respawning boids.
        /// Does nothing if the preset is missing or invalid.
        /// </summary>
        public void ApplyPreset()
        {
            if (!CanApplyPreset)
                return;
            ApplyPresetData(preset.CreateDataCopy());
        }

        /// <summary>
        /// Applies a movement preset and cancels numeric transitions without respawning boids. Throws
        /// ArgumentException if the supplied preset is missing or invalid.
        /// </summary>
        public void ApplyPreset(SwarmPresetAsset runtimePreset)
        {
            if (!runtimePreset || !runtimePreset.IsValid)
                throw new ArgumentException("A valid Movement preset is required.", nameof(runtimePreset));

            ApplyPresetData(runtimePreset.CreateDataCopy());
        }

        /// <summary>
        /// Restores movement and avoidance settings and cancels numeric transitions without respawning
        /// boids. In the Editor, uses the bundled default preset when available; otherwise uses the
        /// built-in defaults.
        /// </summary>
        public void ResetMovementToDefaults()
        {
            var defaults = SwarmPresetData.CreateDefaults();
#if UNITY_EDITOR
            var path = AssetDatabase.GUIDToAssetPath(DefaultPresetGuid);

            if (!string.IsNullOrEmpty(path))
            {
                var defaultAsset = AssetDatabase.LoadAssetAtPath<SwarmPresetAsset>(path);

                if (defaultAsset && defaultAsset.IsValid)
                    defaults = defaultAsset.CreateDataCopy();
            }

#endif

            ApplyPresetData(defaults);
        }

        #endregion

        #region Habitat volume

        /// <summary>
        /// Selects a box volume with the given full dimensions in world units. Each dimension must be at
        /// least 0.01. Shrinking a hard boundary can move boids back inside.
        /// </summary>
        public void SetVolumeBox(Vector3 size)
        {
            RequireVector(size, 0.01f, nameof(size));
            boundsSize = size;
            volumeShape = SwarmVolumeShape.Box;
        }

        /// <summary>
        /// Selects a spherical volume with the given radius in world units. Radius must be at least 0.01.
        /// </summary>
        public void SetVolumeSphere(float radius)
        {
            RequireRange(radius, 0.01f, float.MaxValue, nameof(radius));
            volumeRadius = radius;
            volumeShape = SwarmVolumeShape.Sphere;
        }

        /// <summary>
        /// Selects a capsule volume in world units. Radius must be at least 0.01; full height, including
        /// both caps, must be at least twice the radius.
        /// </summary>
        public void SetVolumeCapsule(float radius, float height)
        {
            RequireRange(radius, 0.01f, float.MaxValue / 2f, nameof(radius));
            RequireRange(height, radius * 2f, float.MaxValue, nameof(height));
            volumeRadius = radius;
            volumeHeight = height;
            volumeShape = SwarmVolumeShape.Capsule;
        }

        /// <summary>
        /// Selects a cylindrical volume in world units. Radius must be at least 0.01 and full height at
        /// least 0.02.
        /// </summary>
        public void SetVolumeCylinder(float radius, float height)
        {
            RequireRange(radius, 0.01f, float.MaxValue, nameof(radius));
            RequireRange(height, 0.02f, float.MaxValue, nameof(height));
            volumeRadius = radius;
            volumeHeight = height;
            volumeShape = SwarmVolumeShape.Cylinder;
        }

        /// <summary>
        /// Returns the selected volume shape.
        /// </summary>
        public SwarmVolumeShape GetVolumeShape() => volumeShape;

        /// <summary>
        /// Returns the box volume's full dimensions in world units.
        /// </summary>
        public Vector3 GetVolumeSize() => boundsSize;

        /// <summary>
        /// Returns the configured radius for Sphere, Capsule or Cylinder.
        /// </summary>
        public float GetVolumeRadius() => volumeRadius;

        /// <summary>
        /// Returns the configured full height for Capsule or Cylinder.
        /// </summary>
        public float GetVolumeHeight() => volumeHeight;

        /// <summary>
        /// Sets whether simple volume shapes use their origin's rotation. Does not affect spheres.
        /// </summary>
        public void SetVolumeUseRotation(bool enable) => volumeUseRotation = enable;

        /// <summary>
        /// Allows boids outside the volume to steer back gradually. When disabled, the volume keeps their
        /// positions inside its boundary.
        /// </summary>
        public void SetVolumeAllowTemporaryExit(bool enable) => volumeAllowTemporaryExit = enable;

        /// <summary>
        /// Returns whether boids may temporarily leave the volume.
        /// </summary>
        public bool GetVolumeAllowTemporaryExit() => volumeAllowTemporaryExit;

        /// <summary>
        /// Returns how quickly the return force grows with distance outside the volume.
        /// </summary>
        public float GetVolumeReturnGrowth() => GetParameter(SwarmFloatParameter.VolumeReturnGrowth);

        /// <summary>
        /// Sets how quickly the return force grows with distance outside the volume.
        /// </summary>
        /// <param name="value">Finite target value. Zero or greater. Used when temporary exits are allowed.</param>
        /// <param name="duration">Transition time in seconds. Use 0 to apply immediately; negative or non-finite values are rejected.</param>
        /// <param name="ease">Interpolation used during the transition.</param>
        public void SetVolumeReturnGrowth(float value, float duration = 0f, SwarmEase ease = SwarmEase.Linear) =>
            AnimateParameter(SwarmFloatParameter.VolumeReturnGrowth, value, duration, ease);

        /// <summary>
        /// Returns the width of the soft steering zone near the volume boundary, in world units.
        /// </summary>
        public float GetVolumeMargin() => GetParameter(SwarmFloatParameter.VolumeMargin);

        /// <summary>
        /// Sets the width of the soft steering zone near the volume boundary, in world units.
        /// </summary>
        /// <param name="value">Finite target value. Zero or greater.</param>
        /// <param name="duration">Transition time in seconds. Use 0 to apply immediately; negative or non-finite values are rejected.</param>
        /// <param name="ease">Interpolation used during the transition.</param>
        public void SetVolumeMargin(float value, float duration = 0f, SwarmEase ease = SwarmEase.Linear) =>
            AnimateParameter(SwarmFloatParameter.VolumeMargin, value, duration, ease);

        /// <summary>
        /// Returns the strength multiplier for steering away from the volume boundary.
        /// </summary>
        public float GetVolumeWeight() => GetParameter(SwarmFloatParameter.VolumeWeight);

        /// <summary>
        /// Sets the strength multiplier for steering away from the volume boundary.
        /// </summary>
        /// <param name="value">Finite target value. Zero or greater.</param>
        /// <param name="duration">Transition time in seconds. Use 0 to apply immediately; negative or non-finite values are rejected.</param>
        /// <param name="ease">Interpolation used during the transition.</param>
        public void SetVolumeWeight(float value, float duration = 0f, SwarmEase ease = SwarmEase.Linear) =>
            AnimateParameter(SwarmFloatParameter.VolumeWeight, value, duration, ease);

        /// <summary>
        /// Returns the acceleration limit for normal boundary steering, in world units per second squared.
        /// </summary>
        public float GetVolumeMaxForce() => GetParameter(SwarmFloatParameter.VolumeMaxForce);

        /// <summary>
        /// Sets the acceleration limit for normal boundary steering, in world units per second squared.
        /// </summary>
        /// <param name="value">Finite target value. At least 0.01. Also sets the base recovery strength when temporary exits are allowed.</param>
        /// <param name="duration">Transition time in seconds. Use 0 to apply immediately; negative or non-finite values are rejected.</param>
        /// <param name="ease">Interpolation used during the transition.</param>
        public void SetVolumeMaxForce(float value, float duration = 0f, SwarmEase ease = SwarmEase.Linear) =>
            AnimateParameter(SwarmFloatParameter.VolumeMaxForce, value, duration, ease);

        /// <summary>
        /// Returns how far ahead boundary steering predicts a boid's position, in seconds.
        /// </summary>
        public float GetVolumeLookAhead() => GetParameter(SwarmFloatParameter.VolumeLookAhead);

        /// <summary>
        /// Sets how far ahead boundary steering predicts a boid's position, in seconds.
        /// </summary>
        /// <param name="value">Finite target value. Zero or greater.</param>
        /// <param name="duration">Transition time in seconds. Use 0 to apply immediately; negative or non-finite values are rejected.</param>
        /// <param name="ease">Interpolation used during the transition.</param>
        public void SetVolumeLookAhead(float value, float duration = 0f, SwarmEase ease = SwarmEase.Linear) =>
            AnimateParameter(SwarmFloatParameter.VolumeLookAhead, value, duration, ease);

        /// <summary>
        /// Returns the volume's rotation setting.
        /// </summary>
        public bool GetVolumeUseRotation() => volumeUseRotation;

        #endregion

        #region World and obstacles

        /// <summary>
        /// Returns the world that supplies obstacles, or null.
        /// </summary>
        public SwarmWorld GetWorld() => world;

        /// <summary>
        /// Assigns a world without respawning boids. Assigning the same world does nothing. Null removes the world.
        /// </summary>
        public void SetWorld(SwarmWorld value)
        {
            if (world == value)
                return;

            world = value;
        }

        /// <summary>
        /// Registers an existing obstacle in the assigned world. Also affects other swarms using that
        /// world. Requires a non-null zone and an assigned world; duplicate references are ignored.
        /// </summary>
        public void AddObstacle(SwarmObstacleZone zone)
        {
            if (!zone)
                throw new ArgumentNullException(nameof(zone));

            RequireWorld().AddObstacle(zone);
        }

        /// <summary>
        /// Removes an obstacle from the assigned world without destroying its object. Also affects other
        /// swarms using that world. Null is ignored; otherwise a world must be assigned.
        /// </summary>
        public void RemoveObstacle(SwarmObstacleZone zone)
        {
            if (!zone)
                return;

            RequireWorld().RemoveObstacle(zone);
        }

        /// <summary>
        /// Returns a read-only list of obstacles registered in the world, or an empty list when no world is
        /// assigned.
        /// </summary>
        public IReadOnlyList<SwarmObstacleZone> GetObstacles() =>
            world ? world.GetObstacleZones() : Array.Empty<SwarmObstacleZone>();

        #endregion

        #region Lifetime and population events

        /// <summary>
        /// Raised once all population slots have spawned and every boid has died. Detection uses
        /// asynchronous GPU readback. Calling Stop does not raise this event.
        /// </summary>
        public event Action<SwarmSystem> AllBoidsDead;

        /// <summary>
        /// Whether AllBoidsDead has fired during the current run.
        /// </summary>
        public bool AllBoidsDeadFired { get; private set; }

        /// <summary>
        /// Whether boids can die when their age reaches the lifetime assigned to them.
        /// </summary>
        public bool LifetimeEnabled => lifetimeEnabled;

        /// <summary>
        /// Lower lifetime limit, in seconds.
        /// </summary>
        public float LifetimeMin => lifetimeMin;

        /// <summary>
        /// Upper lifetime limit, in seconds.
        /// </summary>
        public float LifetimeMax => lifetimeMax;

        /// <summary>
        /// Changes lifetime limits without resetting boid ages. Enabling lifetime or reducing its limits
        /// can kill existing boids immediately. Dead boids stay dead. Limits must be finite and satisfy
        /// 0.01 &lt;= minSeconds &lt;= maxSeconds.
        /// </summary>
        public void SetLifetime(bool enable, float minSeconds, float maxSeconds)
        {
            if (!ValidFinite(minSeconds) || !ValidFinite(maxSeconds) || minSeconds < 0.01f ||
                maxSeconds < minSeconds)
                throw new ArgumentOutOfRangeException(nameof(minSeconds),
                    "Use finite lifetime seconds: 0.01 <= min <= max.");

            lifetimeMin = minSeconds;
            lifetimeMax = maxSeconds;
            lifetimeEnabled = enable;
        }

        #endregion

        #region Read-only visual mesh

        /// <summary>
        /// Assigned source mesh. The source asset is not modified to correct its orientation.
        /// </summary>
        public Mesh SourceMesh => sourceMesh;

        /// <summary>
        /// Mesh available for VFX binding: the source mesh or its prepared orientation copy. Returns null
        /// when no suitable mesh is available.
        /// </summary>
        public Mesh ActiveVisualMesh
        {
            get
            {
                if (!sourceMesh || !SwarmMeshOrientation.IsValid(meshForwardAxis, meshUpAxis))
                    return null;

                if (SwarmMeshOrientation.IsCanonical(meshForwardAxis, meshUpAxis))
                    return sourceMesh;

                return preparedMeshSource == sourceMesh && preparedMeshForwardAxis == meshForwardAxis &&
                       preparedMeshUpAxis == meshUpAxis
                    ? preparedMesh
                    : null;
            }
        }

        #endregion

        #region Editor support

#if UNITY_EDITOR

        /// <summary>
        /// Axis that points toward the source mesh's nose.
        /// </summary>
        public SwarmMeshAxis MeshForwardAxis => meshForwardAxis;

        /// <summary>
        /// Axis that points upward on the source mesh.
        /// </summary>
        public SwarmMeshAxis MeshUpAxis => meshUpAxis;

        /// <summary>
        /// Orientation-corrected mesh created by the Editor, or null when no copy is available.
        /// </summary>
        public Mesh PreparedMesh => preparedMesh;
#else
        internal SwarmMeshAxis MeshForwardAxis => meshForwardAxis;

        internal SwarmMeshAxis MeshUpAxis => meshUpAxis;

        internal Mesh PreparedMesh => preparedMesh;
#endif

        #endregion
    }
}
