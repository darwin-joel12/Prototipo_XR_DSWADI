// -----------------------------------------------------------------------------
// SwarmPrototypeEditor.MeshOrientation.cs
//
// Copyright (c) [2026] Skulmovski Studio. All rights reserved.
// [Skulmovski Studio / https://skulmovski.studio/]
//
// Redistribution or resale outside of its original distribution channel is
// not permitted without written permission from Skulmovski Studio.
// -----------------------------------------------------------------------------

#if UNITY_EDITOR
using SkulmovskiStudio.VFX_Boids.Swarm_Lite.Editor.MeshTools;
using SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm.Utilities;
using UnityEditor;
using UnityEngine;
using UnityEngine.VFX;
using SwarmSystem = SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm.SwarmSystem;

namespace SkulmovskiStudio.VFX_Boids.Swarm_Lite.Editor.Inspectors
{
    public sealed partial class SwarmPrototypeEditor
    {
        private static bool HasMeshProperty(VisualEffect selectedVfx) =>
            selectedVfx && selectedVfx.visualEffectAsset && selectedVfx.HasMesh(Shader.PropertyToID("Mesh"));

        private void DrawMeshOrientation(SwarmSystem controller, ref bool meshSettingsChanged, ref bool regenerateMesh)
        {
            var selectedVfx =
                serializedObject.FindProperty("visualEffect").objectReferenceValue as VisualEffect;
            var supportsMesh = HasMeshProperty(selectedVfx);

            if (supportsMesh)
                _meshOrientationExpanded = DrawFoldout("MeshOrientation", _meshOrientationExpanded, "Mesh Orientation");

            if (supportsMesh && _meshOrientationExpanded)
            {
                using (new EditorGUI.IndentLevelScope())
                {
                    EditorGUI.BeginChangeCheck();
                    DrawField("sourceMesh", "Source Mesh");
                    DrawField("meshForwardAxis", "Forward Axis (Nose)");
                    DrawField("meshUpAxis", "Up Axis (Top)");

                    meshSettingsChanged = EditorGUI.EndChangeCheck();

                    var sourceProperty = serializedObject.FindProperty("sourceMesh");
                    var forwardProperty = serializedObject.FindProperty("meshForwardAxis");
                    var upProperty = serializedObject.FindProperty("meshUpAxis");
                    var selectedMesh = sourceProperty?.objectReferenceValue as Mesh;
                    var selectedForward = (SwarmMeshAxis)forwardProperty.enumValueIndex;
                    var selectedUp = (SwarmMeshAxis)upProperty.enumValueIndex;

                    if (selectedMesh == null)
                        EditorGUILayout.HelpBox("Assign a Mesh to manage its orientation." +
                                                " Without a Source Mesh, the VFX Graph" +
                                                " retains its own default mesh.", MessageType.Info);
                    else if (!SwarmMeshOrientation.IsValid(selectedForward, selectedUp))
                        EditorGUILayout.HelpBox("Forward and Up must be " +
                                                "perpendicular. Choose axes on different" +
                                                " dimensions.", MessageType.Error);
                    else if (SwarmMeshOrientation.IsCanonical(selectedForward, selectedUp))
                        EditorGUILayout.HelpBox("Already oriented: +Z Forward " +
                                                "/ +Y Up. Source Mesh is used directly;" +
                                                " no copy is created.", MessageType.Info);
                    else
                    {
                        EditorGUILayout.HelpBox("A rotated Mesh asset is generated" +
                                                " automatically at:\n" +
                                                SwarmMeshOrientationEditorUtility.OutputFolder +
                                                "\nUVs, Vertex Colors, normals, tangents, " +
                                                "and submeshes are preserved.", MessageType.Info);

                        using (new EditorGUI.DisabledScope(true))
                            EditorGUILayout.ObjectField("Prepared Mesh", controller.PreparedMesh, typeof(Mesh), false);

                        using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
                            regenerateMesh = GUILayout.Button("Regenerate Oriented Mesh");
                    }
                }
            }
        }
    }
}
#endif
