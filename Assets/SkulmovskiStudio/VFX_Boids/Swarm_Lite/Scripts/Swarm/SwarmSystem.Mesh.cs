// -----------------------------------------------------------------------------
// SwarmSystem.Mesh.cs
//
// Copyright (c) [2026] Skulmovski Studio. All rights reserved.
// [Skulmovski Studio / https://skulmovski.studio/]
//
// Redistribution or resale outside of its original distribution channel is
// not permitted without written permission from Skulmovski Studio.
// -----------------------------------------------------------------------------

using System;
using SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm.Utilities;
using UnityEngine;
using UnityEngine.VFX;

namespace SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm
{
    public partial class SwarmSystem
    {
        [SerializeField] private Mesh sourceMesh;
        [SerializeField] private SwarmMeshAxis meshForwardAxis = SwarmMeshAxis.PositiveZ;
        [SerializeField] private SwarmMeshAxis meshUpAxis = SwarmMeshAxis.PositiveY;

        [SerializeField, HideInInspector] private Mesh preparedMesh;
        [SerializeField, HideInInspector] private Mesh preparedMeshSource;
        [SerializeField, HideInInspector] private SwarmMeshAxis preparedMeshForwardAxis;
        [SerializeField, HideInInspector] private SwarmMeshAxis preparedMeshUpAxis;
        [SerializeField, HideInInspector] private string preparedMeshDependencyHash;

        [NonSerialized] private VisualEffect _meshBoundVisualEffect;
        [NonSerialized] private VisualEffectAsset _meshBoundAsset;
        [NonSerialized] private Mesh _meshBoundValue;
        [NonSerialized] private Mesh _meshOriginalVfxValue;
        [NonSerialized] private bool _meshWasOverridden;

        private void BindVisualMesh()
        {
            if (!visualEffect)
            {
                ResetMeshBindingCache();
                return;
            }

            RefreshMeshBindingTarget();

            if (!visualEffect.HasMesh(SwarmShaderIds.VFXMesh))
            {
                ClearMeshBindingState();
                return;
            }

            var current = ActiveVisualMesh;

            if (!current)
            {
                RestorePreviousVisualMesh();
                return;
            }

            if (_meshWasOverridden && _meshBoundValue == current)
                return;

            ApplyVisualMesh(current);
        }

        private void RestorePreviousVisualMesh()
        {
            if (CanRestorePreviousVisualMesh())
                _meshBoundVisualEffect.SetMesh(SwarmShaderIds.VFXMesh, _meshOriginalVfxValue);

            ClearMeshBindingState();
        }

        private void ClearMeshBindingState()
        {
            _meshBoundValue = null;
            _meshOriginalVfxValue = null;
            _meshWasOverridden = false;
        }

        private void ResetMeshBindingCache()
        {
            RestorePreviousVisualMesh();
            _meshBoundVisualEffect = null;
            _meshBoundAsset = null;
        }

        private void RefreshMeshBindingTarget()
        {
            if (_meshBoundVisualEffect != visualEffect)
            {
                RestorePreviousVisualMesh();
                _meshBoundVisualEffect = visualEffect;
                _meshBoundAsset = visualEffect.visualEffectAsset;
            }
            else if (_meshBoundAsset != visualEffect.visualEffectAsset)
            {
                ClearMeshBindingState();
                _meshBoundAsset = visualEffect.visualEffectAsset;
            }
        }

        private bool CanRestorePreviousVisualMesh() =>
            _meshWasOverridden && _meshBoundVisualEffect &&
            _meshBoundVisualEffect.visualEffectAsset == _meshBoundAsset &&
            _meshBoundVisualEffect.HasMesh(SwarmShaderIds.VFXMesh);

        private void ApplyVisualMesh(Mesh current)
        {
            if (!_meshWasOverridden)
                _meshOriginalVfxValue = visualEffect.GetMesh(SwarmShaderIds.VFXMesh);

            visualEffect.SetMesh(SwarmShaderIds.VFXMesh, current);

            _meshBoundValue = current;
            _meshWasOverridden = true;
        }
    }
}
