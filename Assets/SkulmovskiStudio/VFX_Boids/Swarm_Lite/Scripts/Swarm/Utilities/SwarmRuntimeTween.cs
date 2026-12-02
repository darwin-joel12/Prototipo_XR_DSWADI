// -----------------------------------------------------------------------------
// SwarmRuntimeTween.cs
//
// Copyright (c) [2026] Skulmovski Studio. All rights reserved.
// [Skulmovski Studio / https://skulmovski.studio/]
//
// Redistribution or resale outside of its original distribution channel is
// not permitted without written permission from Skulmovski Studio.
// -----------------------------------------------------------------------------

using System;
using UnityEngine;

namespace SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm.Utilities
{
    public enum SwarmEase
    {
        Linear = 0,
        Smooth = 1
    }

    internal struct SwarmRuntimeTween
    {
        private float _from, _to, _elapsed, _duration;
        private SwarmEase _ease;
        public bool Active { get; private set; }

        public void Cancel() => Active = false;

        public void Start(float current, float target, float seconds, SwarmEase interpolation)
        {
            if (float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds < 0f)
                throw new ArgumentOutOfRangeException(nameof(seconds), "Duration must be finite and nonnegative.");

            if (interpolation != SwarmEase.Linear && interpolation != SwarmEase.Smooth)
                throw new ArgumentOutOfRangeException(nameof(interpolation));

            _from = current;
            _to = target;
            _duration = seconds;
            _elapsed = 0f;
            _ease = interpolation;
            Active = seconds > 0f && current != target;
        }

        public float Advance(float deltaTime)
        {
            if (!Active)
                return _to;

            _elapsed += Mathf.Max(0f, deltaTime);

            var t = Mathf.Clamp01(_elapsed / _duration);

            if (_ease == SwarmEase.Smooth)
                t = t * t * (3f - 2f * t);

            var value = Mathf.LerpUnclamped(_from, _to, t);

            if (!(_elapsed >= _duration))
                return value;

            Active = false;
            value = _to;

            return value;
        }
    }
}
