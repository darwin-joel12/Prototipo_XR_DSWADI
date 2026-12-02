// -----------------------------------------------------------------------------
// SwarmSystem.Spawn.cs
//
// Copyright (c) [2026] Skulmovski Studio. All rights reserved.
// [Skulmovski Studio / https://skulmovski.studio/]
//
// Redistribution or resale outside of its original distribution channel is
// not permitted without written permission from Skulmovski Studio.
// -----------------------------------------------------------------------------

using SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm.Data;
using UnityEngine;

namespace SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm
{
    public partial class SwarmSystem
    {
        private void PrepareSpawnPopulation(int count)
        {
            var data = new SwarmBoidData[count];
            var center = VolumeCenter;
            var extents = GetSafeBoundsSize() * 0.5f;

            for (var i = 0; i < count; i++)
            {
                var position = GetSpawnPosition(center, extents);
                var direction = Random.onUnitSphere;
                if (direction.sqrMagnitude < 0.000001f)
                    direction = Vector3.forward;
                data[i] = new SwarmBoidData
                {
                    position = position,
                    velocity = direction.normalized * initialSpeed
                };
            }

            _readBuffer.SetData(data);
            _writeBuffer.SetData(data);
            ActiveBoidCount = count;
            PrepareSpawnLifecycle(0, count);
        }

        private void ReleaseSpawnPopulation() => ActiveBoidCount = 0;
    }
}
