// -----------------------------------------------------------------------------
// SwarmSystem.Lifecycle.cs
//
// Copyright (c) [2026] Skulmovski Studio. All rights reserved.
// [Skulmovski Studio / https://skulmovski.studio/]
//
// Redistribution or resale outside of its original distribution channel is
// not permitted without written permission from Skulmovski Studio.
// -----------------------------------------------------------------------------

using System;
using System.Runtime.InteropServices;
using SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm.Data;
using SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm.Utilities;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;

namespace SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm
{
    public partial class SwarmSystem
    {
        [Header("GPU Lifecycle")] [SerializeField]
        private bool lifetimeEnabled;

        [SerializeField, Min(0.01f)] private float lifetimeMin = 5f;
        [SerializeField, Min(0.01f)] private float lifetimeMax = 10f;

        [SerializeField, Range(1f, 10f)] private float lifecyclePollsPerSecond = 3f;
        [SerializeField, HideInInspector] private UnityEvent onAllBoidsDead = new();
        [SerializeField] private bool logAllBoidsDead;

        private GraphicsBuffer _readLifecycleBuffer;
        private GraphicsBuffer _writeLifecycleBuffer;
        private GraphicsBuffer _readAliveBuffer;
        private GraphicsBuffer _writeAliveBuffer;
        private uint[] _stagedAliveData;
        private GraphicsBuffer _lifecycleCountBuffer;
        private SwarmLifecycleData[] _stagedLifecycleData;
        private int _lifecycleCountKernel = -1;
        private bool _lifecycleReadbackPending;
        private bool _lifecycleEverEnabled;
        private int _lifecycleVersion;
        private float _lifecyclePollCountdown;

        private static bool ValidFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        private void ValidateLifecycleSettings()
        {
            lifetimeMin = !ValidFinite(lifetimeMin) ? 5f : Mathf.Max(0.01f, lifetimeMin);
            lifetimeMax = !ValidFinite(lifetimeMax) ? 10f : Mathf.Max(lifetimeMin, lifetimeMax);

            lifecyclePollsPerSecond = !ValidFinite(lifecyclePollsPerSecond)
                ? 3f
                : Mathf.Clamp(lifecyclePollsPerSecond, 1f, 10f);
        }

        private void InitializeLifecycleResources(int count)
        {
            ReleaseLifecycleResources();
            CreateLifecycleBuffers(count);

            _lifecycleCountKernel = boidsCompute.FindKernel("cs_count_lifecycle");
            _lifecycleEverEnabled = false;
            AllBoidsDeadFired = false;
            _lifecycleReadbackPending = false;
            _lifecyclePollCountdown = 0f;
        }

        private void PrepareSpawnLifecycle(int start, int length)
        {
            if (CannotPrepareSpawnLifecycle())
                return;

            for (var i = start; i < start + length; i++)
            {
                _stagedLifecycleData[i] = new SwarmLifecycleData { lifecycle = new Vector4(1f, 0f, 0f, i) };
                _stagedAliveData[i] = 1u;
            }

            _readAliveBuffer.SetData(_stagedAliveData, start, start, length);
            _writeAliveBuffer.SetData(_stagedAliveData, start, start, length);
            _readLifecycleBuffer.SetData(_stagedLifecycleData, start, start, length);
            _writeLifecycleBuffer.SetData(_stagedLifecycleData, start, start, length);
            AliveBoidCount += length;
        }

        private void BindLifecycle()
        {
            if (_readLifecycleBuffer == null || _writeLifecycleBuffer == null)
                return;

            ValidateLifecycleSettings();
            BindLifecycleBuffers();
            BindLifecycleComputeSettings();
            BindLifecycleVisualSettings();
        }

        private void SwapLifecycleResources()
        {
            var old = _readLifecycleBuffer;
            _readLifecycleBuffer = _writeLifecycleBuffer;
            _writeLifecycleBuffer = old;
            old = _readAliveBuffer;
            _readAliveBuffer = _writeAliveBuffer;
            _writeAliveBuffer = old;

            PublishLifecycleBuffer();
        }

        private void PublishLifecycleBuffer()
        {
            if (CanPublishLifecycleBuffer())
                visualEffect.SetGraphicsBuffer(SwarmShaderIds.VFXLifecycleBuffer, _readLifecycleBuffer);
        }

        private void PollLifecycle(float deltaTime)
        {
            if (CannotPollLifecycle())
                return;

            _lifecyclePollCountdown -= Mathf.Max(0f, deltaTime);

            if (_lifecyclePollCountdown > 0f)
                return;

            _lifecyclePollCountdown = 1f / lifecyclePollsPerSecond;

            SetComputeBuffer(_lifecycleCountKernel, SwarmShaderIds.ReadLifecycle, _readLifecycleBuffer);
            SetComputeBuffer(_lifecycleCountKernel, SwarmShaderIds.LifecycleCounts, _lifecycleCountBuffer);
            SetComputeInt(SwarmShaderIds.LifecycleActiveBoids, ActiveBoidCount);
            boidsCompute.Dispatch(_lifecycleCountKernel, 1, 1, 1);

            var version = _lifecycleVersion;
            var sampledBoidCount = ActiveBoidCount;

            _lifecycleReadbackPending = true;

            AsyncGPUReadback.Request(
                _lifecycleCountBuffer,
                request => { ProcessLifecycleReadback(request, version, sampledBoidCount); }
            );
        }

        private void ReleaseLifecycleResources()
        {
            _lifecycleVersion++;
            _lifecycleReadbackPending = false;
            _readLifecycleBuffer?.Release();
            _writeLifecycleBuffer?.Release();
            _readAliveBuffer?.Release();
            _writeAliveBuffer?.Release();
            _lifecycleCountBuffer?.Release();
            _readLifecycleBuffer = null;
            _writeLifecycleBuffer = null;
            _readAliveBuffer = null;
            _writeAliveBuffer = null;
            _stagedAliveData = null;
            _lifecycleCountBuffer = null;
            _stagedLifecycleData = null;
            _lifecycleCountKernel = -1;
            _lifecycleEverEnabled = false;
            AllBoidsDeadFired = false;
            AliveBoidCount = 0;
        }

        private void CreateLifecycleBuffers(int count)
        {
            _readLifecycleBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, count,
                Marshal.SizeOf<SwarmLifecycleData>());
            _writeLifecycleBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, count,
                Marshal.SizeOf<SwarmLifecycleData>());

            _stagedLifecycleData = new SwarmLifecycleData[count];
            _stagedAliveData = new uint[count];
            _readAliveBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, count, sizeof(uint));
            _writeAliveBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, count, sizeof(uint));
            _readAliveBuffer.SetData(_stagedAliveData);
            _writeAliveBuffer.SetData(_stagedAliveData);
            _readLifecycleBuffer.SetData(_stagedLifecycleData);
            _writeLifecycleBuffer.SetData(_stagedLifecycleData);

            _lifecycleCountBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, 1, sizeof(uint));
            _lifecycleCountBuffer.SetData(new uint[1]);
        }

        private bool CannotPrepareSpawnLifecycle() =>
            _stagedLifecycleData == null || _readLifecycleBuffer == null || _writeLifecycleBuffer == null;

        private void BindLifecycleBuffers()
        {
            SetComputeBuffer(SwarmShaderIds.ReadLifecycle, _readLifecycleBuffer);
            SetComputeBuffer(SwarmShaderIds.WriteLifecycle, _writeLifecycleBuffer);
            SetComputeBuffer(SwarmShaderIds.ReadAlive, _readAliveBuffer);
            SetComputeBuffer(SwarmShaderIds.WriteAlive, _writeAliveBuffer);
        }

        private void BindLifecycleComputeSettings()
        {
            SetComputeInt(SwarmShaderIds.LifetimeEnabled, lifetimeEnabled ? 1 : 0);
            SetComputeFloat(SwarmShaderIds.LifetimeMin, lifetimeMin);
            SetComputeFloat(SwarmShaderIds.LifetimeMax, lifetimeMax);

            if (lifetimeEnabled)
                _lifecycleEverEnabled = true;
        }

        private void BindLifecycleVisualSettings() => PublishLifecycleBuffer();

        private bool CanPublishLifecycleBuffer()
            => visualEffect && _readLifecycleBuffer != null &&
               visualEffect.HasGraphicsBuffer(SwarmShaderIds.VFXLifecycleBuffer);

        private bool CannotPollLifecycle() =>
            !_lifecycleEverEnabled || _lifecycleReadbackPending ||
            AllBoidsDeadFired || _currentBufferCount == 0 ||
            ActiveBoidCount == 0 || _lifecycleCountBuffer == null;

        private void ProcessLifecycleReadback(AsyncGPUReadbackRequest request, int version, int sampledBoidCount)
        {
            if (version != _lifecycleVersion)
                return;

            _lifecycleReadbackPending = false;

            if (ShouldDiscardLifecycleReadback(request))
                return;

            var sampledAlive = (int)Math.Min(request.GetData<uint>()[0], (uint)sampledBoidCount);

            AliveBoidCount = Mathf.Clamp(sampledAlive + ActiveBoidCount - sampledBoidCount, 0, ActiveBoidCount);

            if (HasLivingOrUnspawnedBoids(sampledAlive, sampledBoidCount))
                return;

            NotifyAllBoidsDead();
        }

        private bool ShouldDiscardLifecycleReadback(AsyncGPUReadbackRequest request) =>
            request.hasError || !this || !isActiveAndEnabled || AllBoidsDeadFired || _currentBufferCount == 0;

        private bool HasLivingOrUnspawnedBoids(int sampledAlive, int sampledBoidCount) =>
            sampledAlive != 0 || sampledBoidCount < _currentBufferCount || ActiveBoidCount < _currentBufferCount;

        private void NotifyAllBoidsDead()
        {
            AllBoidsDeadFired = true;

            if (logAllBoidsDead)
                Debug.Log($"[Swarm] OnAllBoidsDead: all {ActiveBoidCount} boids" +
                          $" have spawned and died ({name}).", this);

            AllBoidsDead?.Invoke(this);
            onAllBoidsDead?.Invoke();
        }
    }
}
