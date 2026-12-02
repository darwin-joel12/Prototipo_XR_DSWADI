// -----------------------------------------------------------------------------
// SwarmPrototypeEditor.Fields.cs
//
// Copyright (c) [2026] Skulmovski Studio. All rights reserved.
// [Skulmovski Studio / https://skulmovski.studio/]
//
// Redistribution or resale outside of its original distribution channel is
// not permitted without written permission from Skulmovski Studio.
// -----------------------------------------------------------------------------

#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SkulmovskiStudio.VFX_Boids.Swarm_Lite.Editor.Inspectors
{
    public sealed partial class SwarmPrototypeEditor
    {
        private static readonly string[] ReferenceFields =
        {
            "boidsCompute",
            "visualEffect",
            "world",
            "playOnEnable"
        };

        private static readonly string[] MeshOrientationFields =
        {
            "sourceMesh",
            "meshForwardAxis",
            "meshUpAxis",
            "preparedMesh",
            "preparedMeshSource",
            "preparedMeshForwardAxis",
            "preparedMeshUpAxis",
            "preparedMeshDependencyHash"
        };

        private static readonly string[] PopulationFields =
        {
            "boidCount"
        };

        private static readonly string[] SpawnFields =
        {
            "initialSpeed"
        };

        private static readonly string[] FlockingFields =
        {
            "neighborRadius",
            "separationRadius",
            "cohesionWeight",
            "alignmentWeight",
            "separationWeight",
            "maxSpeed",
            "maxForce"
        };

        private static readonly string[] WanderFields =
        {
            "wanderStrength",
            "wanderFrequency",
            "wanderPersistence"
        };

        private static readonly string[] MotionResponseFields =
        {
            "accelerationResponse",
            "speedMultiplierMin",
            "speedMultiplierMax"
        };

        private static readonly string[] ObstacleAvoidanceFields =
        {
            "obstacleAgentRadius",
            "obstacleDetectionDistance",
            "obstacleProbeAngle",
            "obstacleMaxTurnRate",
            "obstacleMinSpeedFactor"
        };

        private static readonly string[] VolumeFields =
        {
            "volumeShape",
            "volumeUseRotation",
            "volumeRadius",
            "volumeHeight",
            "volumeAllowTemporaryExit",
            "boundsSize",
            "boundsMargin",
            "boundsWeight",
            "boundsMaxForce",
            "boundsLookAhead",
            "volumeReturnGrowth"
        };

        private static readonly string[] LifecycleFields =
        {
            "lifetimeEnabled",
            "lifetimeMin",
            "lifetimeMax",
            "lifecyclePollsPerSecond",
            "onAllBoidsDead",
            "logAllBoidsDead"
        };

        private static readonly string[] DebugFields =
        {
            "drawBounds",
            "drawMargin"
        };

        private static readonly HashSet<string> KnownFields = CreateKnownFields();

        private void DrawField(string propertyName, string label)
        {
            var property = serializedObject.FindProperty(propertyName);

            if (property != null)
                EditorGUILayout.PropertyField(property, new GUIContent(label), true);
        }

        private void DrawIndentedFields(string[] names)
        {
            using (new EditorGUI.IndentLevelScope())
            {
                foreach (var name1 in names)
                {
                    var property = serializedObject.FindProperty(name1);

                    if (property != null)
                        EditorGUILayout.PropertyField(property, true);
                }
            }
        }

        private static HashSet<string> CreateKnownFields()
        {
            var known = new HashSet<string>
            {
                "m_Script",
                "preset"
            };

            AddKnownFields(known, ReferenceFields);
            AddKnownFields(known, MeshOrientationFields);
            AddKnownFields(known, PopulationFields);
            AddKnownFields(known, SpawnFields);
            AddKnownFields(known, LifecycleFields);
            AddKnownFields(known, FlockingFields);
            AddKnownFields(known, WanderFields);
            AddKnownFields(known, MotionResponseFields);
            AddKnownFields(known, ObstacleAvoidanceFields);
            AddKnownFields(known, VolumeFields);
            AddKnownFields(known, DebugFields);
            return known;
        }

        private static void AddKnownFields(HashSet<string> known, string[] names)
        {
            foreach (var name in names)
                known.Add(name);
        }

        private bool HasAdditionalFields()
        {
            var iterator = serializedObject.GetIterator();
            var enterChildren = true;

            while (iterator.NextVisible(enterChildren))
            {
                enterChildren = false;

                if (!KnownFields.Contains(iterator.name))
                    return true;
            }

            return false;
        }

        private void DrawAdditionalFields()
        {
            var iterator = serializedObject.GetIterator();
            var enterChildren = true;

            while (iterator.NextVisible(enterChildren))
            {
                enterChildren = false;

                if (!KnownFields.Contains(iterator.name))
                    EditorGUILayout.PropertyField(iterator.Copy(), true);
            }
        }
    }
}
#endif
