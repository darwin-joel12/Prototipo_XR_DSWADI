// -----------------------------------------------------------------------------
// SwarmPaths.cs
//
// Copyright (c) [2026] Skulmovski Studio. All rights reserved.
// [Skulmovski Studio / https://skulmovski.studio/]
//
// Redistribution or resale outside of its original distribution channel is
// not permitted without written permission from Skulmovski Studio.
// -----------------------------------------------------------------------------

namespace SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm.Utilities
{
    public static class SwarmPaths
    {
        public const string AssetRoot = "Assets/SkulmovskiStudio/VFX_Boids/Swarm_Lite";
        public const string ProductName = "Boids VFX · Lite · Flocking, Swarm Navigation & Behaviour · URP";
        public const string ComputeShader = AssetRoot + "/Shaders/Compute/CS_SwarmBoids.compute";
        public const string GeneratedMeshes = AssetRoot + "/Generated/Meshes";

        public const string MenuRoot =
            "Tools/Skulmovski Studio/Boids VFX · Lite · Flocking, Swarm Navigation && Behaviour · URP/";

        public const string ControlCenterMenu = MenuRoot + "Swarm Control Center · Lite Edition";

        public const string CommonStyle = "UI/Common.uss";
        public const string ControlCenterStyle = "UI/SwarmControlCenter.uss";
        public const string ThemesFolder = "Themes/";
        public const string TexturesFolder = "Textures/";
        public const string LightTheme = "ThemeLight.uss";
        public const string DarkTheme = "ThemeDark.uss";
        public const string StudioLogo = "T_Logo.png";
        public const string LightThemeIcon = "T_Icon_ThemeLight.png";
        public const string DarkThemeIcon = "T_Icon_ThemeDark.png";
    }
}
