// -----------------------------------------------------------------------------
// SwarmSystem.Runtime.cs
//
// Copyright (c) [2026] Skulmovski Studio. All rights reserved.
// [Skulmovski Studio / https://skulmovski.studio/]
//
// Redistribution or resale outside of its original distribution channel is
// not permitted without written permission from Skulmovski Studio.
// -----------------------------------------------------------------------------

using System;
using SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm.Space;
using SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm.Utilities;
using UnityEngine;
using UnityEngine.VFX;

namespace SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm
{
    public partial class SwarmSystem
    {
        private enum SwarmFloatParameter
        {
            WanderStrength,
            WanderFrequency,
            WanderPersistence,
            Cohesion,
            Alignment,
            Separation,
            NeighborRadius,
            SeparationRadius,
            MaxSpeed,
            MaxForce,
            AccelerationResponse,
            VolumeReturnGrowth,
            VolumeMargin,
            VolumeWeight,
            VolumeMaxForce,
            VolumeLookAhead,
            SpeedMultiplierMin,
            SpeedMultiplierMax,
            ObstacleAgentRadius,
            ObstacleDetectionDistance,
            ObstacleProbeAngle,
            ObstacleMaxTurnRate,
            ObstacleMinSpeedFactor,
            Count
        }

        private SwarmRuntimeTween[] _parameterTweens;
        private VisualEffect _stoppedEffect;
        private Renderer _stoppedRenderer;

        private float GetParameter(SwarmFloatParameter parameter) => parameter switch
        {
            SwarmFloatParameter.WanderStrength => wanderStrength,
            SwarmFloatParameter.WanderFrequency => wanderFrequency,
            SwarmFloatParameter.WanderPersistence => wanderPersistence,
            SwarmFloatParameter.Cohesion => cohesionWeight,
            SwarmFloatParameter.Alignment => alignmentWeight,
            SwarmFloatParameter.Separation => separationWeight,
            SwarmFloatParameter.NeighborRadius => neighborRadius,
            SwarmFloatParameter.SeparationRadius => separationRadius,
            SwarmFloatParameter.MaxSpeed => maxSpeed,
            SwarmFloatParameter.MaxForce => maxForce,
            SwarmFloatParameter.AccelerationResponse => accelerationResponse,
            SwarmFloatParameter.VolumeReturnGrowth => volumeReturnGrowth,
            SwarmFloatParameter.VolumeMargin => boundsMargin,
            SwarmFloatParameter.VolumeWeight => boundsWeight,
            SwarmFloatParameter.VolumeMaxForce => boundsMaxForce,
            SwarmFloatParameter.VolumeLookAhead => boundsLookAhead,
            SwarmFloatParameter.SpeedMultiplierMin => speedMultiplierMin,
            SwarmFloatParameter.SpeedMultiplierMax => speedMultiplierMax,
            SwarmFloatParameter.ObstacleAgentRadius => obstacleAgentRadius,
            SwarmFloatParameter.ObstacleDetectionDistance => obstacleDetectionDistance,
            SwarmFloatParameter.ObstacleProbeAngle => obstacleProbeAngle,
            SwarmFloatParameter.ObstacleMaxTurnRate => obstacleMaxTurnRate,
            SwarmFloatParameter.ObstacleMinSpeedFactor => obstacleMinSpeedFactor,
            _ => throw new ArgumentOutOfRangeException(nameof(parameter))
        };

        private float ValidateRuntimeParameter(SwarmFloatParameter p, float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
                throw new ArgumentOutOfRangeException(nameof(value), "Value must be finite.");

            ValidateRuntimeParameterMinimum(p, value);

            if (ExceedsRuntimeParameterMaximum(p, value))
                throw new ArgumentOutOfRangeException(nameof(value), "Value exceeds the parameter's maximum.");

            ValidateRuntimeParameterRelationships(p, value);

            return value;
        }

        private void WriteParameter(SwarmFloatParameter p, float value)
        {
            switch (p)
            {
                case SwarmFloatParameter.WanderStrength:
                    wanderStrength = value;
                    break;
                case SwarmFloatParameter.WanderFrequency:
                    wanderFrequency = value;
                    break;
                case SwarmFloatParameter.WanderPersistence:
                    wanderPersistence = value;
                    break;
                case SwarmFloatParameter.Cohesion:
                    cohesionWeight = value;
                    break;
                case SwarmFloatParameter.Alignment:
                    alignmentWeight = value;
                    break;
                case SwarmFloatParameter.Separation:
                    separationWeight = value;
                    break;
                case SwarmFloatParameter.NeighborRadius:
                    neighborRadius = value;
                    break;
                case SwarmFloatParameter.SeparationRadius:
                    separationRadius = value;
                    break;
                case SwarmFloatParameter.MaxSpeed:
                    maxSpeed = value;
                    break;
                case SwarmFloatParameter.MaxForce:
                    maxForce = value;
                    break;
                case SwarmFloatParameter.AccelerationResponse:
                    accelerationResponse = value;
                    break;
                case SwarmFloatParameter.VolumeReturnGrowth:
                    volumeReturnGrowth = value;
                    break;
                case SwarmFloatParameter.VolumeMargin:
                    boundsMargin = value;
                    break;
                case SwarmFloatParameter.VolumeWeight:
                    boundsWeight = value;
                    break;
                case SwarmFloatParameter.VolumeMaxForce:
                    boundsMaxForce = value;
                    break;
                case SwarmFloatParameter.VolumeLookAhead:
                    boundsLookAhead = value;
                    break;
                case SwarmFloatParameter.SpeedMultiplierMin:
                    speedMultiplierMin = value;
                    break;
                case SwarmFloatParameter.SpeedMultiplierMax:
                    speedMultiplierMax = value;
                    break;
                case SwarmFloatParameter.ObstacleAgentRadius:
                    obstacleAgentRadius = value;
                    break;
                case SwarmFloatParameter.ObstacleDetectionDistance:
                    obstacleDetectionDistance = value;
                    break;
                case SwarmFloatParameter.ObstacleProbeAngle:
                    obstacleProbeAngle = value;
                    break;
                case SwarmFloatParameter.ObstacleMaxTurnRate:
                    obstacleMaxTurnRate = value;
                    break;
                case SwarmFloatParameter.ObstacleMinSpeedFactor:
                    obstacleMinSpeedFactor = value;
                    break;
                case SwarmFloatParameter.Count:
                default:
                    throw new ArgumentOutOfRangeException(nameof(p));
            }
        }

        private void CancelAllRuntimeAnimations()
        {
            if (_parameterTweens == null)
                return;

            for (var i = 0; i < _parameterTweens.Length; i++)
                _parameterTweens[i].Cancel();
        }

        private void EnsureTweens()
        {
            if (_parameterTweens is not { Length: (int)SwarmFloatParameter.Count })
                _parameterTweens = new SwarmRuntimeTween[(int)SwarmFloatParameter.Count];
        }

        private void SetParameter(SwarmFloatParameter p, float value)
        {
            ValidateRuntimeParameter(p, value);
            EnsureTweens();

            _parameterTweens[(int)p].Cancel();

            WriteParameter(p, value);
        }

        private void AnimateParameter(SwarmFloatParameter p, float value, float duration,
            SwarmEase ease = SwarmEase.Linear)
        {
            ValidateRuntimeParameter(p, value);

            if (!ValidFinite(duration) || duration < 0f)
                throw new ArgumentOutOfRangeException(nameof(duration));

            if (ease != SwarmEase.Linear && ease != SwarmEase.Smooth)
                throw new ArgumentOutOfRangeException(nameof(ease));

            if (duration <= 0f)
            {
                SetParameter(p, value);

                return;
            }

            EnsureTweens();

            _parameterTweens[(int)p].Start(GetParameter(p), value, duration, ease);
        }

        private void CancelParameterAnimation(SwarmFloatParameter p)
        {
            GetParameter(p);

            _parameterTweens?[(int)p].Cancel();
        }

        private void AdvanceRuntimeParameters(float dt)
        {
            if (_parameterTweens == null)
                return;

            for (var i = 0; i < _parameterTweens.Length; i++)
            {
                if (!_parameterTweens[i].Active)
                    continue;

                AdvanceRuntimeParameter(i, dt);
            }
        }

        private void StartPlayback()
        {
            if (IsPlaying)
                return;

            if (!isActiveAndEnabled)
                throw new InvalidOperationException("Enable the SwarmSystem and its GameObject before calling Play.");

            IsPlaying = true;
            _rebuildRequested = true;
        }

        private void StopPlayback()
        {
            IsPlaying = false;

            CancelAllRuntimeAnimations();
            HideAndClearVisualEffect();
            ResetMeshBindingCache();
            ReleaseBuffers();

            _rebuildRequested = true;
        }

        private void HideAndClearVisualEffect()
        {
            if (!visualEffect)
                return;

            if (_stoppedEffect == visualEffect)
            {
                if (_stoppedRenderer)
                    _stoppedRenderer.enabled = false;

                visualEffect.enabled = false;

                return;
            }

            _stoppedEffect = visualEffect;
            _stoppedRenderer = visualEffect.GetComponent<Renderer>();

            if (_stoppedRenderer)
                _stoppedRenderer.enabled = false;

            visualEffect.Stop();
            visualEffect.Reinit();
            visualEffect.Stop();
            visualEffect.enabled = false;
        }

        private void RestoreVisualEffectAfterStop()
        {
            if (visualEffect)
            {
                visualEffect.enabled = true;

                var renderer1 = visualEffect.GetComponent<Renderer>();

                if (renderer1)
                    renderer1.enabled = true;
            }

            _stoppedRenderer = null;
            _stoppedEffect = null;
        }

        private static void RequireRange(float value, float minimum, float maximum, string parameter)
        {
            if (!ValidFinite(value) || value < minimum || value > maximum)
                throw new ArgumentOutOfRangeException(
                    parameter,
                    $"Use a finite value in [{minimum}, {maximum}].");
        }

        private static void RequireVector(Vector3 value, float minimum, string parameter)
        {
            RequireRange(value.x, minimum, float.MaxValue, parameter);
            RequireRange(value.y, minimum, float.MaxValue, parameter);
            RequireRange(value.z, minimum, float.MaxValue, parameter);
        }

        private SwarmWorld RequireWorld()
        {
            return !world
                ? throw new InvalidOperationException("Assign a SwarmWorld before registering obstacles.")
                : world;
        }


        private static void ValidateRuntimeParameterMinimum(SwarmFloatParameter p, float value)
        {
            var minimum = p switch
            {
                SwarmFloatParameter.NeighborRadius or SwarmFloatParameter.SeparationRadius
                    or SwarmFloatParameter.MaxSpeed or SwarmFloatParameter.MaxForce
                    or SwarmFloatParameter.VolumeMaxForce => 0.01f,
                SwarmFloatParameter.SpeedMultiplierMin => 0.5f,
                SwarmFloatParameter.SpeedMultiplierMax => 1f,
                SwarmFloatParameter.ObstacleAgentRadius => 0f,
                SwarmFloatParameter.ObstacleDetectionDistance => 0.01f,
                SwarmFloatParameter.ObstacleProbeAngle => 10f,
                SwarmFloatParameter.ObstacleMaxTurnRate => 1f,
                SwarmFloatParameter.ObstacleMinSpeedFactor => 0.05f,
                SwarmFloatParameter.WanderStrength or SwarmFloatParameter.WanderFrequency
                    or SwarmFloatParameter.WanderPersistence or SwarmFloatParameter.Cohesion
                    or SwarmFloatParameter.Alignment or SwarmFloatParameter.Separation
                    or SwarmFloatParameter.AccelerationResponse or SwarmFloatParameter.VolumeReturnGrowth
                    or SwarmFloatParameter.VolumeMargin or SwarmFloatParameter.VolumeWeight
                    or SwarmFloatParameter.VolumeLookAhead
                    => 0f,
                _ => throw new ArgumentOutOfRangeException(nameof(p))
            };

            if (value < minimum)
                throw new ArgumentOutOfRangeException(nameof(value), "Value violates the parameter's minimum.");
        }

        private static bool ExceedsRuntimeParameterMaximum(SwarmFloatParameter p, float value) =>
            p == SwarmFloatParameter.SpeedMultiplierMin && value > 1f ||
            p == SwarmFloatParameter.SpeedMultiplierMax && value > 1.5f ||
            p == SwarmFloatParameter.ObstacleProbeAngle && value > 85f ||
            p == SwarmFloatParameter.ObstacleMaxTurnRate && value > 1080f ||
            p == SwarmFloatParameter.ObstacleMinSpeedFactor && value > 1f;

        private void ValidateRuntimeParameterRelationships(SwarmFloatParameter p, float value)
        {
            switch (p)
            {
                case SwarmFloatParameter.SeparationRadius when value > neighborRadius:
                    throw new ArgumentOutOfRangeException(
                        nameof(value),
                        "Separation Radius cannot exceed Neighbor Radius.");
                case SwarmFloatParameter.NeighborRadius when value < separationRadius:
                    throw new ArgumentOutOfRangeException(
                        nameof(value),
                        "Neighbor Radius cannot be less than Separation Radius.");
                case SwarmFloatParameter.SeparationRadius:
                case SwarmFloatParameter.NeighborRadius:
                case SwarmFloatParameter.WanderStrength:
                case SwarmFloatParameter.WanderFrequency:
                case SwarmFloatParameter.WanderPersistence:
                case SwarmFloatParameter.Cohesion:
                case SwarmFloatParameter.Alignment:
                case SwarmFloatParameter.Separation:
                case SwarmFloatParameter.MaxSpeed:
                case SwarmFloatParameter.MaxForce:
                case SwarmFloatParameter.AccelerationResponse:
                case SwarmFloatParameter.VolumeReturnGrowth:
                case SwarmFloatParameter.VolumeMargin:
                case SwarmFloatParameter.VolumeWeight:
                case SwarmFloatParameter.VolumeMaxForce:
                case SwarmFloatParameter.VolumeLookAhead:
                case SwarmFloatParameter.SpeedMultiplierMin:
                case SwarmFloatParameter.SpeedMultiplierMax:
                case SwarmFloatParameter.ObstacleAgentRadius:
                case SwarmFloatParameter.ObstacleDetectionDistance:
                case SwarmFloatParameter.ObstacleProbeAngle:
                case SwarmFloatParameter.ObstacleMaxTurnRate:
                case SwarmFloatParameter.ObstacleMinSpeedFactor:
                case SwarmFloatParameter.Count:
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(p), p, null);
            }
        }

        private void AdvanceRuntimeParameter(int i, float dt)
        {
            var p = (SwarmFloatParameter)i;
            var value = _parameterTweens[i].Advance(dt);

            switch (p)
            {
                case SwarmFloatParameter.SeparationRadius:
                    value = Mathf.Min(value, neighborRadius);
                    break;
                case SwarmFloatParameter.NeighborRadius:
                    value = Mathf.Max(value, separationRadius);
                    break;
                case SwarmFloatParameter.WanderStrength:
                case SwarmFloatParameter.WanderFrequency:
                case SwarmFloatParameter.WanderPersistence:
                case SwarmFloatParameter.Cohesion:
                case SwarmFloatParameter.Alignment:
                case SwarmFloatParameter.Separation:
                case SwarmFloatParameter.MaxSpeed:
                case SwarmFloatParameter.MaxForce:
                case SwarmFloatParameter.AccelerationResponse:
                case SwarmFloatParameter.VolumeReturnGrowth:
                case SwarmFloatParameter.VolumeMargin:
                case SwarmFloatParameter.VolumeWeight:
                case SwarmFloatParameter.VolumeMaxForce:
                case SwarmFloatParameter.VolumeLookAhead:
                case SwarmFloatParameter.SpeedMultiplierMin:
                case SwarmFloatParameter.SpeedMultiplierMax:
                case SwarmFloatParameter.ObstacleAgentRadius:
                case SwarmFloatParameter.ObstacleDetectionDistance:
                case SwarmFloatParameter.ObstacleProbeAngle:
                case SwarmFloatParameter.ObstacleMaxTurnRate:
                case SwarmFloatParameter.ObstacleMinSpeedFactor:
                case SwarmFloatParameter.Count:
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }

            WriteParameter(p, value);
        }
    }
}
