// -----------------------------------------------------------------------------
// SwarmSystem.Volume.cs
//
// Copyright (c) [2026] Skulmovski Studio. All rights reserved.
// [Skulmovski Studio / https://skulmovski.studio/]
//
// Redistribution or resale outside of its original distribution channel is
// not permitted without written permission from Skulmovski Studio.
// -----------------------------------------------------------------------------

using SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm.Utilities;
using UnityEngine;

namespace SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm
{
    public enum SwarmVolumeShape
    {
        Box = 0,
        Sphere = 1,
        Capsule = 2,
        Cylinder = 3
    }

    public partial class SwarmSystem
    {
        [SerializeField] private SwarmVolumeShape volumeShape = SwarmVolumeShape.Box;
        [SerializeField] private bool volumeUseRotation;
        [SerializeField, Min(0.01f)] private float volumeRadius = 5.0f;
        [SerializeField, Min(0.02f)] private float volumeHeight = 10.0f;
        [SerializeField] private bool volumeAllowTemporaryExit;
        [SerializeField, Min(0.0f)] private float volumeReturnGrowth = 1.5f;
        private Vector3 VolumeCenter => transform.position;

        private Quaternion VolumeRotation => volumeUseRotation ? transform.rotation : Quaternion.identity;

        private float SafeVolumeRadius => Mathf.Max(0.01f, volumeRadius);

        private float SafeVolumeHeight => volumeShape == SwarmVolumeShape.Capsule
            ? Mathf.Max(volumeHeight, SafeVolumeRadius * 2.0f)
            : Mathf.Max(volumeHeight, 0.02f);

        private void ValidateVolumeSettings()
        {
            volumeRadius = Mathf.Max(0.01f, volumeRadius);
            volumeHeight = Mathf.Max(0.02f, volumeHeight);
            volumeReturnGrowth = Mathf.Max(0.0f, volumeReturnGrowth);
        }

        private void BindVolumeSettings()
        {
            var q = VolumeRotation;

            SetComputeInt(SwarmShaderIds.VolumeShape, (int)volumeShape);
            SetComputeVector(SwarmShaderIds.VolumeRotation, new Vector4(q.x, q.y, q.z, q.w));
            SetComputeFloat(SwarmShaderIds.VolumeRadius, SafeVolumeRadius);
            SetComputeFloat(SwarmShaderIds.VolumeHeight, SafeVolumeHeight);
            SetComputeInt(SwarmShaderIds.VolumeAllowExit, volumeAllowTemporaryExit ? 1 : 0);

            SetComputeFloat(SwarmShaderIds.VolumeReturnGrowth, Mathf.Max(0, volumeReturnGrowth));
        }

        private bool IsInsideVolume(Vector3 worldPoint)
        {
            var p = Quaternion.Inverse(VolumeRotation) * (worldPoint - VolumeCenter);
            var r = SafeVolumeRadius;
            var halfHeight = SafeVolumeHeight * 0.5f;

            switch (volumeShape)
            {
                case SwarmVolumeShape.Sphere:
                    return p.sqrMagnitude <= r * r;
                case SwarmVolumeShape.Capsule:
                    var segmentHalf = Mathf.Max(0.0f, halfHeight - r);
                    var closestAxis = new Vector3(0.0f, Mathf.Clamp(p.y, -segmentHalf, segmentHalf), 0.0f);
                    return (p - closestAxis).sqrMagnitude <= r * r;
                case SwarmVolumeShape.Cylinder:
                    return p.x * p.x + p.z * p.z <= r * r && Mathf.Abs(p.y) <= halfHeight;
                default:
                    var extents = GetSafeBoundsSize() * 0.5f;
                    return Mathf.Abs(p.x) <= extents.x && Mathf.Abs(p.y) <= extents.y && Mathf.Abs(p.z) <= extents.z;
            }
        }

        private Vector3 SampleVolumeSpawnPosition(Vector3 center, Vector3 extents)
        {
            switch (volumeShape)
            {
                case SwarmVolumeShape.Box:
                {
                    var p = new Vector3(
                        Random.Range(-extents.x, extents.x),
                        Random.Range(-extents.y, extents.y),
                        Random.Range(-extents.z, extents.z));

                    return center + VolumeRotation * p;
                }
            }

            var r = SafeVolumeRadius;
            Vector3 local;

            switch (volumeShape)
            {
                case SwarmVolumeShape.Sphere:
                    local = Random.insideUnitSphere * r;
                    break;
                case SwarmVolumeShape.Cylinder:
                    var circle = Random.insideUnitCircle * r;
                    local = new Vector3(circle.x, Random.Range(-SafeVolumeHeight * 0.5f, SafeVolumeHeight * 0.5f),
                        circle.y);
                    break;
                default:
                    SampleCapsuleSpawn(r, out local);
                    break;
            }

            return center + VolumeRotation * local;
        }

        private void DrawVolumeGizmos()
        {
            var rotation = VolumeRotation;
            var previous = Gizmos.matrix;
            Gizmos.matrix = Matrix4x4.TRS(VolumeCenter, rotation, Vector3.one);

            if (drawBounds)
            {
                Gizmos.color = Color.cyan;
                DrawVolumeShape(0.0f);
            }

            if (drawMargin)
            {
                Gizmos.color = Color.yellow;
                DrawVolumeShape(boundsMargin);
            }

            Gizmos.matrix = previous;
        }

        private void DrawVolumeShape(float inset)
        {
            if (volumeShape == SwarmVolumeShape.Box)
            {
                DrawBoxVolumeShape(inset);
                return;
            }

            var radius = Mathf.Max(0.001f, SafeVolumeRadius - Mathf.Min(inset, SafeVolumeRadius * 0.9f));

            if (volumeShape == SwarmVolumeShape.Sphere)
            {
                Gizmos.DrawWireSphere(Vector3.zero, radius);
                return;
            }

            var halfHeight = SafeVolumeHeight * 0.5f;

            if (volumeShape == SwarmVolumeShape.Capsule)
            {
                DrawCapsuleVolumeShape(halfHeight, radius);
                return;
            }

            DrawCylinderVolumeShape(halfHeight, radius, inset);
        }

        private void SampleCapsuleSpawn(float r, out Vector3 local)
        {
            var halfHeight = SafeVolumeHeight * 0.5f;
            local = Vector3.zero;

            for (var attempt = 0; attempt < 64; attempt++)
            {
                local = new Vector3(Random.Range(-r, r), Random.Range(-halfHeight, halfHeight), Random.Range(-r, r));
                var segmentHalf = Mathf.Max(0.0f, halfHeight - r);
                var nearestAxis = new Vector3(0.0f, Mathf.Clamp(local.y, -segmentHalf, segmentHalf), 0.0f);

                if ((local - nearestAxis).sqrMagnitude <= r * r)
                    break;
            }

            var capsuleHalf = Mathf.Max(0.0f, halfHeight - r);
            var axisPos = new Vector3(0.0f, Mathf.Clamp(local.y, -capsuleHalf, capsuleHalf), 0.0f);
            var diff = local - axisPos;

            if (diff.sqrMagnitude > r * r)
                local = axisPos + diff.normalized * (r * 0.999f);
        }

        private void DrawBoxVolumeShape(float inset)
        {
            var extents = GetSafeBoundsSize() * 0.5f;
            var margin = new Vector3(
                Mathf.Min(inset, extents.x * 0.9f),
                Mathf.Min(inset, extents.y * 0.9f),
                Mathf.Min(inset, extents.z * 0.9f));

            Gizmos.DrawWireCube(Vector3.zero, (extents - margin) * 2.0f);
        }

        private void DrawCapsuleVolumeShape(float halfHeight, float radius)
        {
            var segmentHalf = Mathf.Max(0.0f, halfHeight - SafeVolumeRadius);
            var top = Vector3.up * segmentHalf;
            var bottom = -top;

            Gizmos.DrawWireSphere(top, radius);
            Gizmos.DrawWireSphere(bottom, radius);

            for (var n = 0; n < 4; n++)
            {
                var angle = n * Mathf.PI * 0.5f;
                var side = new Vector3(Mathf.Cos(angle), 0.0f, Mathf.Sin(angle)) * radius;
                Gizmos.DrawLine(top + side, bottom + side);
            }
        }

        private static void DrawCylinderVolumeShape(float halfHeight, float radius, float inset)
        {
            var y = Mathf.Max(0.001f, halfHeight - Mathf.Min(inset, halfHeight * 0.9f));
            const int segments = 32;

            for (var n = 0; n < segments; n++)
            {
                var a = n * Mathf.PI * 2.0f / segments;
                var b = (n + 1) * Mathf.PI * 2.0f / segments;
                var p1 = new Vector3(Mathf.Cos(a) * radius, y, Mathf.Sin(a) * radius);
                var p2 = new Vector3(Mathf.Cos(b) * radius, y, Mathf.Sin(b) * radius);

                Gizmos.DrawLine(p1, p2);
                Gizmos.DrawLine(new Vector3(p1.x, -y, p1.z), new Vector3(p2.x, -y, p2.z));

                if (n % 8 == 0)
                    Gizmos.DrawLine(p1, new Vector3(p1.x, -y, p1.z));
            }
        }
    }
}
