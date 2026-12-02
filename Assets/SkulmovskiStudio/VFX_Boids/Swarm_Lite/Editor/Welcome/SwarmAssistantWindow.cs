#if UNITY_EDITOR

using System.Collections.Generic;
using SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm.Utilities;
using UnityEditor;
using UnityEditor.PackageManager.UI;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace SkulmovskiStudio.VFX_Boids.Swarm_Lite.Editor.Welcome
{
    public sealed class SwarmAssistantWindow : SkulmovskiAssistantWindowBase
    {
        private const string PackageRoot = SwarmPaths.AssetRoot + "/";
        private const string DemoScenePath = PackageRoot + "Demo/Scenes/VFX_Swarm_LITE_Demo.unity";
        private const string AssetName = SwarmPaths.ProductName;
        private const string AssistantName = "VFX Setup Assistant";
        private const string MenuRoot = SwarmPaths.MenuRoot;

        [InitializeOnLoadMethod]
        private static void AutoShowOnFirstImport() =>
            ShowOnFirstImport<SwarmAssistantWindow>(AssetName + " — " + AssistantName);

        [MenuItem(MenuRoot + AssistantName, false, 1)]
        private static void Open() => OpenWindow<SwarmAssistantWindow>(AssetName + " — " + AssistantName);

        [MenuItem(MenuRoot + "Enable Assistant", false, 200)]
        private static void Enable() => SetGloballyDisabled<SwarmAssistantWindow>(false);

        protected override List<ChecklistSection> BuildChecklist() => new()
        {
            new ChecklistSection("Project-Wide Settings", new List<ChecklistItem>
            {
                ChecklistItem.ManualCheck(
                    "Active Pipeline is URP",
                    "This package targets Universal Render Pipeline only",
                    EvaluatePipelineIsUrp),

                ChecklistItem.Check(
                    "Visual Effect Graph Package Installed",
                    "Visual Effect Graph is required to render the GPU-simulated boids",
                    EvaluateVfxGraphPackage,
                    OpenPackageManagerForVfxGraph,
                    "Open Package Manager")
            }, showProgress: true),

            new ChecklistSection("Useful Tools", new List<ChecklistItem>
            {
                ChecklistItem.QuickAction(
                    "[!] Recompile VFX Graphs",
                    "Freshly-imported VFX Graphs sometimes don't compile correctly the first time",
                    ForceReimportVfxAssets,
                    actionLabel: "Recompile VFX Graphs"),
                ChecklistItem.QuickAction(
                    "Explore the Demo",
                    "Open the included Swarm demo scene to explore the setup and movement settings. " +
                    "Unity will ask you to save changes to your current scenes before switching.",
                    OpenDemoScene,
                    actionLabel: "Open Demo Scene"),
                ChecklistItem.QuickAction(
                    "Swarm Control Center · Lite Edition",
                    "Manage the swarm's setup, movement, space and population in one window.",
                    OpenControlCenter,
                    actionLabel: "Open Control Center")
            }),

            new ChecklistSection("Additional Notes", new List<ChecklistItem>
            {
                ChecklistItem.Reminder(
                    "Start With The Demo",
                    "Open the demo and use Swarm Control Center · Lite Edition to inspect its controller. " +
                    "The Overview tab shows the assigned VFX, population and where the swarm moves."),

                ChecklistItem.Reminder(
                    "Connect Obstacles",
                    "Assign a Swarm World to the controller and add obstacles to that World's lists. " +
                    "Placing them in the scene alone does not connect them to the swarm. " +
                    "Controllers sharing a World use the same obstacles."),

                ChecklistItem.Reminder(
                    "Mesh And Visual Settings",
                    "Choose the mesh and its orientation in Setup. Adjust colors, size and mesh animation on the Visual Effect component. " +
                    "Fish animation bends the body sideways. Wing animation uses mirrored left and right wings; " +
                    "both need a suitable mesh and correctly configured deformation settings."),

                ChecklistItem.Reminder(
                    "Prepare Vertex Colors For Mesh Animation",
                    "Mesh shape alone is not enough: paint and export the animation mask in Vertex Colors. " +
                    "Fish and wing animation both use the red channel to control which parts of the mesh move. " +
                    "Paint areas that should stay still toward 0 and animated areas toward 1, with smooth transitions where needed. " +
                    "A texture or material color does not replace this vertex mask."),

                ChecklistItem.Reminder(
                    "Apply Movement Presets",
                    "Assign a movement preset in Behaviour, then click Apply Preset. Assigning the reference alone does not apply its values. " +
                    "Movement presets do not change the mesh or VFX appearance."),

                ChecklistItem.Reminder(
                    "Share Movement Presets",
                    "Use Save As in Behaviour to create a .swarm file. Share that file and copy it into another project's Assets folder " +
                    "with Boids VFX installed, then assign it in Behaviour and click Apply Preset. " +
                    "Presets contain movement and obstacle avoidance response settings, without scene references. " +
                    "Meshes, VFX appearance, population, volumes and World objects are not included."),

                ChecklistItem.Reminder(
                    "Read The Documentation For Full Details",
                    "See the documentation for spawning, lifetime, volumes and mesh preparation. " +
                    "Use the Discord link at the top of this window if you need help.")
            })
        };

        [MenuItem(MenuRoot + "Disable Assistant", false, 201)]
        private static void Disable() => SetGloballyDisabled<SwarmAssistantWindow>(true);

        protected override string AssetTitle => AssetName;

        protected override string AssetTagline => AssistantName;

        private static ChecklistStatus EvaluatePipelineIsUrp() =>
            GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset
                ? ChecklistStatus.Ok
                : ChecklistStatus.Manual;

        private static ChecklistStatus EvaluateVfxGraphPackage()
        {
            var packages = PackageInfo.GetAllRegisteredPackages();
            if (packages == null)
                return ChecklistStatus.Error;

            foreach (var package in packages)
            {
                if (package.name == "com.unity.visualeffectgraph")
                    return ChecklistStatus.Ok;
            }

            return ChecklistStatus.Error;
        }

        private static string OpenPackageManagerForVfxGraph()
        {
            Window.Open("com.unity.visualeffectgraph");
            return "Opened Package Manager — install it there, then click Refresh.";
        }

        private static string OpenDemoScene()
        {
            if (Application.isPlaying)
            {
                Debug.LogWarning("[Boids VFX] Exit Play Mode before opening a demo scene.");
                return null;
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(DemoScenePath) == null)
            {
                Debug.LogWarning($"[Boids VFX] Demo scene not found: {DemoScenePath}");
                return null;
            }

            return OpenScene(DemoScenePath);
        }

        private static string OpenScene(string scenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return null;

            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            return $"Opened demo scene: '{scenePath}'.";
        }

        private static string OpenControlCenter() =>
            ExecuteMenuItem(MenuRoot + "Swarm Control Center · Lite Edition", "Swarm Control Center · Lite Edition");

        private static string ExecuteMenuItem(string menuPath, string displayName)
        {
            if (EditorApplication.ExecuteMenuItem(menuPath))
                return $"Opened {displayName}.";

            Debug.LogWarning($"[Boids VFX] Could not open {displayName}. Menu item not found: '{menuPath}'.");
            return null;
        }

        private static string ForceReimportVfxAssets()
        {
            if (Application.isPlaying)
            {
                Debug.LogWarning("[Boids VFX] Exit Play Mode before reimporting VFX Graphs.");
                return null;
            }

            if (!AssetDatabase.IsValidFolder(PackageRoot.TrimEnd('/')))
            {
                Debug.LogWarning($"[Boids VFX] Swarm folder not found at: {PackageRoot}");
                return null;
            }

            var guids = AssetDatabase.FindAssets("t:VisualEffectAsset", new[] { PackageRoot });
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!string.IsNullOrEmpty(path))
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }

            AssetDatabase.Refresh();
            return guids.Length == 0
                ? "No VFX Graph assets found to reimport."
                : $"Reimported {guids.Length} VFX Graph asset(s).";
        }
    }
}

#endif
