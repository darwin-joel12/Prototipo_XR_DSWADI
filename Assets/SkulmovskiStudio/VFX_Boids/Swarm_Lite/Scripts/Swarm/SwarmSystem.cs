// -----------------------------------------------------------------------------
// SwarmSystem.cs
//
// Copyright (c) [2026] Skulmovski Studio. All rights reserved.
// [Skulmovski Studio / https://skulmovski.studio/]
//
// Redistribution or resale outside of its original distribution channel is
// not permitted without written permission from Skulmovski Studio.
// -----------------------------------------------------------------------------

using System.Runtime.InteropServices;
using SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm.Data;
using SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm.Space;
using SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm.Utilities;
using UnityEditor;
using UnityEngine;
using UnityEngine.VFX;

namespace SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm
{
    [ExecuteAlways]
    public partial class SwarmSystem : MonoBehaviour
    {
        [SerializeField] private ComputeShader boidsCompute;
        [SerializeField] private VisualEffect visualEffect;
        [SerializeField] private SwarmWorld world;

        [SerializeField, Range(1, MaxBoidCount)]
        private int boidCount = 256;

        [SerializeField, Min(0.01f)] private float initialSpeed = 2.0f;
        [SerializeField, Min(0.01f)] private float neighborRadius = 2.5f;
        [SerializeField, Min(0.01f)] private float separationRadius = 0.65f;
        [SerializeField, Min(0.0f)] private float cohesionWeight = 0.65f;
        [SerializeField, Min(0.0f)] private float alignmentWeight = 2.2f;
        [SerializeField, Min(0.0f)] private float separationWeight = 1.4f;
        [SerializeField, Min(0.01f)] private float maxSpeed = 3.0f;
        [SerializeField, Min(0.01f)] private float maxForce = 1.2f;
        [SerializeField, Min(0.0f)] private float wanderStrength = 0.02f;
        [SerializeField, Min(0.0f)] private float wanderFrequency = 0.6f;
        [SerializeField, Min(0.0f)] private float wanderPersistence;
        [SerializeField, Min(0.0f)] private float accelerationResponse = 1.0f;
        [SerializeField, Range(0.5f, 1.0f)] private float speedMultiplierMin = 1.0f;
        [SerializeField, Range(1.0f, 1.5f)] private float speedMultiplierMax = 1.0f;
        [SerializeField] private Vector3 boundsSize = new(10.0f, 3.0f, 10.0f);
        [SerializeField, Min(0.0f)] private float boundsMargin = 1.0f;
        [SerializeField, Min(0.0f)] private float boundsWeight = 2.0f;
        [SerializeField, Min(0.01f)] private float boundsMaxForce = 6.0f;
        [SerializeField, Min(0.0f)] private float boundsLookAhead = 1.5f;
        [SerializeField, Min(0.0f)] private float obstacleAgentRadius = 0.12f;
        [SerializeField, Min(0.01f)] private float obstacleDetectionDistance = 3.5f;
        [SerializeField, Range(10.0f, 85.0f)] private float obstacleProbeAngle = 55.0f;
        [SerializeField, Range(1.0f, 1080.0f)] private float obstacleMaxTurnRate = 120.0f;
        [SerializeField, Range(0.05f, 1.0f)] private float obstacleMinSpeedFactor = 0.20f;
        [SerializeField] private bool drawBounds = true;
        [SerializeField] private bool drawMargin = true;

        private GraphicsBuffer _readBuffer;
        private GraphicsBuffer _writeBuffer;
        private GraphicsBuffer _readWanderStateBuffer;
        private GraphicsBuffer _writeWanderStateBuffer;
        private GraphicsBuffer _readObsRouteBuffer;
        private GraphicsBuffer _writeObsRouteBuffer;
        private GraphicsBuffer _emptyObstacleBuffer;

        private const int MaxBoidCount = 1000;
        private int _kernel;
        private int _threadGroupCount;
        private int _currentBufferCount;
        private bool _rebuildRequested = true;

#if UNITY_EDITOR
        private double _lastEditorTime;
#endif

        private void OnEnable()
        {
            if (playOnEnable)
                Play();
            else
                Stop();
#if UNITY_EDITOR
            EnsureComputeShader();
#endif
            _rebuildRequested = true;

#if UNITY_EDITOR
            EditorApplication.update -= EditorUpdate;

            if (Application.isPlaying)
                return;

            _lastEditorTime = EditorApplication.timeSinceStartup;
            EditorApplication.update += EditorUpdate;
#endif
        }

#if UNITY_EDITOR
        private void Reset() => EnsureComputeShader();

        private void EnsureComputeShader()
        {
            const string path = SwarmPaths.ComputeShader;
            var shader = AssetDatabase.LoadAssetAtPath<ComputeShader>(path);

            if (!shader)
            {
                Debug.LogError($"Swarm compute shader was not found at '{path}'.", this);
                return;
            }

            if (boidsCompute == shader)
                return;

            boidsCompute = shader;

            if (Application.isPlaying)
                return;

            EditorUtility.SetDirty(this);

            if (PrefabUtility.IsPartOfPrefabInstance(this))
                PrefabUtility.RecordPrefabInstancePropertyModifications(this);
        }
#endif

        private void OnDisable()
        {
            ResetMeshBindingCache();
#if UNITY_EDITOR
            EditorApplication.update -= EditorUpdate;
#endif

            StopPlayback();
        }

        private void OnValidate()
        {
            boidCount = Mathf.Clamp(boidCount, 1, MaxBoidCount);

            ValidateMovementSettings();
            ValidateBoundarySettings();
            ValidateVolumeSettings();
            ValidateLifecycleSettings();

            ValidateObstacleAvoidanceSettings();
        }

        private void Update()
        {
            if (!Application.isPlaying)
                return;

            Tick(Time.deltaTime, Time.time);
        }

#if UNITY_EDITOR
        private void EditorUpdate()
        {
            if (Application.isPlaying)
                return;

            var currentTime = EditorApplication.timeSinceStartup;
            var deltaTime = (float)(currentTime - _lastEditorTime);

            _lastEditorTime = currentTime;
            deltaTime = Mathf.Clamp(deltaTime, 0.0f, 0.05f);

            if (deltaTime <= 0.0f)
                return;

            Tick(deltaTime, (float)currentTime);
            SceneView.RepaintAll();
        }

#endif

        private void Tick(float deltaTime, float timeValue)
        {
            if (!IsPlaying)
                return;

            BindVisualMesh();

            if (AreSimulationReferencesMissing())
                return;

            AdvanceRuntimeParameters(deltaTime);

            boidCount = Mathf.Clamp(boidCount, 1, MaxBoidCount);

            if (NeedsSimulationRebuild())
            {
                RebuildBuffers();
                _rebuildRequested = false;
            }

            if (AreSimulationBuffersMissing())
                return;

            var size = GetSafeBoundsSize();
            var boundsExtents = size * 0.5f;
            var boundsCenter = VolumeCenter;

            BindBoidBuffers();
            BindFrameSettings(deltaTime, timeValue);
            BindMovementSettings();
            BindSteeringStateBuffers();
            BindBoundaryAndGuidanceSettings(boundsCenter, boundsExtents);
            BindLifecycle();
            BindObstacleAvoidanceSettings();
            BindWorldResources();

            boidsCompute.Dispatch(_kernel, _threadGroupCount, 1, 1);

            SwapSimulationBuffers();

            visualEffect.SetGraphicsBuffer(SwarmShaderIds.VFXBoidBuffer, _readBuffer);

            PollLifecycle(deltaTime);
        }

        private void BindWorldResources()
        {
            BindEmptyWorldResources();

            if (!world || !world.isActiveAndEnabled)
                return;

            world.Prepare(out var staticObstacles, out var staticCount, out var dynamicObstacles, out var dynamicCount);

            if (staticObstacles != null && staticObstacles.IsValid())
            {
                SetComputeBuffer(SwarmShaderIds.StaticObstacles, staticObstacles);
                SetComputeInt(SwarmShaderIds.StaticObstacleCount, staticCount);
            }

            if (dynamicObstacles != null && dynamicObstacles.IsValid())
            {
                SetComputeBuffer(SwarmShaderIds.DynamicObstacles, dynamicObstacles);
                SetComputeInt(SwarmShaderIds.DynamicObstacleCount, dynamicCount);
            }
        }

        private void EnsureEmptyObstacleBuffer()
        {
            if (_emptyObstacleBuffer != null && _emptyObstacleBuffer.IsValid())
                return;

            _emptyObstacleBuffer?.Release();

            var stride = Marshal.SizeOf<SwarmObstacleData>();
            _emptyObstacleBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, 1, stride);
            _emptyObstacleBuffer.SetData(new SwarmObstacleData[1]);
        }

        private void RebuildBuffers()
        {
            ReleaseBoidBuffers();

            if (!boidsCompute || !visualEffect)
                return;

            _kernel = boidsCompute.FindKernel("cs_main");
            _currentBufferCount = boidCount;
            _threadGroupCount = Mathf.CeilToInt(boidCount / 64.0f);

            CreateSimulationBuffers();
            InitializeSimulationState();
            InitializeVisualPopulation();
        }

        private Vector3 GetSpawnPosition(Vector3 center, Vector3 extents)
        {
            var position = center;

            for (var attempt = 0; attempt < 64; attempt++)
            {
                position = SampleVolumeSpawnPosition(center, extents);

                if (!IsInsideVolume(position))
                    continue;

                if (CanSpawnOutsideObstacles(position))
                    return position;
            }

            return position;
        }

        private void ReleaseBuffers()
        {
            ReleaseBoidBuffers();

            _emptyObstacleBuffer?.Release();

            _emptyObstacleBuffer = null;
        }

        private void ReleaseBoidBuffers()
        {
            _readBuffer?.Release();
            _writeBuffer?.Release();
            _readWanderStateBuffer?.Release();
            _writeWanderStateBuffer?.Release();
            _readObsRouteBuffer?.Release();

            ReleaseLifecycleResources();
            ReleaseSpawnPopulation();

            _writeObsRouteBuffer?.Release();

            _readBuffer = null;
            _writeBuffer = null;
            _readWanderStateBuffer = null;
            _writeWanderStateBuffer = null;
            _readObsRouteBuffer = null;
            _writeObsRouteBuffer = null;
            _currentBufferCount = 0;
        }

        private Vector3 GetSafeBoundsSize() =>
            new(
                Mathf.Max(0.01f, Mathf.Abs(boundsSize.x)),
                Mathf.Max(0.01f, Mathf.Abs(boundsSize.y)),
                Mathf.Max(0.01f, Mathf.Abs(boundsSize.z))
            );

        private void OnDrawGizmos()
        {
            DrawVolumeGizmos();
        }

        private void ValidateMovementSettings()
        {
            neighborRadius = Mathf.Max(0.01f, neighborRadius);
            separationRadius = Mathf.Clamp(separationRadius, 0.01f, neighborRadius);
            maxSpeed = Mathf.Max(0.01f, maxSpeed);
            maxForce = Mathf.Max(0.01f, maxForce);
            wanderStrength = Mathf.Max(0.0f, wanderStrength);
            wanderFrequency = Mathf.Max(0.0f, wanderFrequency);
            wanderPersistence = Mathf.Max(0.0f, wanderPersistence);
            accelerationResponse = Mathf.Max(0.0f, accelerationResponse);
            speedMultiplierMin = Mathf.Clamp(speedMultiplierMin, 0.5f, 1.0f);
            speedMultiplierMax = Mathf.Clamp(speedMultiplierMax, 1.0f, 1.5f);
        }

        private void ValidateBoundarySettings()
        {
            boundsMargin = Mathf.Max(0.0f, boundsMargin);
            boundsWeight = Mathf.Max(0.0f, boundsWeight);
            boundsMaxForce = Mathf.Max(0.01f, boundsMaxForce);
            boundsLookAhead = Mathf.Max(0.0f, boundsLookAhead);
        }

        private void ValidateObstacleAvoidanceSettings()
        {
            obstacleAgentRadius = Mathf.Max(0.0f, obstacleAgentRadius);
            obstacleDetectionDistance = Mathf.Max(0.01f, obstacleDetectionDistance);
            obstacleProbeAngle = Mathf.Clamp(obstacleProbeAngle, 10.0f, 85.0f);
            obstacleMaxTurnRate = Mathf.Clamp(obstacleMaxTurnRate, 1.0f, 1080.0f);
            obstacleMinSpeedFactor = Mathf.Clamp(obstacleMinSpeedFactor, 0.05f, 1.0f);
        }

        private bool NeedsSimulationRebuild() =>
            _rebuildRequested || AreSimulationBuffersMissing() || _currentBufferCount != boidCount;

        private bool AreSimulationBuffersMissing()
            => _readBuffer == null || _writeBuffer == null ||
               _readWanderStateBuffer == null || _writeWanderStateBuffer == null || _readLifecycleBuffer == null ||
               _writeLifecycleBuffer == null || _readAliveBuffer == null || _writeAliveBuffer == null;

        private bool AreSimulationReferencesMissing() => !boidsCompute || !visualEffect;

        private void BindBoidBuffers()
        {
            SetComputeBuffer(SwarmShaderIds.ReadBoids, _readBuffer);
            SetComputeBuffer(SwarmShaderIds.WriteBoids, _writeBuffer);
        }

        private void BindFrameSettings(float deltaTime, float timeValue)
        {
            SetComputeInt(SwarmShaderIds.BoidCount, ActiveBoidCount);
            SetComputeFloat(SwarmShaderIds.DeltaTime, deltaTime);
            SetComputeFloat(SwarmShaderIds.TimeValue, timeValue);
        }

        private void BindMovementSettings()
        {
            SetComputeFloat(SwarmShaderIds.NeighborRadius, neighborRadius);
            SetComputeFloat(SwarmShaderIds.SeparationRadius, separationRadius);
            SetComputeFloat(SwarmShaderIds.CohesionWeight, cohesionWeight);
            SetComputeFloat(SwarmShaderIds.AlignmentWeight, alignmentWeight);
            SetComputeFloat(SwarmShaderIds.SeparationWeight, separationWeight);
            SetComputeFloat(SwarmShaderIds.MaxSpeed, maxSpeed);
            SetComputeFloat(SwarmShaderIds.MaxForce, maxForce);
            SetComputeFloat(SwarmShaderIds.WanderStrength, wanderStrength);
            SetComputeFloat(SwarmShaderIds.WanderFrequency, wanderFrequency);
            SetComputeFloat(SwarmShaderIds.WanderPersistence, wanderPersistence);
            SetComputeFloat(SwarmShaderIds.AccelerationResponse, accelerationResponse);
            SetComputeFloat(SwarmShaderIds.SpeedMultiplierMin, speedMultiplierMin);
            SetComputeFloat(SwarmShaderIds.SpeedMultiplierMax, speedMultiplierMax);
        }

        private void BindSteeringStateBuffers()
        {
            SetComputeBuffer(SwarmShaderIds.ReadWanderState, _readWanderStateBuffer);
            SetComputeBuffer(SwarmShaderIds.WriteWanderState, _writeWanderStateBuffer);
            SetComputeBuffer(SwarmShaderIds.ReadObstacleRoute, _readObsRouteBuffer);
            SetComputeBuffer(SwarmShaderIds.WriteObstacleRoute, _writeObsRouteBuffer);
        }

        private void BindBoundaryAndGuidanceSettings(Vector3 boundsCenter, Vector3 boundsExtents)
        {
            SetComputeVector(SwarmShaderIds.BoundsCenter, boundsCenter);
            SetComputeVector(SwarmShaderIds.BoundsExtents, boundsExtents);
            SetComputeFloat(SwarmShaderIds.BoundsMargin, boundsMargin);
            SetComputeFloat(SwarmShaderIds.BoundsWeight, boundsWeight);
            SetComputeFloat(SwarmShaderIds.BoundsMaxForce, boundsMaxForce);
            SetComputeFloat(SwarmShaderIds.BoundsLookAhead, boundsLookAhead);

            BindVolumeSettings();
        }

        private void BindObstacleAvoidanceSettings()
        {
            SetComputeFloat(SwarmShaderIds.ObstacleAgentRadius, obstacleAgentRadius);
            SetComputeFloat(SwarmShaderIds.ObstacleDetectionDistance, obstacleDetectionDistance);
            SetComputeFloat(SwarmShaderIds.ObstacleProbeAngle, obstacleProbeAngle * Mathf.Deg2Rad);
            SetComputeFloat(SwarmShaderIds.ObstacleMaxTurnRate, obstacleMaxTurnRate * Mathf.Deg2Rad);
            SetComputeFloat(SwarmShaderIds.ObstacleMinSpeedFactor, obstacleMinSpeedFactor);
        }

        private void SwapSimulationBuffers()
        {
            (_readBuffer, _writeBuffer) = (_writeBuffer, _readBuffer);
            (_readWanderStateBuffer, _writeWanderStateBuffer) = (_writeWanderStateBuffer, _readWanderStateBuffer);
            (_readObsRouteBuffer, _writeObsRouteBuffer) = (_writeObsRouteBuffer, _readObsRouteBuffer);

            SwapLifecycleResources();
        }

        private void BindEmptyWorldResources()
        {
            EnsureEmptyObstacleBuffer();

            SetComputeBuffer(SwarmShaderIds.StaticObstacles, _emptyObstacleBuffer);
            SetComputeInt(SwarmShaderIds.StaticObstacleCount, 0);
            SetComputeBuffer(SwarmShaderIds.DynamicObstacles, _emptyObstacleBuffer);
            SetComputeInt(SwarmShaderIds.DynamicObstacleCount, 0);
        }

        private void CreateSimulationBuffers()
        {
            var stride = Marshal.SizeOf<SwarmBoidData>();

            _readBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, boidCount, stride);
            _writeBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, boidCount, stride);
            _readWanderStateBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, boidCount, sizeof(float) * 4);
            _writeWanderStateBuffer =
                new GraphicsBuffer(GraphicsBuffer.Target.Structured, boidCount, sizeof(float) * 4);
            _readObsRouteBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, boidCount, sizeof(float) * 4);
            _writeObsRouteBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, boidCount, sizeof(float) * 4);
        }

        private void InitializeSimulationState()
        {
            InitializeLifecycleResources(boidCount);

            _readWanderStateBuffer.SetData(new Vector4[boidCount]);
            _writeWanderStateBuffer.SetData(new Vector4[boidCount]);
            _readObsRouteBuffer.SetData(new Vector4[boidCount]);
            _writeObsRouteBuffer.SetData(new Vector4[boidCount]);
        }

        private void InitializeVisualPopulation()
        {
            PrepareSpawnPopulation(boidCount);

            visualEffect.SetInt(SwarmShaderIds.VFXBoidCount, boidCount);
            visualEffect.SetGraphicsBuffer(SwarmShaderIds.VFXBoidBuffer, _readBuffer);

            PublishLifecycleBuffer();
            RestoreVisualEffectAfterStop();

            visualEffect.Reinit();
        }

        private bool CanSpawnOutsideObstacles(Vector3 position) =>
            !world || !world.isActiveAndEnabled || !world.ContainsPoint(position, obstacleAgentRadius);
    }
}
