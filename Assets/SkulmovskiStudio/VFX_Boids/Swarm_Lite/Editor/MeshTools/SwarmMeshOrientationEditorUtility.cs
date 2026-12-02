// -----------------------------------------------------------------------------
// SwarmMeshOrientationEditorUtility.cs
//
// Copyright (c) [2026] Skulmovski Studio. All rights reserved.
// [Skulmovski Studio / https://skulmovski.studio/]
//
// Redistribution or resale outside of its original distribution channel is
// not permitted without written permission from Skulmovski Studio.
// -----------------------------------------------------------------------------

#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm.Utilities;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using SwarmSystem = SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm.SwarmSystem;

#if UNITY_6000_4_OR_NEWER
using SwarmObjectId = UnityEngine.EntityId;
#else
using SwarmObjectId = System.Int32;
#endif

namespace SkulmovskiStudio.VFX_Boids.Swarm_Lite.Editor.MeshTools
{
    internal static class SwarmMeshOrientationEditorUtility
    {
        internal const string OutputFolder = SwarmPaths.GeneratedMeshes;
        private const double IdleDelaySeconds = 0.4;

        private sealed class PendingSync
        {
            internal SwarmSystem Controller;
            internal bool Force;
            internal double DueTime;
        }

        private static readonly Dictionary<SwarmObjectId, PendingSync> Pending = new();
        private static readonly List<SwarmObjectId> DueIds = new();

        internal static void QueueSync(SwarmSystem controller, bool force = false)
        {
            if (CannotQueueMeshSync(controller))
                return;

#if UNITY_6000_4_OR_NEWER
            var instanceId = controller.GetEntityId();
#else
            var instanceId = controller.GetInstanceID();
#endif

            if (!Pending.TryGetValue(instanceId, out var pending))
            {
                pending = new PendingSync { Controller = controller };
                Pending.Add(instanceId, pending);
            }

            pending.Force |= force;
            pending.DueTime = EditorApplication.timeSinceStartup + IdleDelaySeconds;
            EditorApplication.update -= ProcessPending;
            EditorApplication.update += ProcessPending;
        }

        private static void ProcessPending()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Pending.Clear();
                EditorApplication.update -= ProcessPending;
                return;
            }

            if (IsEditorBusy())
                return;

            var now = EditorApplication.timeSinceStartup;

            DueIds.Clear();

            foreach (var entry in Pending.Where(entry => now >= entry.Value.DueTime))
                DueIds.Add(entry.Key);

            for (var i = 0; i < DueIds.Count; i++)
            {
                var id = DueIds[i];

                if (!Pending.Remove(id, out var pending))
                    continue;

                var controller = pending.Controller;

                if (controller && !TrySync(controller, pending.Force, out var error))
                    Debug.LogWarning("[Swarm Mesh Orientation] " + error, controller);
            }

            if (Pending.Count == 0)
                EditorApplication.update -= ProcessPending;
        }

        internal static bool TrySync(SwarmSystem controller, bool force, out string error)
        {
            error = null;
            var source = controller.SourceMesh;
            var forward = controller.MeshForwardAxis;
            var up = controller.MeshUpAxis;

            if (DoesNotNeedMeshPreparation(source, forward, up))
            {
                if (controller.PreparedMesh)
                    StorePreparation(controller, null, null, forward, up, string.Empty);

                return true;
            }

            if (!SwarmMeshOrientation.IsValid(forward, up))
            {
                error = "Forward and Up cannot lie on the same axis. Choose perpendicular axes.";
                return false;
            }

            var sourcePath = AssetDatabase.GetAssetPath(source);

            if (string.IsNullOrEmpty(sourcePath) ||
                !AssetDatabase.TryGetGUIDAndLocalFileIdentifier(source, out var guid, out var localId))
            {
                error = "Source Mesh must be saved as an asset in the Unity project.";
                return false;
            }

            var dependencyHash = AssetDatabase.GetAssetDependencyHash(sourcePath).ToString();
            var identity = guid + ":" + localId + ":" + dependencyHash;
            var shortId = Hash128.Compute(identity).ToString().Substring(0, 8);
            var assetName = SafeFileName(source.name) + "_Fwd-" + AxisLabel(forward) + "_Up-" + AxisLabel(up) + "_" +
                            shortId;
            var path = OutputFolder + "/" + assetName + ".asset";

            if (CanKeepPreparedMesh(force, controller, path, source, forward, up, dependencyHash))
                return true;

            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);

            if (!force && existing)
            {
                StorePreparation(controller, existing, source, forward, up, dependencyHash);
                return true;
            }

            if (!source.isReadable)
            {
                error = "'" + source.name + "' is not readable. Enable Read/Write" +
                        " in its Model Import Settings, then regenerate.";
                return false;
            }

            Mesh rotated = null;

            try
            {
                var rotation = SwarmMeshOrientation.ToCanonicalRotation(forward, up);

                rotated = Object.Instantiate(source);
                rotated.hideFlags = HideFlags.None;
                rotated.name = assetName;

                RotateMeshChannels(source, rotated, rotation);

                rotated.RecalculateBounds();
                EnsureFolder(OutputFolder);
                var saved = existing;

                if (saved)
                {
                    EditorUtility.CopySerialized(rotated, saved);
                    saved.name = assetName;
                    EditorUtility.SetDirty(saved);
                    Object.DestroyImmediate(rotated);
                    rotated = null;
                }
                else
                {
                    if (AssetDatabase.LoadMainAssetAtPath(path) != null)
                        throw new InvalidOperationException("Output path is occupied by a non-Mesh asset: " + path);

                    AssetDatabase.CreateAsset(rotated, path);
                    saved = rotated;
                    rotated = null;
                }

                AssetDatabase.SaveAssets();
                StorePreparation(controller, saved, source, forward, up, dependencyHash);
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
            finally
            {
                if (rotated)
                    Object.DestroyImmediate(rotated);
            }
        }

        private static bool IsPreparedFor(SwarmSystem controller, Mesh source, SwarmMeshAxis forward,
            SwarmMeshAxis up, string dependencyHash)
        {
            var serialized = new SerializedObject(controller);

            return serialized.FindProperty("preparedMeshSource").objectReferenceValue == source &&
                   serialized.FindProperty("preparedMeshForwardAxis").enumValueIndex == (int)forward &&
                   serialized.FindProperty("preparedMeshUpAxis").enumValueIndex == (int)up &&
                   serialized.FindProperty("preparedMeshDependencyHash").stringValue == dependencyHash &&
                   AssetDatabase.Contains(controller.PreparedMesh);
        }

        private static void StorePreparation(SwarmSystem controller, Mesh mesh, Mesh source, SwarmMeshAxis forward,
            SwarmMeshAxis up, string dependencyHash)
        {
            var serialized = new SerializedObject(controller);

            serialized.FindProperty("preparedMesh").objectReferenceValue = mesh;
            serialized.FindProperty("preparedMeshSource").objectReferenceValue = source;
            serialized.FindProperty("preparedMeshForwardAxis").enumValueIndex = (int)forward;
            serialized.FindProperty("preparedMeshUpAxis").enumValueIndex = (int)up;
            serialized.FindProperty("preparedMeshDependencyHash").stringValue = dependencyHash;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            if (PrefabUtility.IsPartOfPrefabInstance(controller))
                PrefabUtility.RecordPrefabInstancePropertyModifications(controller);

            EditorUtility.SetDirty(controller);
        }

        private static void EnsureFolder(string folder)
        {
            var segments = folder.Split('/');
            var current = "Assets";

            for (var i = 1; i < segments.Length; i++)
            {
                var next = current + "/" + segments[i];

                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, segments[i]);

                current = next;
            }
        }

        private static string AxisLabel(SwarmMeshAxis axis) => axis switch
        {
            SwarmMeshAxis.PositiveX => "PosX",
            SwarmMeshAxis.NegativeX => "NegX",
            SwarmMeshAxis.PositiveY => "PosY",
            SwarmMeshAxis.NegativeY => "NegY",
            SwarmMeshAxis.PositiveZ => "PosZ",
            SwarmMeshAxis.NegativeZ => "NegZ",
            _ => throw new ArgumentOutOfRangeException(nameof(axis), axis, "Unsupported mesh axis.")
        };

        private static string SafeFileName(string name)
        {
            if (string.IsNullOrEmpty(name))
                return "SwarmMesh";

            var chars = name.ToCharArray();

            for (var i = 0; i < chars.Length; i++)
            {
                var c = chars[i];

                if (IsInvalidAssetNameCharacter(c))
                    chars[i] = '_';
            }

            return new string(chars, 0, Math.Min(chars.Length, 48));
        }

        private static bool CannotQueueMeshSync(SwarmSystem controller) =>
            !controller || EditorApplication.isPlayingOrWillChangePlaymode;

        private static bool IsEditorBusy() => EditorApplication.isCompiling || EditorApplication.isUpdating;

        private static bool DoesNotNeedMeshPreparation(Mesh source, SwarmMeshAxis forward, SwarmMeshAxis up) =>
            !source || SwarmMeshOrientation.IsCanonical(forward, up);

        private static bool CanKeepPreparedMesh(bool force, SwarmSystem controller, string path, Mesh source,
            SwarmMeshAxis forward, SwarmMeshAxis up, string dependencyHash) =>
            !force && controller.PreparedMesh && AssetDatabase.GetAssetPath(controller.PreparedMesh) == path &&
            IsPreparedFor(controller, source, forward, up, dependencyHash);

        private static bool IsInvalidAssetNameCharacter(char c) =>
            !char.IsLetterOrDigit(c) && c != '_' && c != '-' && c != '.';

        private static void RotateMeshChannels(Mesh source, Mesh rotated, Quaternion rotation)
        {
            var positions = source.vertices;

            for (var i = 0; i < positions.Length; i++)
                positions[i] = rotation * positions[i];

            rotated.vertices = positions;
            RotateNormals(source, rotated, rotation, positions);
            RotateTangents(source, rotated, rotation, positions);
            RotateBlendShapes(source, rotated, rotation);
        }

        private static void RotateBlendShapes(Mesh source, Mesh rotated, Quaternion rotation)
        {
            if (source.blendShapeCount > 0)
            {
                rotated.ClearBlendShapes();
                var deltaVertices = new Vector3[source.vertexCount];
                var deltaNormals = new Vector3[source.vertexCount];
                var deltaTangents = new Vector3[source.vertexCount];

                for (var shape = 0; shape < source.blendShapeCount; shape++)
                {
                    var shapeName = source.GetBlendShapeName(shape);

                    for (var frame = 0; frame < source.GetBlendShapeFrameCount(shape); frame++)
                    {
                        source.GetBlendShapeFrameVertices(shape, frame, deltaVertices, deltaNormals, deltaTangents);

                        for (var i = 0; i < source.vertexCount; i++)
                        {
                            deltaVertices[i] = rotation * deltaVertices[i];
                            deltaNormals[i] = rotation * deltaNormals[i];
                            deltaTangents[i] = rotation * deltaTangents[i];
                        }

                        rotated.AddBlendShapeFrame(shapeName, source.GetBlendShapeFrameWeight(shape, frame),
                            deltaVertices, deltaNormals, deltaTangents);
                    }
                }
            }
        }

        private static void RotateNormals(Mesh source, Mesh rotated, Quaternion rotation, Vector3[] positions)
        {
            var normals = source.normals;

            if (normals.Length == positions.Length)
            {
                for (var i = 0; i < normals.Length; i++)
                    normals[i] = rotation * normals[i];

                rotated.normals = normals;
            }
        }

        private static void RotateTangents(Mesh source, Mesh rotated, Quaternion rotation, Vector3[] positions)
        {
            var tangents = source.tangents;

            if (tangents.Length == positions.Length)
            {
                for (var i = 0; i < tangents.Length; i++)
                {
                    var direction = rotation * new Vector3(tangents[i].x, tangents[i].y, tangents[i].z);

                    tangents[i] = new Vector4(direction.x, direction.y, direction.z, tangents[i].w);
                }

                rotated.tangents = tangents;
            }
        }
    }
}
#endif
