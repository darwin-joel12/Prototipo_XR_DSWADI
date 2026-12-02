// -----------------------------------------------------------------------------
// SwarmObstacleZone.cs
//
// Copyright (c) [2026] Skulmovski Studio. All rights reserved.
// [Skulmovski Studio / https://skulmovski.studio/]
//
// Redistribution or resale outside of its original distribution channel is
// not permitted without written permission from Skulmovski Studio.
// -----------------------------------------------------------------------------

using SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm.Data;
using UnityEngine;

namespace SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm.Zones
{
    public enum SwarmObstacleShape
    {
        Box = 0,
        Sphere = 1,
        Capsule = 2,
        Cylinder = 3
    }

    public enum SwarmObstacleOpenAxes
    {
        None = 0,
        X = 1,
        Y = 2,
        Z = 4,
        XY = X | Y,
        XZ = X | Z,
        YZ = Y | Z
    }

    public enum SwarmObstacleMobility
    {
        Static = 0,
        Dynamic = 1
    }

    public enum SwarmCapsuleAxis
    {
        X = 0,
        Y = 1,
        Z = 2
    }

    [ExecuteAlways]
    public class SwarmObstacleZone : MonoBehaviour
    {
        [Header("Obstacle")] [SerializeField] private SwarmObstacleMobility mobility = SwarmObstacleMobility.Static;

        [Header("Shape Source")] [SerializeField]
        private bool useAttachedCollider = true;

        [SerializeField] private Collider sourceCollider;

        [Header("Manual Shape")] [SerializeField]
        private SwarmObstacleShape shape = SwarmObstacleShape.Box;

        [SerializeField] private Vector3 center = Vector3.zero;
        [Space] [SerializeField] private Vector3 boxSize = Vector3.one;
        [Space] [SerializeField, Min(0.001f)] private float sphereRadius = 0.5f;
        [Space] [SerializeField, Min(0.001f)] private float capsuleRadius = 0.5f;
        [SerializeField, Min(0.002f)] private float capsuleHeight = 2.0f;
        [SerializeField] private SwarmCapsuleAxis capsuleAxis = SwarmCapsuleAxis.Y;

        [Header("Selective Walls")] [SerializeField]
        private SwarmObstacleOpenAxes openAxes = SwarmObstacleOpenAxes.None;

        [SerializeField] private bool cylinderOpenEnds;
        [SerializeField, Min(0.0f)] private float wallMargin;

        [Header("Manual Cylinder")] [SerializeField, Min(0.001f)]
        private float cylinderRadius = 0.5f;

        [SerializeField, Min(0.001f)] private float cylinderHeight = 2.0f;
        [SerializeField] private SwarmCapsuleAxis cylinderAxis = SwarmCapsuleAxis.Y;
        [Header("Debug")] [SerializeField] private bool drawGizmo = true;

        public SwarmObstacleMobility Mobility => mobility;

        private void Reset() => TryAssignAttachedCollider();

        private void OnValidate()
        {
            boxSize = new Vector3(
                Mathf.Max(0.001f, Mathf.Abs(boxSize.x)),
                Mathf.Max(0.001f, Mathf.Abs(boxSize.y)),
                Mathf.Max(0.001f, Mathf.Abs(boxSize.z))
            );

            sphereRadius = Mathf.Max(0.001f, sphereRadius);
            capsuleRadius = Mathf.Max(0.001f, capsuleRadius);
            capsuleHeight = Mathf.Max(capsuleRadius * 2.0f, capsuleHeight);
            cylinderRadius = Mathf.Max(0.001f, cylinderRadius);
            cylinderHeight = Mathf.Max(0.001f, cylinderHeight);
            wallMargin = Mathf.Max(0.0f, wallMargin);

            if ((int)openAxes < 0 || (int)openAxes > 6 || (int)openAxes == 7)
                openAxes = SwarmObstacleOpenAxes.None;

            if (useAttachedCollider && !sourceCollider)
                TryAssignAttachedCollider();
        }

        private void TryAssignAttachedCollider()
        {
            if (TryGetComponent(out BoxCollider boxCollider))
            {
                sourceCollider = boxCollider;
                return;
            }

            if (TryGetComponent(out SphereCollider sphereCollider))
            {
                sourceCollider = sphereCollider;
                return;
            }

            if (TryGetComponent(out CapsuleCollider capsuleCollider))
                sourceCollider = capsuleCollider;
        }

        public bool TryBuildData(out SwarmObstacleData data)
        {
            if (useAttachedCollider && sourceCollider)
            {
                switch (sourceCollider)
                {
                    case BoxCollider boxCollider:
                        data = BuildBoxData(boxCollider.center, boxCollider.size, boxCollider.transform);
                        return true;
                    case SphereCollider sphereCollider:
                        data = BuildSphereData(sphereCollider.center, sphereCollider.radius, sphereCollider.transform);
                        return true;
                    case CapsuleCollider capsuleCollider:
                        data = BuildCapsuleData(
                            capsuleCollider.center,
                            capsuleCollider.radius,
                            capsuleCollider.height,
                            (SwarmCapsuleAxis)capsuleCollider.direction,
                            capsuleCollider.transform
                        );

                        return true;
                }
            }

            switch (shape)
            {
                case SwarmObstacleShape.Box:
                    data = BuildBoxData(center, boxSize);
                    return true;

                case SwarmObstacleShape.Sphere:
                    data = BuildSphereData(center, sphereRadius);
                    return true;

                case SwarmObstacleShape.Capsule:
                    data = BuildCapsuleData(center, capsuleRadius, capsuleHeight, capsuleAxis);
                    return true;

                case SwarmObstacleShape.Cylinder:
                    data = BuildCylinderData(center, cylinderRadius, cylinderHeight, cylinderAxis);
                    return true;

                default:
                    data = default;
                    return false;
            }
        }

        public bool Contains(Vector3 worldPosition, float padding = 0.0f)
        {
            if (!TryBuildData(out SwarmObstacleData data))
                return false;

            padding = Mathf.Max(0.0f, padding) + data.wallSettings.y;

            var type = (SwarmObstacleShape)Mathf.RoundToInt(data.positionType.w);
            var obstacleCenter = new Vector3(data.positionType.x, data.positionType.y, data.positionType.z);
            var local = worldPosition - obstacleCenter;

            if (type == SwarmObstacleShape.Sphere)
            {
                var radius = data.shape.x + padding;
                return local.sqrMagnitude <= radius * radius;
            }

            var rotation = new Quaternion(
                data.rotation.x,
                data.rotation.y,
                data.rotation.z,
                data.rotation.w
            );

            local = Quaternion.Inverse(rotation) * local;

            switch (type)
            {
                case SwarmObstacleShape.Box:
                {
                    var extents = new Vector3(data.shape.x, data.shape.y, data.shape.z) + Vector3.one * padding;
                    var mask = Mathf.RoundToInt(data.wallSettings.x);

                    if (mask == 0)
                        return Mathf.Abs(local.x) <= extents.x && Mathf.Abs(local.y) <= extents.y &&
                               Mathf.Abs(local.z) <= extents.z;

                    var realExt = new Vector3(data.shape.x, data.shape.y, data.shape.z);
                    for (var axis = 0; axis < 3; axis++)
                    {
                        if ((mask & (1 << axis)) != 0)
                            continue;

                        var faceDistance = Mathf.Abs(Mathf.Abs(local[axis]) - realExt[axis]);

                        if (faceDistance > padding)
                            continue;

                        var withinFace = true;

                        for (var other = 0; other < 3; other++)
                        {
                            if (other != axis && Mathf.Abs(local[other]) > realExt[other] + padding)
                                withinFace = false;
                        }

                        if (withinFace)
                            return true;
                    }

                    return false;
                }
                case SwarmObstacleShape.Cylinder:
                {
                    var radial = new Vector2(local.x, local.z).magnitude;
                    var radius = data.shape.x;
                    var halfHeight = data.shape.y;

                    if (data.wallSettings.x > 0.5f)
                        return Mathf.Abs(radial - radius) <= padding && Mathf.Abs(local.y) <= halfHeight + padding;

                    return radial <= radius + padding && Mathf.Abs(local.y) <= halfHeight + padding;
                }
            }

            var capsuleRadiusWorld = data.shape.x + padding;
            var halfSegment = data.shape.y;
            var y = Mathf.Clamp(local.y, -halfSegment, halfSegment);
            var delta = local - new Vector3(0.0f, y, 0.0f);

            return delta.sqrMagnitude <= capsuleRadiusWorld * capsuleRadiusWorld;
        }

        private SwarmObstacleData BuildBoxData(Vector3 localCenter, Vector3 localSize, Transform shapeTransform = null)
        {
            var source = shapeTransform ? shapeTransform : transform;
            var scale = Abs(source.lossyScale);
            var worldCenter = source.TransformPoint(localCenter);
            var extents = Vector3.Scale(Abs(localSize), scale) * 0.5f;
            var rotation = source.rotation;

            return CreateData(
                SwarmObstacleShape.Box,
                worldCenter,
                rotation,
                new Vector3(extents.x, extents.y, extents.z),
                extents.magnitude
            );
        }

        private SwarmObstacleData BuildSphereData(Vector3 localCenter, float localRadius,
            Transform shapeTransform = null)
        {
            var source = shapeTransform ? shapeTransform : transform;
            var scale = Abs(source.lossyScale);
            var worldCenter = source.TransformPoint(localCenter);
            var radius = Mathf.Abs(localRadius) * Mathf.Max(scale.x, Mathf.Max(scale.y, scale.z));

            return CreateData(
                SwarmObstacleShape.Sphere,
                worldCenter,
                Quaternion.identity,
                new Vector3(radius, 0.0f, 0.0f),
                radius
            );
        }

        private SwarmObstacleData BuildCapsuleData(Vector3 localCenter, float localRadius, float localHeight,
            SwarmCapsuleAxis axis, Transform shapeTransform = null)
        {
            var source = shapeTransform ? shapeTransform : transform;
            var scale = Abs(source.lossyScale);
            var worldCenter = source.TransformPoint(localCenter);

            float axisScale;
            float radialScale;

            switch (axis)
            {
                case SwarmCapsuleAxis.X:
                    axisScale = scale.x;
                    radialScale = Mathf.Max(scale.y, scale.z);
                    break;

                case SwarmCapsuleAxis.Z:
                    axisScale = scale.z;
                    radialScale = Mathf.Max(scale.x, scale.y);
                    break;

                default:
                    axisScale = scale.y;
                    radialScale = Mathf.Max(scale.x, scale.z);
                    break;
            }

            var radius = Mathf.Abs(localRadius) * radialScale;
            var worldHeight = Mathf.Max(Mathf.Abs(localHeight) * axisScale, radius * 2.0f);
            var halfSegment = Mathf.Max(0.0f, worldHeight * 0.5f - radius);
            var axisRotation = Quaternion.FromToRotation(Vector3.up, GetLocalAxis(axis));
            var rotation = source.rotation * axisRotation;

            return CreateData(
                SwarmObstacleShape.Capsule,
                worldCenter,
                rotation,
                new Vector3(radius, halfSegment, 0.0f),
                halfSegment + radius
            );
        }

        private SwarmObstacleData BuildCylinderData(Vector3 localCenter, float localRadius, float localHeight,
            SwarmCapsuleAxis axis)
        {
            var scale = Abs(transform.lossyScale);
            var worldCenter = transform.TransformPoint(localCenter);

            float axisScale;
            float radialScale;

            switch (axis)
            {
                case SwarmCapsuleAxis.X:
                    axisScale = scale.x;
                    radialScale = Mathf.Max(scale.y, scale.z);
                    break;
                case SwarmCapsuleAxis.Z:
                    axisScale = scale.z;
                    radialScale = Mathf.Max(scale.x, scale.y);
                    break;
                default:
                    axisScale = scale.y;
                    radialScale = Mathf.Max(scale.x, scale.z);
                    break;
            }

            var radius = Mathf.Max(0.001f, Mathf.Abs(localRadius) * radialScale);
            var halfHeight = Mathf.Max(0.0005f, Mathf.Abs(localHeight) * axisScale * 0.5f);
            var rotation = transform.rotation * Quaternion.FromToRotation(Vector3.up, GetLocalAxis(axis));

            return CreateData(
                SwarmObstacleShape.Cylinder,
                worldCenter,
                rotation,
                new Vector3(radius, halfHeight, 0.0f),
                Mathf.Sqrt(radius * radius + halfHeight * halfHeight)
            );
        }

        private SwarmObstacleData CreateData(SwarmObstacleShape type, Vector3 worldCenter, Quaternion rotation,
            Vector3 shapeData, float boundsRadius) =>
            new()
            {
                positionType = new Vector4(worldCenter.x, worldCenter.y, worldCenter.z, (float)type),
                rotation = new Vector4(rotation.x, rotation.y, rotation.z, rotation.w),
                shape = new Vector4(shapeData.x, shapeData.y, shapeData.z, boundsRadius),

                wallSettings = new Vector4(
                    type == SwarmObstacleShape.Box ? (int)openAxes :
                    type == SwarmObstacleShape.Cylinder && cylinderOpenEnds ? 1.0f : 0.0f,
                    wallMargin, 0.0f, 0.0f)
            };

        private static Vector3 GetLocalAxis(SwarmCapsuleAxis axis) =>
            axis switch
            {
                SwarmCapsuleAxis.X => Vector3.right,
                SwarmCapsuleAxis.Z => Vector3.forward,
                _ => Vector3.up
            };

        private static Vector3 Abs(Vector3 value) =>
            new(
                Mathf.Abs(value.x),
                Mathf.Abs(value.y),
                Mathf.Abs(value.z)
            );

        private void OnDrawGizmos()
        {
            if (!drawGizmo || !TryBuildData(out var data))
                return;

            var type = (SwarmObstacleShape)Mathf.RoundToInt(data.positionType.w);
            var obstacleCenter = new Vector3(data.positionType.x, data.positionType.y, data.positionType.z);

            Gizmos.color = Color.red;

            if (type == SwarmObstacleShape.Sphere)
            {
                Gizmos.DrawWireSphere(obstacleCenter, data.shape.x);
                return;
            }

            var rotation = new Quaternion(data.rotation.x, data.rotation.y, data.rotation.z, data.rotation.w);
            var previousMatrix = Gizmos.matrix;

            Gizmos.matrix = Matrix4x4.TRS(obstacleCenter, rotation, Vector3.one);

            switch (type)
            {
                case SwarmObstacleShape.Box:
                {
                    var mask = Mathf.RoundToInt(data.wallSettings.x);

                    if (mask == 0)
                        Gizmos.DrawWireCube(Vector3.zero, new Vector3(data.shape.x, data.shape.y, data.shape.z) * 2.0f);
                    else
                    {
                        var ext = new Vector3(data.shape.x, data.shape.y, data.shape.z);

                        DrawBoxWalls(ext, mask);

                        if (data.wallSettings.y > 0.0f)
                        {
                            Gizmos.color = new Color(1.0f, 0.65f, 0.12f, 0.65f);
                            DrawBoxWallMargins(ext, mask, data.wallSettings.y);
                            Gizmos.color = Color.red;
                        }
                    }

                    break;
                }
                case SwarmObstacleShape.Cylinder:
                {
                    var open = data.wallSettings.x > 0.5f;

                    DrawWireCylinder(data.shape.x, data.shape.y, open);

                    if (open && data.wallSettings.y > 0.0f)
                    {
                        Gizmos.color = new Color(1.0f, 0.65f, 0.12f, 0.65f);
                        DrawWireCylinder(Mathf.Max(0.001f, data.shape.x - data.wallSettings.y), data.shape.y, true);
                        DrawWireCylinder(data.shape.x + data.wallSettings.y, data.shape.y, true);
                        Gizmos.color = Color.red;
                    }

                    break;
                }
                default:
                    DrawWireCapsule(data.shape.x, data.shape.y);
                    break;
            }

            Gizmos.matrix = previousMatrix;
        }

        private static void DrawBoxWalls(Vector3 ext, int openMask)
        {
            for (var axis = 0; axis < 3; axis++)
            {
                if ((openMask & (1 << axis)) != 0)
                    continue;

                var a = (axis + 1) % 3;
                var b = (axis + 2) % 3;

                for (var sign = -1; sign <= 1; sign += 2)
                {
                    var p0 = Vector3.zero;

                    p0[axis] = sign * ext[axis];

                    for (var i = -1; i <= 1; i += 2)
                    {
                        var start = p0;
                        var end = p0;

                        start[a] = i * ext[a];
                        end[a] = i * ext[a];
                        start[b] = -ext[b];
                        end[b] = ext[b];

                        Gizmos.DrawLine(start, end);

                        start = p0;
                        end = p0;
                        start[b] = i * ext[b];
                        end[b] = i * ext[b];
                        start[a] = -ext[a];
                        end[a] = ext[a];

                        Gizmos.DrawLine(start, end);
                    }
                }
            }
        }

        private static void DrawBoxWallMargins(Vector3 ext, int openMask, float margin)
        {
            for (var axis = 0; axis < 3; axis++)
            {
                if ((openMask & (1 << axis)) != 0)
                    continue;

                var a = (axis + 1) % 3;
                var b = (axis + 2) % 3;

                for (var side = -1; side <= 1; side += 2)
                {
                    for (var offset = -1; offset <= 1; offset += 2)
                    {
                        var faceCenter = Vector3.zero;
                        faceCenter[axis] = side * ext[axis] + offset * margin;

                        for (var sign = -1; sign <= 1; sign += 2)
                        {
                            var p0 = faceCenter;
                            var p1 = faceCenter;
                            p0[a] = p1[a] = sign * ext[a];
                            p0[b] = -ext[b];
                            p1[b] = ext[b];

                            Gizmos.DrawLine(p0, p1);

                            p0 = faceCenter;
                            p1 = faceCenter;
                            p0[b] = p1[b] = sign * ext[b];
                            p0[a] = -ext[a];
                            p1[a] = ext[a];

                            Gizmos.DrawLine(p0, p1);
                        }
                    }
                }
            }
        }

        private static void DrawWireCylinder(float radius, float halfHeight, bool openEnds)
        {
            const int segments = 32;

            for (var i = 0; i < segments; i++)
            {
                var a0 = i * Mathf.PI * 2.0f / segments;
                var a1 = (i + 1) * Mathf.PI * 2.0f / segments;
                var n0 = new Vector3(Mathf.Cos(a0), 0.0f, Mathf.Sin(a0)) * radius;
                var n1 = new Vector3(Mathf.Cos(a1), 0.0f, Mathf.Sin(a1)) * radius;

                Gizmos.DrawLine(n0 + Vector3.up * halfHeight, n1 + Vector3.up * halfHeight);
                Gizmos.DrawLine(n0 - Vector3.up * halfHeight, n1 - Vector3.up * halfHeight);

                if (i % 8 == 0)
                    Gizmos.DrawLine(n0 - Vector3.up * halfHeight, n0 + Vector3.up * halfHeight);
            }

            if (openEnds)
                return;

            Gizmos.DrawLine(Vector3.left * radius + Vector3.up * halfHeight,
                Vector3.right * radius + Vector3.up * halfHeight);
            Gizmos.DrawLine(Vector3.left * radius - Vector3.up * halfHeight,
                Vector3.right * radius - Vector3.up * halfHeight);
        }

        private static void DrawWireCapsule(float radius, float halfSegment)
        {
            var top = Vector3.up * halfSegment;
            var bottom = Vector3.down * halfSegment;

            Gizmos.DrawWireSphere(top, radius);
            Gizmos.DrawWireSphere(bottom, radius);

            Gizmos.DrawLine(top + Vector3.right * radius, bottom + Vector3.right * radius);
            Gizmos.DrawLine(top - Vector3.right * radius, bottom - Vector3.right * radius);
            Gizmos.DrawLine(top + Vector3.forward * radius, bottom + Vector3.forward * radius);
            Gizmos.DrawLine(top - Vector3.forward * radius, bottom - Vector3.forward * radius);
        }
    }
}
