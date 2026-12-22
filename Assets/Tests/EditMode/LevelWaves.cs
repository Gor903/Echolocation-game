using System;
using System.Collections.Generic;
using EchoLocation.Core;

namespace EchoLocation.Tests
{
    // How hard a level is, in numbers, on a grid of floor cells: the fewest
    // waves that show the whole way (to keys and plates, then the exit) when
    // every wave is sent from floor an earlier one showed, and how long the
    // run from a timed plate to its door takes.
    public sealed class LevelWaves
    {
        private const float LifeDistance = 7.5f;
        private const float Clearance = 0.2f;

        public readonly LevelData Level;
        public readonly List<Vec2> Cells = new List<Vec2>();
        public readonly List<int[]> Next = new List<int[]>();   // 8 neighbours each

        // Keys, then plates, then the exit. A set of taken ones is a bit mask.
        public readonly List<Vec2> Targets = new List<Vec2>();
        public int Exit => Targets.Count - 1;

        public sealed class Sight
        {
            public bool[] Cells;
            public int Targets;     // bit mask
        }

        private readonly float _step;
        private readonly Dictionary<int, RoomSegments> _segments = new Dictionary<int, RoomSegments>();
        private readonly Dictionary<int, bool[]> _shut = new Dictionary<int, bool[]>();
        private readonly Dictionary<(int, int), Sight> _sights = new Dictionary<(int, int), Sight>();

        public LevelWaves(LevelData level, float step = 0.3f)
        {
            Level = level;
            _step = step;
            foreach (var k in level.Keys) Targets.Add(k.Position);
            foreach (var p in level.Plates) Targets.Add(p.Center);
            Targets.Add(level.Exit.Center);

            var room = new Polygon(level.Room);
            var solids = level.Objects.ConvertAll(o => new Polygon(o.Points));
            var index = new Dictionary<(int, int), int> { [(0, 0)] = 0 };
            var at = new List<(int x, int y)> { (0, 0) };
            Cells.Add(level.Spawn);
            for (int i = 0; i < at.Count; i++)
            {
                for (int d = 0; d < 4; d++)
                {
                    var k = (at[i].x + (d == 0 ? 1 : d == 1 ? -1 : 0), at[i].y + (d == 2 ? 1 : d == 3 ? -1 : 0));
                    if (index.ContainsKey(k)) continue;
                    var p = new Vec2(level.Spawn.X + k.Item1 * step, level.Spawn.Y + k.Item2 * step);
                    if (!room.Contains(p) || LevelCheck.ClearanceAt(level, p) < Clearance || solids.Exists(s => s.Contains(p))) continue;
                    index[k] = Cells.Count;
                    at.Add(k);
                    Cells.Add(p);
                }
            }
            foreach (var (x, y) in at)
            {
                var near = new List<int>();
                for (int dx = -1; dx <= 1; dx++)
                    for (int dy = -1; dy <= 1; dy++)
                        if ((dx != 0 || dy != 0) && index.TryGetValue((x + dx, y + dy), out int j)) near.Add(j);
                Next.Add(near.ToArray());
            }
        }

        // Is door d open once the targets in "taken" are taken? A timed plate
        // counts as holding its door (TimedRun checks there is time).
        private bool Open(int d, int taken)
        {
            var door = Level.Doors[d];
            if (door.Timed) return true;
            int t = door.Key != null ? Level.Keys.FindIndex(k => k.Id == door.Key)
                : Level.Keys.Count + Level.Plates.FindIndex(p => p.Id == door.Plate);
            return (taken & (1 << t)) != 0;
        }

        private int DoorsOpen(int taken)
        {
            int open = 0;
            for (int d = 0; d < Level.Doors.Count; d++) if (Open(d, taken)) open |= 1 << d;
            return open;
        }

        // Cells a shut door stands on (or too close to it).
        public bool[] Shut(int taken)
        {
            int open = DoorsOpen(taken);
            if (_shut.TryGetValue(open, out var shut)) return shut;
            shut = new bool[Cells.Count];
            for (int d = 0; d < Level.Doors.Count; d++)
            {
                if ((open & (1 << d)) != 0) continue;
                var poly = new Polygon(Level.Doors[d].Points);
                for (int i = 0; i < shut.Length; i++)
                    shut[i] |= poly.Contains(Cells[i]) || LevelCheck.DistanceToLoop(Level.Doors[d].Points, Cells[i]) < Clearance;
            }
            return _shut[open] = shut;
        }

        // What a wave sent from a cell shows.
        public Sight See(int cell, int taken)
        {
            int open = DoorsOpen(taken);
            if (_sights.TryGetValue((open, cell), out var sight)) return sight;
            if (!_segments.TryGetValue(open, out var segments))
            {
                var sources = new List<SegmentSource> { new SegmentSource(Level.Room, true, Level.RoomReflectivity, 0) };
                foreach (var o in Level.Objects) sources.Add(new SegmentSource(o.Points, false, null, (int)o.Kind));
                for (int d = 0; d < Level.Doors.Count; d++)
                    if ((open & (1 << d)) == 0) sources.Add(new SegmentSource(Level.Doors[d].Points, false, null, (int)LevelObjectKind.Door));
                _segments[open] = segments = RoomSegments.From(sources);
            }
            var from = Cells[cell];
            var seen = Visibility.Compute(from, segments, LifeDistance, new List<VisibleInterval>());
            bool Sees(Vec2 p) => Vec2.Distance(from, p) <= LifeDistance && Visibility.IsVisible(seen, p);
            sight = new Sight { Cells = new bool[Cells.Count] };
            var shut = Shut(taken);
            for (int i = 0; i < Cells.Count; i++) sight.Cells[i] = i == cell || (!shut[i] && Sees(Cells[i]));
            for (int t = 0; t < Targets.Count; t++) if (Sees(Targets[t])) sight.Targets |= 1 << t;
            return _sights[(open, cell)] = sight;
        }

        public int CellNear(Vec2 p)
        {
            int best = 0;
            for (int i = 1; i < Cells.Count; i++) if (Vec2.Distance(Cells[i], p) < Vec2.Distance(Cells[best], p)) best = i;
            return best;
        }

        // The fewest waves over every order of taking keys and plates; -1 if
        // the exit is never seen.
        public int Fewest()
        {
            var known = new bool[Cells.Count];
            known[0] = true;
            int best = int.MaxValue;
            Search(0, 0, known, 0, ref best);
            return best == int.MaxValue ? -1 : best;
        }

        private void Search(int taken, int waves, bool[] known, int seenTargets, ref int best)
        {
            for (int t = Exit; t >= 0; t--)
            {
                if ((taken & (1 << t)) != 0) continue;
                var nowKnown = (bool[])known.Clone();
                int nowSeen = seenTargets;
                int cost = WavesToSee(t, taken, nowKnown, ref nowSeen, best - waves - 1);
                if (cost < 0) continue;
                if (t == Exit) best = Math.Min(best, waves + cost);
                else
                {
                    nowKnown[CellNear(Targets[t])] = true;
                    Search(taken | (1 << t), waves + cost, nowKnown, nowSeen, ref best);
                }
            }
        }

        // Breadth first from all known floor. Adds what the waves on the way
        // showed to "known"; -1 if it takes more than "limit" waves.
        private int WavesToSee(int target, int taken, bool[] known, ref int seenTargets, int limit)
        {
            if ((seenTargets & (1 << target)) != 0) return limit >= 0 ? 0 : -1;
            var parent = new int[Cells.Count];
            var visited = new bool[Cells.Count];
            var from = new List<int>();
            for (int i = 0; i < known.Length; i++)
            {
                if (!known[i]) continue;
                visited[i] = true;
                parent[i] = -1;
                from.Add(i);
            }
            for (int waves = 1; waves <= limit && from.Count > 0; waves++)
            {
                var next = new List<int>();
                foreach (int i in from)
                {
                    var sight = See(i, taken);
                    if ((sight.Targets & (1 << target)) != 0)
                    {
                        for (int k = i; k >= 0; k = parent[k])
                        {
                            var shown = See(k, taken);
                            seenTargets |= shown.Targets;
                            for (int c = 0; c < known.Length; c++) known[c] |= shown.Cells[c];
                        }
                        return waves;
                    }
                    for (int c = 0; c < visited.Length; c++)
                    {
                        if (visited[c] || !sight.Cells[c]) continue;
                        visited[c] = true;
                        parent[c] = i;
                        next.Add(c);
                    }
                }
                from = next;
            }
            return -1;
        }

        // Metres to walk from "start" over open floor, for every cell.
        public float[] Walk(int start, bool[] blocked)
        {
            var dist = new float[Cells.Count];
            for (int i = 0; i < dist.Length; i++) dist[i] = float.PositiveInfinity;
            dist[start] = 0f;
            var queue = new Queue<int>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                int i = queue.Dequeue();
                foreach (int j in Next[i])
                {
                    float d = dist[i] + Vec2.Distance(Cells[i], Cells[j]);
                    if (blocked[j] || d >= dist[j] - 1e-4f) continue;
                    dist[j] = d;
                    queue.Enqueue(j);
                }
            }
            return dist;
        }

        // Metres from a plate to the nearer side of a shut door.
        public float RunToDoor(LevelPlate plate, LevelDoor door)
        {
            // Every other door open: only the way to this one counts.
            int all = (1 << Targets.Count) - 1;
            var blocked = (bool[])Shut(all).Clone();
            var dist = Walk(CellNear(plate.Center), blocked);
            float best = float.PositiveInfinity;
            for (int i = 0; i < Cells.Count; i++)
                if (LevelCheck.DistanceToLoop(door.Points, Cells[i]) < 0.5f) best = Math.Min(best, dist[i]);
            return best;
        }
    }
}
