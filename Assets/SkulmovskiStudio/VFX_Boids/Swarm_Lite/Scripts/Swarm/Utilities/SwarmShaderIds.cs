// -----------------------------------------------------------------------------
// SwarmShaderIds.cs
//
// Copyright (c) [2026] Skulmovski Studio. All rights reserved.
// [Skulmovski Studio / https://skulmovski.studio/]
//
// Redistribution or resale outside of its original distribution channel is
// not permitted without written permission from Skulmovski Studio.
// -----------------------------------------------------------------------------

using UnityEngine;

namespace SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm.Utilities
{
    internal static class SwarmShaderIds
    {
        internal static readonly int ReadBoids = Shader.PropertyToID("_ReadBoids");
        internal static readonly int WriteBoids = Shader.PropertyToID("_WriteBoids");
        internal static readonly int BoidCount = Shader.PropertyToID("_BoidCount");

        internal static readonly int DeltaTime = Shader.PropertyToID("_DeltaTime");
        internal static readonly int TimeValue = Shader.PropertyToID("_TimeValue");

        internal static readonly int NeighborRadius = Shader.PropertyToID("_NeighborRadius");
        internal static readonly int SeparationRadius = Shader.PropertyToID("_SeparationRadius");

        internal static readonly int CohesionWeight = Shader.PropertyToID("_CohesionWeight");
        internal static readonly int AlignmentWeight = Shader.PropertyToID("_AlignmentWeight");
        internal static readonly int SeparationWeight = Shader.PropertyToID("_SeparationWeight");

        internal static readonly int MaxSpeed = Shader.PropertyToID("_MaxSpeed");
        internal static readonly int MaxForce = Shader.PropertyToID("_MaxForce");

        internal static readonly int WanderStrength = Shader.PropertyToID("_WanderStrength");
        internal static readonly int WanderFrequency = Shader.PropertyToID("_WanderFrequency");
        internal static readonly int WanderPersistence = Shader.PropertyToID("_WanderPersistence");
        internal static readonly int AccelerationResponse = Shader.PropertyToID("_AccelerationResponse");

        internal static readonly int SpeedMultiplierMin = Shader.PropertyToID("_SpeedMultiplierMin");
        internal static readonly int SpeedMultiplierMax = Shader.PropertyToID("_SpeedMultiplierMax");

        internal static readonly int ReadWanderState = Shader.PropertyToID("_ReadWanderState");
        internal static readonly int WriteWanderState = Shader.PropertyToID("_WriteWanderState");

        internal static readonly int ReadObstacleRoute = Shader.PropertyToID("_ReadObstacleRoute");
        internal static readonly int WriteObstacleRoute = Shader.PropertyToID("_WriteObstacleRoute");

        internal static readonly int BoundsCenter = Shader.PropertyToID("_BoundsCenter");
        internal static readonly int BoundsExtents = Shader.PropertyToID("_BoundsExtents");
        internal static readonly int BoundsMargin = Shader.PropertyToID("_BoundsMargin");
        internal static readonly int BoundsWeight = Shader.PropertyToID("_BoundsWeight");
        internal static readonly int BoundsMaxForce = Shader.PropertyToID("_BoundsMaxForce");
        internal static readonly int BoundsLookAhead = Shader.PropertyToID("_BoundsLookAhead");

        internal static readonly int ObstacleAgentRadius = Shader.PropertyToID("_ObstacleAgentRadius");
        internal static readonly int ObstacleDetectionDistance = Shader.PropertyToID("_ObstacleDetectionDistance");
        internal static readonly int ObstacleProbeAngle = Shader.PropertyToID("_ObstacleProbeAngle");
        internal static readonly int ObstacleMaxTurnRate = Shader.PropertyToID("_ObstacleMaxTurnRate");
        internal static readonly int ObstacleMinSpeedFactor = Shader.PropertyToID("_ObstacleMinSpeedFactor");

        internal static readonly int StaticObstacles = Shader.PropertyToID("_StaticObstacles");
        internal static readonly int StaticObstacleCount = Shader.PropertyToID("_StaticObstacleCount");

        internal static readonly int DynamicObstacles = Shader.PropertyToID("_DynamicObstacles");
        internal static readonly int DynamicObstacleCount = Shader.PropertyToID("_DynamicObstacleCount");

        internal static readonly int VFXBoidBuffer = Shader.PropertyToID("BoidBuffer");
        internal static readonly int VFXBoidCount = Shader.PropertyToID("BoidCount");

        internal static readonly int VolumeReturnGrowth = Shader.PropertyToID("_VolumeReturnGrowth");

        internal static readonly int ReadLifecycle = Shader.PropertyToID("_ReadLifecycle");
        internal static readonly int WriteLifecycle = Shader.PropertyToID("_WriteLifecycle");
        internal static readonly int ReadAlive = Shader.PropertyToID("_ReadAlive");
        internal static readonly int WriteAlive = Shader.PropertyToID("_WriteAlive");
        internal static readonly int LifetimeEnabled = Shader.PropertyToID("_LifetimeEnabled");
        internal static readonly int LifetimeMin = Shader.PropertyToID("_LifetimeMin");
        internal static readonly int LifetimeMax = Shader.PropertyToID("_LifetimeMax");
        internal static readonly int LifecycleActiveBoids = Shader.PropertyToID("_LifecycleActiveBoids");
        internal static readonly int LifecycleCounts = Shader.PropertyToID("_LifecycleCounts");
        internal static readonly int VFXLifecycleBuffer = Shader.PropertyToID("SwarmLifecycleBuffer");

        internal static readonly int VFXMesh = Shader.PropertyToID("Mesh");

        internal static readonly int VolumeShape = Shader.PropertyToID("_VolumeShape");
        internal static readonly int VolumeRotation = Shader.PropertyToID("_VolumeRotation");
        internal static readonly int VolumeRadius = Shader.PropertyToID("_VolumeRadius");
        internal static readonly int VolumeHeight = Shader.PropertyToID("_VolumeHeight");
        internal static readonly int VolumeAllowExit = Shader.PropertyToID("_VolumeAllowExit");
    }
}
