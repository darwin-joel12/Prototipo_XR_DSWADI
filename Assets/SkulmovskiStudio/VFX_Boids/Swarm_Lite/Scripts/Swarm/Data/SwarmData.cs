// -----------------------------------------------------------------------------
// SwarmData.cs
//
// Copyright (c) [2026] Skulmovski Studio. All rights reserved.
// [Skulmovski Studio / https://skulmovski.studio/]
//
// Redistribution or resale outside of its original distribution channel is
// not permitted without written permission from Skulmovski Studio.
// -----------------------------------------------------------------------------

using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.VFX;

namespace SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm.Data
{
    [StructLayout(LayoutKind.Sequential)]
#if BOIDS_VFX_GRAPH
    [VFXType(VFXTypeAttribute.Usage.GraphicsBuffer)]
#endif
    public struct SwarmBoidData
    {
        public Vector3 position;
        public Vector3 velocity;
    }

    [StructLayout(LayoutKind.Sequential)]
#if BOIDS_VFX_GRAPH
    [VFXType(VFXTypeAttribute.Usage.GraphicsBuffer)]
#endif
    public struct SwarmLifecycleData
    {
        public Vector4 lifecycle;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct SwarmObstacleData
    {
        public Vector4 positionType;
        public Vector4 rotation;
        public Vector4 shape;
        public Vector4 wallSettings;
    }
}
