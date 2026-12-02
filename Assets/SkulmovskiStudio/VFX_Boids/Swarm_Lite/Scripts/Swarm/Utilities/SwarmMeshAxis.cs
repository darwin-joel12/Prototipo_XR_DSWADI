// -----------------------------------------------------------------------------
// SwarmMeshAxis.cs
//
// Copyright (c) [2026] Skulmovski Studio. All rights reserved.
// [Skulmovski Studio / https://skulmovski.studio/]
//
// Redistribution or resale outside of its original distribution channel is
// not permitted without written permission from Skulmovski Studio.
// -----------------------------------------------------------------------------

using System;
using UnityEngine;

namespace SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm.Utilities
{
    public enum SwarmMeshAxis
    {
        PositiveX,
        NegativeX,
        PositiveY,
        NegativeY,
        PositiveZ,
        NegativeZ
    }

    public static class SwarmMeshOrientation
    {
        public static Vector3 Direction(SwarmMeshAxis axis)
        {
            switch (axis)
            {
                case SwarmMeshAxis.PositiveX: return Vector3.right;
                case SwarmMeshAxis.NegativeX: return Vector3.left;
                case SwarmMeshAxis.PositiveY: return Vector3.up;
                case SwarmMeshAxis.NegativeY: return Vector3.down;
                case SwarmMeshAxis.PositiveZ: return Vector3.forward;
                case SwarmMeshAxis.NegativeZ: return Vector3.back;
                default: return Vector3.zero;
            }
        }

        public static bool IsValid(SwarmMeshAxis forward, SwarmMeshAxis up)
        {
            var f = Direction(forward);
            var u = Direction(up);
            return f.sqrMagnitude > 0f && u.sqrMagnitude > 0f && Vector3.Dot(f, u) == 0f;
        }

        public static bool IsCanonical(SwarmMeshAxis forward, SwarmMeshAxis up) =>
            forward == SwarmMeshAxis.PositiveZ && up == SwarmMeshAxis.PositiveY;

        public static Quaternion ToCanonicalRotation(SwarmMeshAxis forward, SwarmMeshAxis up)
        {
            return !IsValid(forward, up)
                ? throw new ArgumentException("Forward and Up must be perpendicular signed axes.")
                : Quaternion.Inverse(Quaternion.LookRotation(Direction(forward), Direction(up)));
        }
    }
}
