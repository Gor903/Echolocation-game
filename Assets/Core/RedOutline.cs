using System.Collections.Generic;

namespace EchoLocation.Core
{
    // The whole red wall or object that one red segment belongs to: every
    // red segment joined to it end to end. Shown when it kills the player.
    public static class RedOutline
    {
        private const float JoinDistance = 1e-3f;

        public static List<int> Of(IReadOnlyList<Segment> all, int segmentId)
        {
            var outline = new List<int> { segmentId };
            var seen = new HashSet<int> { segmentId };
            for (int next = 0; next < outline.Count; next++)
            {
                var from = all[outline[next]];
                foreach (var s in all)
                {
                    if (seen.Contains(s.Id) || RevealGate.PassesReflectivity(s.Reflectivity) || !Joined(from, s)) continue;
                    seen.Add(s.Id);
                    outline.Add(s.Id);
                }
            }
            return outline;
        }

        private static bool Joined(Segment a, Segment b) =>
            Vec2.Distance(a.B, b.A) <= JoinDistance || Vec2.Distance(a.A, b.B) <= JoinDistance;
    }
}
