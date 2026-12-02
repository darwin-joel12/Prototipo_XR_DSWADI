// -----------------------------------------------------------------------------
// SwarmPresetSaveUtility.cs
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
using UnityEditor;
using UnityEngine;
using SwarmSystem = SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm.SwarmSystem;

namespace SkulmovskiStudio.VFX_Boids.Swarm_Lite.Editor.Presets
{
    internal static class SwarmPresetSaveUtility
    {
        internal static SwarmPresetAsset SaveAs(SwarmSystem controller)
        {
            if (!controller)
                return null;

            var path = EditorUtility.SaveFilePanelInProject("Save Swarm Movement Preset", "SwarmMovement", "swarm",
                "Save boid motion and obstacle avoidance response settings as a .swarm file.");

            if (string.IsNullOrEmpty(path))
                return null;

            var temporaryPath = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            var backupPath = path + "." + Guid.NewGuid().ToString("N") + ".bak";
            var existed = File.Exists(path);
            var published = false;
            var restored = false;
            var succeeded = false;

            try
            {
                WriteValidatedTemporaryPreset(controller, temporaryPath);

                if (existed)
                    File.Replace(temporaryPath, path, backupPath);
                else
                    File.Move(temporaryPath, path);

                published = true;

                var asset = ImportSavedPreset(path);

                Undo.RecordObject(controller, "Assign Swarm Movement Preset");
                controller.EditorAssignPreset(asset);
                EditorUtility.SetDirty(controller);
                if (PrefabUtility.IsPartOfPrefabInstance(controller))
                    PrefabUtility.RecordPrefabInstancePropertyModifications(controller);
                EditorGUIUtility.PingObject(asset);
                succeeded = true;
                return asset;
            }
            catch (Exception exception)
            {
                if (published || File.Exists(backupPath))
                {
                    try
                    {
                        RestorePreviousPreset(path, backupPath, existed);

                        restored = true;
                    }
                    catch (Exception restoreException)
                    {
                        Debug.LogError($"[Swarm] Could not restore preset '{path}'. " +
                                       $"Backup retained at '{backupPath}': {restoreException.Message}", controller);
                    }
                }

                Debug.LogError($"[Swarm] Failed to save movement preset: {exception.Message}", controller);

                return null;
            }
            finally
            {
                TryDelete(temporaryPath);

                if (succeeded || restored)
                    TryDelete(backupPath);
            }
        }

        private static void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Swarm] Could not remove temporary file '{path}': {exception.Message}");
            }
        }

        private static bool IsImportedPresetInvalid(SwarmPresetAsset asset) => !asset || !asset.IsValid;

        private static void WriteValidatedTemporaryPreset(SwarmSystem controller, string temporaryPath)
        {
            var data = controller.EditorCapturePresetData();

            data.Validate();
            SwarmPresetBinaryCodec.Write(temporaryPath, data);
            SwarmPresetBinaryCodec.Read(temporaryPath);
        }

        private static SwarmPresetAsset ImportSavedPreset(string path)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var asset = AssetDatabase.LoadAssetAtPath<SwarmPresetAsset>(path);

            if (IsImportedPresetInvalid(asset))
                throw new InvalidDataException(asset
                    ? asset.ImportError
                    : "Unity did not import the .swarm asset.");
            return asset;
        }

        private static void RestorePreviousPreset(string path, string backupPath, bool existed)
        {
            if (existed)
            {
                if (!File.Exists(backupPath))
                    throw new FileNotFoundException("Previous .swarm preset backup is missing.",
                        backupPath);

                if (File.Exists(path))
                    File.Replace(backupPath, path, null);
                else
                    File.Move(backupPath, path);

                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
            else
            {
                if (!AssetDatabase.DeleteAsset(path))
                {
                    TryDelete(path);
                    TryDelete(path + ".meta");
                    AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
                }
            }
        }
    }
}
#endif
