// -----------------------------------------------------------------------------
// SwarmObstacleEditor.cs
//
// Copyright (c) [2026] Skulmovski Studio. All rights reserved.
// [Skulmovski Studio / https://skulmovski.studio/]
//
// Redistribution or resale outside of its original distribution channel is
// not permitted without written permission from Skulmovski Studio.
// -----------------------------------------------------------------------------

using SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm.Zones;
using UnityEditor;
using UnityEngine;

namespace SkulmovskiStudio.VFX_Boids.Swarm_Lite.Editor.Inspectors
{
    [CustomEditor(typeof(SwarmObstacleZone))]
    [CanEditMultipleObjects]
    public class SwarmObstacleEditor : UnityEditor.Editor
    {
        private SerializedProperty _mobility;
        private SerializedProperty _useAttachedCollider;
        private SerializedProperty _sourceCollider;
        private SerializedProperty _shape;
        private SerializedProperty _center;
        private SerializedProperty _boxSize;
        private SerializedProperty _sphereRadius;
        private SerializedProperty _capsuleRadius;
        private SerializedProperty _capsuleHeight;
        private SerializedProperty _capsuleAxis;
        private SerializedProperty _openAxes;
        private SerializedProperty _cylinderOpenEnds;
        private SerializedProperty _wallMargin;
        private SerializedProperty _cylinderRadius;
        private SerializedProperty _cylinderHeight;
        private SerializedProperty _cylinderAxis;
        private SerializedProperty _drawGizmo;

        private void OnEnable()
        {
            _mobility = serializedObject.FindProperty("mobility");
            _useAttachedCollider = serializedObject.FindProperty("useAttachedCollider");
            _sourceCollider = serializedObject.FindProperty("sourceCollider");
            _shape = serializedObject.FindProperty("shape");
            _center = serializedObject.FindProperty("center");
            _boxSize = serializedObject.FindProperty("boxSize");
            _sphereRadius = serializedObject.FindProperty("sphereRadius");
            _capsuleRadius = serializedObject.FindProperty("capsuleRadius");
            _capsuleHeight = serializedObject.FindProperty("capsuleHeight");
            _capsuleAxis = serializedObject.FindProperty("capsuleAxis");
            _openAxes = serializedObject.FindProperty("openAxes");
            _cylinderOpenEnds = serializedObject.FindProperty("cylinderOpenEnds");
            _wallMargin = serializedObject.FindProperty("wallMargin");
            _cylinderRadius = serializedObject.FindProperty("cylinderRadius");
            _cylinderHeight = serializedObject.FindProperty("cylinderHeight");
            _cylinderAxis = serializedObject.FindProperty("cylinderAxis");
            _drawGizmo = serializedObject.FindProperty("drawGizmo");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.LabelField("Obstacle", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_mobility);
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Shape Source", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_useAttachedCollider);

            if (!_useAttachedCollider.hasMultipleDifferentValues)
            {
                if (_useAttachedCollider.boolValue)
                    DrawColliderSource();
                else
                    DrawManualShape();
            }

            DrawWallSettings();
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Debug", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_drawGizmo);
            serializedObject.ApplyModifiedProperties();
        }

        private void DrawWallSettings()
        {
            GetWallShape(out var isBox, out var isCylinder);
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Wall Settings", EditorStyles.boldLabel);

            if (isBox)
            {
                EditorGUILayout.PropertyField(_openAxes, new GUIContent(
                    "Open Axes",
                    "Open one or two local axes. Other face pairs act as two-sided walls."));
                EditorGUILayout.PropertyField(_wallMargin, new GUIContent(
                    "Wall Margin",
                    "Extra world-space clearance from each active wall, added to Obstacle Agent Radius."));
            }
            else if (isCylinder)
            {
                EditorGUILayout.PropertyField(_cylinderOpenEnds, new GUIContent(
                    "Open Ends",
                    "Let boids pass through both ends along the cylinder's local axis."));
                EditorGUILayout.PropertyField(_wallMargin, new GUIContent(
                    "Wall Margin",
                    "Extra world-space clearance from the cylindrical wall, added to Obstacle Agent Radius."));
            }
            else
            {
                EditorGUILayout.PropertyField(_wallMargin, new GUIContent(
                    "Wall Margin",
                    "Extra world-space clearance around this obstacle, added to Obstacle Agent Radius."));
            }
        }

        private void DrawColliderSource()
        {
            EditorGUILayout.PropertyField(_sourceCollider);

            if (_sourceCollider.objectReferenceValue == null)
            {
                EditorGUILayout.HelpBox("Assign a BoxCollider, SphereCollider" +
                                        " or CapsuleCollider. An attached " +
                                        "supported collider is assigned " +
                                        "automatically when possible.", MessageType.Info);
                return;
            }

            if (HasUnsupportedSourceCollider())
            {
                EditorGUILayout.HelpBox("Only BoxCollider, SphereCollider " +
                                        "and CapsuleCollider are supported as " +
                                        "obstacle shape sources.", MessageType.Warning);
            }
        }

        private void DrawManualShape()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Manual Shape", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(_shape);
            EditorGUILayout.PropertyField(_center);

            if (_shape.hasMultipleDifferentValues)
                return;

            switch ((SwarmObstacleShape)_shape.enumValueIndex)
            {
                case SwarmObstacleShape.Sphere:
                    EditorGUILayout.PropertyField(_sphereRadius, new GUIContent("Radius", _sphereRadius.tooltip));
                    break;
                case SwarmObstacleShape.Capsule:
                    EditorGUILayout.PropertyField(_capsuleRadius, new GUIContent("Radius", _capsuleRadius.tooltip));
                    EditorGUILayout.PropertyField(_capsuleHeight, new GUIContent("Height", _capsuleHeight.tooltip));
                    EditorGUILayout.PropertyField(_capsuleAxis, new GUIContent("Axis", _capsuleAxis.tooltip));
                    break;
                case SwarmObstacleShape.Cylinder:
                    EditorGUILayout.PropertyField(_cylinderRadius, new GUIContent("Radius", _cylinderRadius.tooltip));
                    EditorGUILayout.PropertyField(_cylinderHeight, new GUIContent("Height", _cylinderHeight.tooltip));
                    EditorGUILayout.PropertyField(_cylinderAxis, new GUIContent("Axis", _cylinderAxis.tooltip));
                    break;
                case SwarmObstacleShape.Box:
                default:
                    EditorGUILayout.PropertyField(_boxSize, new GUIContent("Size", _boxSize.tooltip));
                    break;
            }
        }

        private bool UsesAttachedCollider() =>
            !_useAttachedCollider.hasMultipleDifferentValues && _useAttachedCollider.boolValue;

        private bool HasUnsupportedSourceCollider() =>
            _sourceCollider.objectReferenceValue is not BoxCollider &&
            _sourceCollider.objectReferenceValue is not SphereCollider &&
            _sourceCollider.objectReferenceValue is not CapsuleCollider;

        private void GetWallShape(out bool isBox, out bool isCylinder)
        {
            isBox = false;
            isCylinder = false;

            if (UsesAttachedCollider())
            {
                if (_sourceCollider.objectReferenceValue is BoxCollider)
                    isBox = true;
            }
            else if (!_shape.hasMultipleDifferentValues)
            {
                var current = (SwarmObstacleShape)_shape.enumValueIndex;

                isBox = current == SwarmObstacleShape.Box;
                isCylinder = current == SwarmObstacleShape.Cylinder;
            }
        }
    }
}
