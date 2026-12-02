// -----------------------------------------------------------------------------
// SwarmWorld.cs
//
// Copyright (c) [2026] Skulmovski Studio. All rights reserved.
// [Skulmovski Studio / https://skulmovski.studio/]
//
// Redistribution or resale outside of its original distribution channel is
// not permitted without written permission from Skulmovski Studio.
// -----------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm.Data;
using SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm.Zones;
using UnityEngine;

namespace SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm.Space
{
    [ExecuteAlways]
    public class SwarmWorld : MonoBehaviour
    {
        [Header("Obstacles")] [SerializeField] private List<SwarmObstacleZone> obstacles = new();

        private SwarmObstacleData[] _staticData = Array.Empty<SwarmObstacleData>();
        private SwarmObstacleData[] _dynamicData = Array.Empty<SwarmObstacleData>();

        private GraphicsBuffer _staticBuffer;
        private GraphicsBuffer _dynamicBuffer;

        private int _staticBufferCapacity;
        private int _dynamicBufferCapacity;

        private bool _staticDirty = true;
        private int _lastPreparedFrame = -1;

        public int StaticObstacleCount { get; private set; }

        public int DynamicObstacleCount { get; private set; }

        private void OnEnable()
        {
            InvalidateObstacles();
        }

        private void OnDisable() => ReleaseBuffers();

        private void OnValidate()
        {
            InvalidateObstacles();
        }

        public void AddObstacle(SwarmObstacleZone obstacle)
        {
            if (!obstacle || obstacles.Contains(obstacle))
                return;

            obstacles.Add(obstacle);
            InvalidateObstacles();
        }

        public void RemoveObstacle(SwarmObstacleZone obstacle)
        {
            if (!obstacles.Remove(obstacle))
                return;

            InvalidateObstacles();
        }

        public bool ContainsPoint(Vector3 worldPosition, float padding)
        {
            for (var i = 0; i < obstacles.Count; i++)
            {
                var obstacle = obstacles[i];
                if (IsInactiveObstacle(obstacle))
                    continue;

                if (obstacle.Contains(worldPosition, padding))
                    return true;
            }

            return false;
        }

        public void Prepare(out GraphicsBuffer staticObstacles, out int staticCount,
            out GraphicsBuffer dynamicObstacles, out int dynamicCount)
        {
            PrepareBuffers();

            staticObstacles = _staticBuffer;
            staticCount = StaticObstacleCount;

            dynamicObstacles = _dynamicBuffer;
            dynamicCount = DynamicObstacleCount;
        }

        private void PrepareBuffers()
        {
            var staticValid = _staticBuffer != null && _staticBuffer.IsValid();
            var dynamicValid = _dynamicBuffer != null && _dynamicBuffer.IsValid();

            if (Application.isPlaying && _lastPreparedFrame == Time.frameCount && staticValid && dynamicValid)
                return;

            if (Application.isPlaying)
                _lastPreparedFrame = Time.frameCount;

            CountActiveObstacles(out var nextStaticCount, out var nextDynamicCount);
            PrepareCapacity(nextStaticCount, nextDynamicCount);
            PackObstacles(out var staticIndex, out var dynamicIndex);
            StaticObstacleCount = staticIndex;
            DynamicObstacleCount = dynamicIndex;
            UploadPreparedData();
        }

        private void CountActiveObstacles(out int staticCount, out int dynamicCount)
        {
            staticCount = 0;
            dynamicCount = 0;

            for (var i = 0; i < obstacles.Count; i++)
            {
                var obstacle = obstacles[i];

                if (IsInactiveObstacle(obstacle))
                    continue;

                if (!obstacle.TryBuildData(out _))
                    continue;

                if (obstacle.Mobility == SwarmObstacleMobility.Dynamic)
                    dynamicCount++;
                else
                    staticCount++;
            }
        }

        private static void EnsureCpuCapacity<T>(ref T[] data, int requiredCount)
        {
            if (data.Length >= requiredCount)
                return;

            var capacity = Mathf.NextPowerOfTwo(Mathf.Max(1, requiredCount));
            data = new T[capacity];
        }

        private static bool EnsureBuffer<T>(ref GraphicsBuffer buffer, ref int capacity, int requiredCount, T[] _)
            where T : struct
        {
            var requiredCapacity = Mathf.NextPowerOfTwo(Mathf.Max(1, requiredCount));

            if (buffer != null && buffer.IsValid() && capacity >= requiredCapacity)
                return false;

            buffer?.Release();

            var stride = Marshal.SizeOf<T>();

            buffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, requiredCapacity, stride);
            buffer.SetData(new T[requiredCapacity]);

            capacity = requiredCapacity;
            return true;
        }

        private static bool SameData(SwarmObstacleData a, SwarmObstacleData b) =>
            a.positionType == b.positionType && a.rotation == b.rotation &&
            a.shape == b.shape && a.wallSettings == b.wallSettings;

        private void ReleaseBuffers()
        {
            _staticBuffer?.Release();
            _dynamicBuffer?.Release();

            _staticBuffer = null;
            _dynamicBuffer = null;

            _staticBufferCapacity = 0;
            _dynamicBufferCapacity = 0;
            StaticObstacleCount = 0;
            DynamicObstacleCount = 0;

            _lastPreparedFrame = -1;
            _staticDirty = true;
        }

        private void PrepareCapacity(int nextStaticCount, int nextDynamicCount)
        {
            EnsureCpuCapacity(ref _staticData, nextStaticCount);
            EnsureCpuCapacity(ref _dynamicData, nextDynamicCount);

            var staticBufferChanged =
                EnsureBuffer(ref _staticBuffer, ref _staticBufferCapacity, nextStaticCount, _staticData);
            EnsureBuffer(ref _dynamicBuffer, ref _dynamicBufferCapacity, nextDynamicCount, _dynamicData);

            if (staticBufferChanged || nextStaticCount != StaticObstacleCount)
                _staticDirty = true;
        }

        private void PackObstacles(out int staticIndex, out int dynamicIndex)
        {
            staticIndex = 0;
            dynamicIndex = 0;

            for (var i = 0; i < obstacles.Count; i++)
            {
                var obstacle = obstacles[i];
                if (IsInactiveObstacle(obstacle))
                    continue;

                if (!obstacle.TryBuildData(out SwarmObstacleData data))
                    continue;

                if (obstacle.Mobility == SwarmObstacleMobility.Dynamic)
                {
                    _dynamicData[dynamicIndex++] = data;
                    continue;
                }

                if (!_staticDirty && !SameData(_staticData[staticIndex], data))
                    _staticDirty = true;

                _staticData[staticIndex++] = data;
            }
        }

        private void UploadPreparedData()
        {
            if (_staticDirty && StaticObstacleCount > 0)
                _staticBuffer.SetData(_staticData, 0, 0, StaticObstacleCount);

            if (DynamicObstacleCount > 0)
                _dynamicBuffer.SetData(_dynamicData, 0, 0, DynamicObstacleCount);

            _staticDirty = false;
        }

        private void InvalidateObstacles()
        {
            _staticDirty = true;
            _lastPreparedFrame = -1;
        }

        private static bool IsInactiveObstacle(SwarmObstacleZone obstacle) =>
            !obstacle || !obstacle.isActiveAndEnabled;

        internal IReadOnlyList<SwarmObstacleZone> GetObstacleZones() => obstacles.AsReadOnly();
    }
}
