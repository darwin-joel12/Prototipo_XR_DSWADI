// -----------------------------------------------------------------------------
// SwarmVfxGraphDependency.cs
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
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.PackageManager;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace SkulmovskiStudio.VFX_Boids.Swarm_Lite.Editor.Dependencies
{
    [InitializeOnLoad]
    internal static class SwarmVfxGraphDependency
    {
        private const string PackageName = "com.unity.visualeffectgraph";
        private const string Define = "BOIDS_VFX_GRAPH";
        private static bool _pending;

        static SwarmVfxGraphDependency()
        {
            Events.registeredPackages += OnPackagesChanged;
            RequestSync();
        }

        internal static void RequestSync()
        {
            if (_pending)
                return;

            _pending = true;
            EditorApplication.update += SyncWhenReady;
        }

        private static void OnPackagesChanged(PackageRegistrationEventArgs args) => RequestSync();

        private static void SyncWhenReady()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating ||
                EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            var packages = PackageInfo.GetAllRegisteredPackages();

            if (packages == null)
                return;

            EditorApplication.update -= SyncWhenReady;
            _pending = false;

            var installed = Array.Exists(packages, package => package.name == PackageName);
            var group = BuildPipeline.GetBuildTargetGroup(EditorUserBuildSettings.activeBuildTarget);

            if (group == BuildTargetGroup.Unknown)
                return;

            SyncDefine(NamedBuildTarget.FromBuildTargetGroup(group), installed);

            if (group == BuildTargetGroup.Standalone)
                SyncDefine(NamedBuildTarget.Server, installed);
        }

        private static void SyncDefine(NamedBuildTarget target, bool installed)
        {
            var current = PlayerSettings.GetScriptingDefineSymbols(target);
            var symbols = new List<string>(current.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries));
            var present = symbols.Exists(symbol => symbol.Trim() == Define);

            if (present == installed)
                return;

            if (installed)
                symbols.Add(Define);
            else
                symbols.RemoveAll(symbol => symbol.Trim() == Define);

            PlayerSettings.SetScriptingDefineSymbols(target, string.Join(";", symbols));
        }
    }

    internal sealed class SwarmVfxGraphBuildTargetChanged : IActiveBuildTargetChanged
    {
        public int callbackOrder => 0;

        public void OnActiveBuildTargetChanged(BuildTarget previousTarget, BuildTarget newTarget) =>
            SwarmVfxGraphDependency.RequestSync();
    }
}
#endif
