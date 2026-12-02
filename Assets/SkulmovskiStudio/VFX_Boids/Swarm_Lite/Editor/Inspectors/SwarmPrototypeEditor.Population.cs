// -----------------------------------------------------------------------------
// SwarmPrototypeEditor.Population.cs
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
        private void DrawLifecycleFields()
        {
            using (new EditorGUI.IndentLevelScope())
            {
                DrawField("lifetimeEnabled", "Enable Lifetime");
                var enabled = serializedObject.FindProperty("lifetimeEnabled");

                if (enabled != null && enabled.boolValue)
                {
                    DrawField("lifetimeMin", "Lifetime Min (s)");
                    DrawField("lifetimeMax", "Lifetime Max (s)");
                }

                DrawField("lifecyclePollsPerSecond", "All Dead Polls / Second");
                DrawField("logAllBoidsDead", "Log All Boids Dead");
            }
        }

        private void DrawSpawnFields()
        {
            using (new EditorGUI.IndentLevelScope())
            {
                DrawField("initialSpeed", "Initial Speed");
                EditorGUILayout.HelpBox("The entire population spawns immediately inside the habitat volume, " +
                                        "with random initial directions.", MessageType.Info);
            }
        }
    }
}
#endif
