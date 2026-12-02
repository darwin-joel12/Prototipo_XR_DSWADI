// -----------------------------------------------------------------------------
// SwarmSystem.Compute.cs
//
// Copyright (c) [2026] Skulmovski Studio. All rights reserved.
// [Skulmovski Studio / https://skulmovski.studio/]
//
// Redistribution or resale outside of its original distribution channel is
// not permitted without written permission from Skulmovski Studio.
// -----------------------------------------------------------------------------

using UnityEngine;

namespace SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm
{
    public partial class SwarmSystem
    {
        private void SetComputeBuffer(int propertyId, GraphicsBuffer buffer)
            => boidsCompute.SetBuffer(_kernel, propertyId, buffer);

        private void SetComputeBuffer(int kernel, int propertyId, GraphicsBuffer buffer)
            => boidsCompute.SetBuffer(kernel, propertyId, buffer);

        private void SetComputeInt(int propertyId, int value)
            => boidsCompute.SetInt(propertyId, value);

        private void SetComputeFloat(int propertyId, float value)
            => boidsCompute.SetFloat(propertyId, value);

        private void SetComputeVector(int propertyId, Vector4 value)
            => boidsCompute.SetVector(propertyId, value);
    }
}
