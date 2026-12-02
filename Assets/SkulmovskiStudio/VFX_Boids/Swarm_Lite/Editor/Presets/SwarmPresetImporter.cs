// -----------------------------------------------------------------------------
// SwarmPresetImporter.cs
//
// Copyright (c) [2026] Skulmovski Studio. All rights reserved.
// [Skulmovski Studio / https://skulmovski.studio/]
//
// Redistribution or resale outside of its original distribution channel is
// not permitted without written permission from Skulmovski Studio.
// -----------------------------------------------------------------------------

#if UNITY_EDITOR
using System;
using System.IO;
using SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Presets;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace SkulmovskiStudio.VFX_Boids.Swarm_Lite.Editor.Presets
{
    [ScriptedImporter(1, "swarm", AllowCaching = true)]
    public sealed class SwarmPresetImporter : ScriptedImporter
    {
        public override void OnImportAsset(AssetImportContext ctx)
        {
            var asset = ScriptableObject.CreateInstance<SwarmPresetAsset>();

            asset.name = Path.GetFileNameWithoutExtension(ctx.assetPath);

            ImportPresetData(ctx, asset);

            ctx.AddObjectToAsset("SwarmPreset", asset);
            ctx.SetMainObject(asset);
        }

        private static void ImportPresetData(AssetImportContext ctx, SwarmPresetAsset asset)
        {
            try
            {
                var data = SwarmPresetBinaryCodec.Read(ctx.assetPath);

                asset.SetImportedData(data, SwarmPresetBinaryCodec.CurrentFormatVersion);
            }
            catch (Exception exception)
            {
                asset.SetImportError(exception.Message);
                ctx.LogImportError($"[Swarm] Invalid preset '{ctx.assetPath}': {exception.Message}");
            }
        }
    }
}
#endif
