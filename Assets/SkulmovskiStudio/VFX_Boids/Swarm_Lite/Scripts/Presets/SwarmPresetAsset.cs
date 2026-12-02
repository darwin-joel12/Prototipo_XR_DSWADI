using System;
using UnityEngine;

namespace SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Presets
{
    // The main Unity asset imported from a .swarm file.
    public sealed class SwarmPresetAsset : ScriptableObject
    {
        [SerializeField, HideInInspector] private int formatVersion;
        [SerializeField, HideInInspector] private bool isValid;
        [SerializeField, HideInInspector] private string importError;
        [SerializeField, HideInInspector] private SwarmPresetData data;

        public int FormatVersion => formatVersion;
        public bool IsValid => isValid && data != null;
        public string ImportError => importError;

        public SwarmPresetData CreateDataCopy() => IsValid ? data.Clone() : null;

        public void SetImportedData(SwarmPresetData value, int version)
        {
            if (value == null)
                throw new ArgumentNullException(nameof(value));

            value.Validate();
            data = value.Clone();
            formatVersion = version;
            isValid = true;
            importError = string.Empty;
        }

        public void SetImportError(string message)
        {
            data = null;
            formatVersion = 0;
            isValid = false;
            importError = string.IsNullOrEmpty(message) ? "Unknown .swarm import error." : message;
        }
    }
}
