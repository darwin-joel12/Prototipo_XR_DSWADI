// -----------------------------------------------------------------------------
// SwarmCategoryIcon.cs
//
// Copyright (c) [2026] Skulmovski Studio. All rights reserved.
// [Skulmovski Studio / https://skulmovski.studio/]
//
// Redistribution or resale outside of its original distribution channel is
// not permitted without written permission from Skulmovski Studio.
// -----------------------------------------------------------------------------

#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UIElements;

namespace SkulmovskiStudio.VFX_Boids.Swarm_Lite.Editor.ControlCenter
{
    internal sealed class SwarmCategoryIcon : VisualElement
    {
        private readonly int _category;

        internal SwarmCategoryIcon(int category)
        {
            _category = category;

            AddToClassList("swarm-category-icon");
            AddToClassList("swarm-category-icon--" + category);
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;

            RegisterCallback<CustomStyleResolvedEvent>(_ => MarkDirtyRepaint());
        }

        private void Draw(MeshGenerationContext context)
        {
            var pen = context.painter2D;

            pen.strokeColor = resolvedStyle.color;
            pen.lineWidth = 1.4f;

            var scale = Mathf.Min(contentRect.width, contentRect.height) / 20f;

            switch (_category)
            {
                case 0:
                    DrawOverviewIcon(pen, scale);
                    break;
                case 1:
                    DrawSetupIcon(pen, scale);
                    break;
                case 2:
                    DrawBehaviourIcon(pen, scale);
                    break;
                case 3:
                    DrawSpaceIcon(pen, scale);
                    break;
                case 4:
                    DrawEnvironmentIcon(pen, scale);
                    break;
                case 5:
                    DrawPopulationIcon(pen, scale);
                    break;
                case 6:
                    DrawVisualsIcon(pen, scale);
                    break;
                case 7:
                    DrawFullVersionIcon(pen, scale);
                    break;
            }
        }

        private static void DrawFullVersionIcon(Painter2D pen, float scale)
        {
            Line(pen, scale, new Vector2(10, 2), new Vector2(12, 8),
                new Vector2(18, 10), new Vector2(12, 12), new Vector2(10, 18),
                new Vector2(8, 12), new Vector2(2, 10), new Vector2(8, 8), new Vector2(10, 2));
        }

        private static void Circle(Painter2D pen, float scale, float x, float y, float radius)
        {
            pen.BeginPath();
            pen.MoveTo(new Vector2(x + radius, y) * scale);

            for (var i = 1; i <= 24; i++)
            {
                var angle = i * Mathf.PI / 12f;

                pen.LineTo(new Vector2(x + Mathf.Cos(angle) * radius, y + Mathf.Sin(angle) * radius) * scale);
            }

            pen.Stroke();
        }

        private static void Box(Painter2D pen, float scale, float x, float y, float width, float height) =>
            Line(
                pen,
                scale,
                new Vector2(x, y),
                new Vector2(x + width, y),
                new Vector2(x + width, y + height),
                new Vector2(x, y + height),
                new Vector2(x, y)
            );

        private static void Segment(Painter2D pen, float scale, float x1, float y1, float x2, float y2) =>
            Line(pen, scale, new Vector2(x1, y1), new Vector2(x2, y2));

        private static void Line(Painter2D pen, float scale, params Vector2[] points)
        {
            pen.BeginPath();
            pen.MoveTo(points[0] * scale);

            for (var i = 1; i < points.Length; i++)
                pen.LineTo(points[i] * scale);

            pen.Stroke();
        }

        private static void DrawOverviewIcon(Painter2D pen, float scale)
        {
            Box(pen, scale, 3, 3, 5, 5);
            Box(pen, scale, 12, 3, 5, 5);
            Box(pen, scale, 3, 12, 5, 5);
            Box(pen, scale, 12, 12, 5, 5);
        }

        private static void DrawSetupIcon(Painter2D pen, float scale)
        {
            Segment(pen, scale, 3, 5, 17, 5);
            Segment(pen, scale, 3, 10, 17, 10);
            Segment(pen, scale, 3, 15, 17, 15);
            Segment(pen, scale, 7, 3, 7, 7);
            Segment(pen, scale, 13, 8, 13, 12);
            Segment(pen, scale, 9, 13, 9, 17);
        }

        private static void DrawBehaviourIcon(Painter2D pen, float scale)
        {
            Line(pen, scale, new Vector2(2, 7), new Vector2(6, 4), new Vector2(10, 7));
            Line(pen, scale, new Vector2(10, 12), new Vector2(14, 9), new Vector2(18, 12));
            Line(pen, scale, new Vector2(3, 17), new Vector2(7, 14), new Vector2(11, 17));
        }

        private static void DrawSpaceIcon(Painter2D pen, float scale)
        {
            Line(pen, scale, new Vector2(10, 2), new Vector2(17, 6), new Vector2(17, 14), new Vector2(10, 18),
                new Vector2(3, 14), new Vector2(3, 6), new Vector2(10, 2));
            Line(pen, scale, new Vector2(3, 6), new Vector2(10, 10), new Vector2(17, 6));
            Segment(pen, scale, 10, 10, 10, 18);
        }

        private static void DrawEnvironmentIcon(Painter2D pen, float scale)
        {
            Line(pen, scale, new Vector2(2, 17), new Vector2(8, 8), new Vector2(14, 17), new Vector2(2, 17));
            Line(pen, scale, new Vector2(3, 6), new Vector2(7, 3), new Vector2(13, 3), new Vector2(17, 7),
                new Vector2(17, 12));
            Line(pen, scale, new Vector2(14, 9), new Vector2(17, 12), new Vector2(19, 9));
        }

        private static void DrawPopulationIcon(Painter2D pen, float scale)
        {
            Circle(pen, scale, 10, 6, 2.5f);
            Circle(pen, scale, 4, 9, 1.8f);
            Circle(pen, scale, 16, 9, 1.8f);
            Line(pen, scale, new Vector2(6, 18), new Vector2(6, 14), new Vector2(8, 12), new Vector2(12, 12),
                new Vector2(14, 14), new Vector2(14, 18));
            Line(pen, scale, new Vector2(2, 17), new Vector2(2, 14), new Vector2(4, 13));
            Line(pen, scale, new Vector2(18, 17), new Vector2(18, 14), new Vector2(16, 13));
        }


        private static void DrawVisualsIcon(Painter2D pen, float scale)
        {
            Line(
                pen,
                scale,
                new Vector2(2, 10),
                new Vector2(5, 6),
                new Vector2(10, 4),
                new Vector2(15, 6),
                new Vector2(18, 10),
                new Vector2(15, 14),
                new Vector2(10, 16),
                new Vector2(5, 14),
                new Vector2(2, 10)
            );
            Circle(pen, scale, 10, 10, 3);
        }
    }
}
#endif
