// -----------------------------------------------------------------------------
// SwarmPrototypeEditor.Spatial.cs
//
// Copyright (c) [2026] Skulmovski Studio. All rights reserved.
// [Skulmovski Studio / https://skulmovski.studio/]
//
// Redistribution or resale outside of its original distribution channel is
// not permitted without written permission from Skulmovski Studio.
// -----------------------------------------------------------------------------

#if UNITY_EDITOR
using UnityEditor;

namespace SkulmovskiStudio.VFX_Boids.Swarm_Lite.Editor.Inspectors
{
    public sealed partial class SwarmPrototypeEditor
    {
        private void DrawVolumeFields()
        {
            using (new EditorGUI.IndentLevelScope())
            {
                DrawField("volumeShape", "Shape");
                var kind = serializedObject.FindProperty("volumeShape").enumValueIndex;
                if (kind != 1)
                    DrawField("volumeUseRotation", "Use Rotation");
                if (kind == 0)
                    DrawField("boundsSize", "Size");
                else
                {
                    DrawField("volumeRadius", "Radius");
                    if (kind is 2 or 3)
                        DrawField("volumeHeight", "Height");
                }

                DrawField("volumeAllowTemporaryExit", "Allow Temporary Exit");
                if (serializedObject.FindProperty("volumeAllowTemporaryExit").boolValue)
                    DrawField("volumeReturnGrowth", "Return Growth");
                DrawField("boundsMargin", "Soft Margin");
                DrawField("boundsWeight", "Steering Weight");
                DrawField("boundsMaxForce", "Max Steering Force");
                DrawField("boundsLookAhead", "Look Ahead");
            }
        }
    }
}
#endif
