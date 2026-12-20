using System;
using System.Collections.Generic;

namespace EchoLocation.Core
{
    // Round and regular shapes for world files (Gor, 20 Dec: "not only
    // square levels: triangles, circles, manygones").
    //
    // A circle is traced as a polygon fine enough that it never looks
    // faceted: no point of a straight wall piece is further than
    // RoundTolerance from the true circle - about half a pixel at the game's
    // zoom. So a round room or pillar reveals as a perfect circle, as Gor's
    // rule for round things asks (17 Dec), not as the old 16-sided pillar.
    public static class Shapes
    {
        // Largest gap between a wall piece and the true circle, in metres.
        public const float RoundTolerance = 0.005f;
        public const int MinCircleSides = 16;
        public const int MaxCircleSides = 160;

        // How many straight pieces a full circle of this radius needs.
        public static int CircleSides(float radius)
        {
            if (radius <= RoundTolerance) return MinCircleSides;
            double step = 2.0 * Math.Acos(1.0 - RoundTolerance / radius);
            int sides = (int)Math.Ceiling(2.0 * Math.PI / step);
            return Math.Max(MinCircleSides, Math.Min(MaxCircleSides, sides));
        }

        // A whole circle, counter-clockwise, starting at angle 0 (+x).
        public static Vec2[] Circle(Vec2 centre, float radius) =>
            Regular(centre, radius, CircleSides(radius), 0f);

        // A regular polygon (3 = triangle, 6 = hexagon...), counter-
        // clockwise. Its first corner points at turnDegrees from +x; 90 puts
        // a triangle's tip at the top.
        public static Vec2[] Regular(Vec2 centre, float radius, int sides, float turnDegrees)
        {
            var points = new Vec2[sides];
            double turn = turnDegrees * Math.PI / 180.0;
            for (int i = 0; i < sides; i++)
            {
                double a = turn + 2.0 * Math.PI * i / sides;
                points[i] = centre + new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * radius;
            }
            return points;
        }

        // Points along an arc from fromDegrees to toDegrees (counter-
        // clockwise when to > from, clockwise when to < from), both ends
        // included, spaced like Circle so it is just as smooth.
        public static Vec2[] Arc(Vec2 centre, float radius, float fromDegrees, float toDegrees)
        {
            double sweep = toDegrees - fromDegrees;
            int pieces = Math.Max(1, (int)Math.Ceiling(CircleSides(radius) * Math.Abs(sweep) / 360.0));
            var points = new Vec2[pieces + 1];
            for (int i = 0; i <= pieces; i++)
            {
                double a = (fromDegrees + sweep * i / pieces) * Math.PI / 180.0;
                points[i] = centre + new Vec2((float)Math.Cos(a), (float)Math.Sin(a)) * radius;
            }
            return points;
        }

        // A curved wall: the band between radius - width/2 and radius +
        // width/2 along an arc, as one closed outline (counter-clockwise).
        public static Vec2[] ArcBand(Vec2 centre, float radius, float width, float fromDegrees, float toDegrees)
        {
            if (toDegrees < fromDegrees)
            {
                float t = fromDegrees;
                fromDegrees = toDegrees;
                toDegrees = t;
            }
            var outer = Arc(centre, radius + width * 0.5f, fromDegrees, toDegrees);
            var inner = Arc(centre, radius - width * 0.5f, fromDegrees, toDegrees);
            var points = new Vec2[outer.Length + inner.Length];
            for (int i = 0; i < outer.Length; i++) points[i] = outer[i];
            for (int i = 0; i < inner.Length; i++) points[outer.Length + i] = inner[inner.Length - 1 - i];
            return points;
        }
    }
}
