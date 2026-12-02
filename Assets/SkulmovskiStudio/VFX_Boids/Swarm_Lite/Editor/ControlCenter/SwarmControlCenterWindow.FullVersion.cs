#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UIElements;

namespace SkulmovskiStudio.VFX_Boids.Swarm_Lite.Editor.ControlCenter
{
    public sealed partial class SwarmControlCenterWindow
    {
        private const string FullVersionUrl = "https://assetstore.unity.com/packages/slug/414734";

        private void BuildFullVersion()
        {
            var page = Element(_content, "swarm-full-page");
            var hero = Element(page, "swarm-full-hero");
            Text(hero, "BOIDS VFX  /  FULL VERSION", "swarm-full-eyebrow");
            Text(hero, "Bring your swarms into the action.", "swarm-full-title");
            Text(hero, "Guide a flock along a route, make it respond to its surroundings, " +
                       "or connect its movement to events in your scene.",
                "swarm-full-description");

            var included = Element(page, "swarm-full-included");
            Text(included, "Your ambient fish workflow, included in Lite",
                "swarm-full-included-title");
            Text(included, "GPU flocking, animated fish, your own meshes and textures, " +
                           "a primitive habitat, obstacle avoidance and movement presets.",
                "swarm-full-description");

            Text(page, "More ways to move, interact and create", "swarm-full-section-title");
            var grid = Element(page, "swarm-full-grid");
            FullFeature(grid, "01", "Spline Navigation", "Give the swarm a route",
                "Guide boids along open paths or continuous loops, with adjustable corridor and steering settings.");
            FullFeature(grid, "02", "Composite Habitats & Follow", "Build a moving world",
                "Combine primitive volumes into a larger habitat, or make the habitat follow a scene target.");
            FullFeature(grid, "03", "Attract, Repel & Flow", "Shape the movement",
                "Draw interested boids towards a zone, push them away, or steer them through a local flow.");
            FullFeature(grid, "04", "Triggers & Events", "Connect the swarm to your scene",
                "React when a chosen portion of the living swarm visits an area or gathers inside it.");
            FullFeature(grid, "05", "Spawn Sources & Batches", "Control the entrance",
                "Choose a separate spawn location and release the population all at once or in fixed or random batches.");
            FullFeature(grid, "06", "Lifetime & Death Zones", "Give the sequence an ending",
                "Set boid lifetimes, remove boids in selected zones and respond when the whole population has died.");
            FullFeature(grid, "07", "Birds & Other Visuals", "Go beyond fish",
                "Use procedural wing animation for suitable bird and insect meshes, non-deforming meshes or textured quads.");
            FullFeature(grid, "08", "Secondary VFX", "Add another layer",
                "Emit additional particles while boids are alive or create a burst when they die.");
            FullFeature(grid, "09", "Material Colors to Texture", "Prepare multi-material models",
                "Bake solid material colors into a texture and a single-submesh mesh copy using existing UVs.");

            var footer = Element(page, "swarm-full-footer");
            Text(footer, "Explore Boids VFX Full", "swarm-full-section-title");
            Text(footer,
                "See the full feature set, media and requirements on the Unity Asset Store.",
                "swarm-full-description");
            var store = new Button(() => Application.OpenURL(FullVersionUrl))
            {
                text = "View Full Version on Asset Store  →",
                tooltip = "Open the Boids VFX Full product page in your browser."
            };
            store.AddToClassList("swarm-ui-action-button");
            store.AddToClassList("swarm-ui-action-button--primary");
            store.AddToClassList("swarm-full-store-button");
            footer.Add(store);
        }

        private static void FullFeature(VisualElement parent, string number, string title,
            string subtitle, string description)
        {
            var card = Element(parent, "swarm-full-card");
            Text(card, number + "  /  FULL", "swarm-full-eyebrow");
            Text(card, title, "swarm-full-card-title");
            Text(card, subtitle, "swarm-full-card-subtitle");
            Text(card, description, "swarm-full-description");
        }
    }
}
#endif
