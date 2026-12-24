using System;
using System.Collections.Generic;

namespace EchoLocation.Core
{
    // Something solid that moves on its own (Gor, 22 Dec): a sliding wall,
    // a moving red block, or a hunter. Its outline is kept relative to its
    // centre; Stops are the centres it travels between.
    public abstract class LevelBody
    {
        public Vec2[] Shape; // counter-clockwise, relative to the centre
        public Vec2[] Stops; // Stops[0] is where it starts
        public float Speed;
        public float Wait;   // seconds it rests at each stop
        public bool Loop;    // true: last stop leads back to the first; false: back the way it came

        // Distance from the centre to the farthest corner.
        public float Radius
        {
            get
            {
                float best = 0f;
                foreach (var p in Shape) best = Math.Max(best, p.Length);
                return best;
            }
        }

        public Vec2[] ShapeAt(Vec2 centre)
        {
            var points = new Vec2[Shape.Length];
            for (int i = 0; i < points.Length; i++) points[i] = Shape[i] + centre;
            return points;
        }

        // From p to the body's nearest edge.
        public float DistanceTo(Vec2 centre, Vec2 p)
        {
            var local = p - centre;
            float best = float.MaxValue;
            for (int i = 0; i < Shape.Length; i++)
                best = Math.Min(best, LevelCheck.DistanceToSegment(local, Shape[i], Shape[(i + 1) % Shape.Length]));
            return best;
        }

        // Is a circle at p closer than radius to the body, or inside it?
        public bool Touches(Vec2 centre, Vec2 p, float radius)
        {
            var local = p - centre;
            bool inside = true; // of a convex, counter-clockwise outline
            for (int i = 0; i < Shape.Length; i++)
            {
                var a = Shape[i];
                var b = Shape[(i + 1) % Shape.Length];
                if (LevelCheck.DistanceToSegment(local, a, b) < radius) return true;
                if (Vec2.Cross(b - a, local - a) < 0f) inside = false;
            }
            return inside;
        }
    }

    // A wall or block that slides between its stops. It pushes the player
    // along; if the player is pinned it waits a moment, then turns back.
    // Reflectivity 0 = red (deadly when the level says redKills).
    public sealed class LevelMover : LevelBody
    {
        public LevelObjectKind Kind;
        public float? Reflectivity;
    }

    public enum HunterKind
    {
        Patrol, // walks its stops, footsteps on a beat
        Noise,  // waits, then heads to wherever the player last sent a wave
        Predictor, // like Noise, but heads to where the player's last two waves lead
        Sleeper, // sleeps until enough waves were sent close to it, then runs after the player
    }

    // Always deadly to touch, whatever redKills says.
    public sealed class LevelHunter : LevelBody
    {
        public HunterKind Kind;
        // Patrol: seconds between footsteps.
        public float Every;
        // Predictor: metres past the last wave it goes, to cut the player off.
        public float Lead;
        // Sleeper: how close (metres) a wave must be sent for it to hear, and
        // how many such waves wake it.
        public float Hears;
        public int Wakes;
    }

    // Where a body is on its way between its stops. A struct, so a step can
    // be tried on a copy and thrown away when the player is in the way.
    public struct PathWalker
    {
        private readonly Vec2[] _stops;
        private readonly float _speed, _wait;
        private readonly bool _loop;
        private int _previous, _target, _direction;
        private float _waitLeft;

        public Vec2 Position { get; private set; }
        // Stops reached so far.
        public int Arrivals { get; private set; }

        public PathWalker(LevelBody body)
        {
            _stops = body.Stops;
            _speed = body.Speed;
            _wait = body.Wait;
            _loop = body.Loop;
            _previous = 0;
            _target = _stops.Length > 1 ? 1 : 0;
            _direction = 1;
            _waitLeft = 0f;
            Position = _stops[0];
            Arrivals = 0;
        }

        public void Advance(float dt)
        {
            if (_stops.Length < 2) return;
            while (dt > 0f)
            {
                if (_waitLeft > 0f)
                {
                    float rest = Math.Min(_waitLeft, dt);
                    _waitLeft -= rest;
                    dt -= rest;
                    continue;
                }
                var way = _stops[_target] - Position;
                float need = way.Length / _speed;
                if (need > dt)
                {
                    Position = Position + way * (dt / need);
                    return;
                }
                Position = _stops[_target];
                dt -= need;
                Arrivals++;
                _waitLeft = _wait;
                _previous = _target;
                if (_loop)
                {
                    _target = (_target + _direction + _stops.Length) % _stops.Length;
                }
                else
                {
                    if (_target + _direction < 0 || _target + _direction >= _stops.Length) _direction = -_direction;
                    _target += _direction;
                }
            }
        }

        // Turn round and head back to the stop it came from.
        public void Reverse()
        {
            int t = _previous;
            _previous = _target;
            _target = t;
            _direction = -_direction;
        }
    }

    // Finds a listening hunter's way round walls, objects and shut doors, on a
    // grid of positions its body fits in. Built once per hunter; a search
    // (one per wave heard) reuses the same arrays.
    public sealed class NavGrid
    {
        private const float Step = 0.15f;
        private const float Margin = 0.03f;

        private readonly int _nx, _ny;
        private readonly float _minX, _minY;
        private readonly bool[] _open;           // clear of walls and objects
        private readonly List<int>[] _doorCells; // cells each door blocks while shut
        private readonly bool[] _now;            // _open minus the shut doors
        private readonly float[] _cost;
        private readonly int[] _from;
        private readonly bool[] _queued;
        private readonly Queue<int> _queue = new Queue<int>();

        public NavGrid(LevelData level, float radius)
        {
            float maxX = float.MinValue, maxY = float.MinValue;
            _minX = _minY = float.MaxValue;
            foreach (var p in level.Room)
            {
                _minX = Math.Min(_minX, p.X); _minY = Math.Min(_minY, p.Y);
                maxX = Math.Max(maxX, p.X); maxY = Math.Max(maxY, p.Y);
            }
            _nx = (int)Math.Ceiling((maxX - _minX) / Step) + 1;
            _ny = (int)Math.Ceiling((maxY - _minY) / Step) + 1;
            int n = _nx * _ny;
            _open = new bool[n];
            _now = new bool[n];
            _cost = new float[n];
            _from = new int[n];
            _queued = new bool[n];
            _doorCells = new List<int>[level.Doors.Count];
            for (int d = 0; d < _doorCells.Length; d++) _doorCells[d] = new List<int>();

            float clearance = radius + Margin;
            var room = new Polygon(level.Room);
            var solids = new List<Polygon>();
            foreach (var o in level.Objects) solids.Add(new Polygon(o.Points));
            var doors = new List<Polygon>();
            foreach (var d in level.Doors) doors.Add(new Polygon(d.Points));
            for (int i = 0; i < n; i++)
            {
                var c = Centre(i);
                _open[i] = room.Contains(c) && LevelCheck.ClearanceAt(level, c) >= clearance
                    && !solids.Exists(s => s.Contains(c));
                if (!_open[i]) continue;
                for (int d = 0; d < doors.Count; d++)
                    if (doors[d].Contains(c) || LevelCheck.DistanceToLoop(level.Doors[d].Points, c) < clearance)
                        _doorCells[d].Add(i);
            }
        }

        private Vec2 Centre(int i) => new Vec2(_minX + (i % _nx) * Step, _minY + (i / _nx) * Step);

        // Fills path with the points to walk through, ending as close to
        // `to` as the body can get (behind a shut door: at the door).
        public void FindPath(Vec2 from, Vec2 to, Func<int, bool> doorOpen, List<Vec2> path)
        {
            path.Clear();
            Array.Copy(_open, _now, _open.Length);
            for (int d = 0; d < _doorCells.Length; d++)
                if (!doorOpen(d))
                    foreach (int i in _doorCells[d]) _now[i] = false;

            int start = Nearest(from, reachedOnly: false);
            if (start < 0) return;
            for (int i = 0; i < _cost.Length; i++)
            {
                _cost[i] = float.PositiveInfinity;
                _queued[i] = false;
            }
            _cost[start] = 0f;
            _from[start] = -1;
            _queue.Clear();
            _queue.Enqueue(start);
            while (_queue.Count > 0)
            {
                int i = _queue.Dequeue();
                _queued[i] = false;
                int x = i % _nx, y = i / _nx;
                for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0 || !IsOpen(x + dx, y + dy)) continue;
                    // No cutting across a corner.
                    if (dx != 0 && dy != 0 && (!IsOpen(x + dx, y) || !IsOpen(x, y + dy))) continue;
                    int j = (y + dy) * _nx + x + dx;
                    float cost = _cost[i] + (dx != 0 && dy != 0 ? 1.41421356f : 1f);
                    if (cost >= _cost[j] - 1e-4f) continue;
                    _cost[j] = cost;
                    _from[j] = i;
                    if (_queued[j]) continue;
                    _queued[j] = true;
                    _queue.Enqueue(j);
                }
            }

            for (int i = Nearest(to, reachedOnly: true); i >= 0; i = _from[i]) path.Add(Centre(i));
            path.Reverse();
            Straighten(path);
        }

        private bool IsOpen(int x, int y) => x >= 0 && y >= 0 && x < _nx && y < _ny && _now[y * _nx + x];

        private int Nearest(Vec2 p, bool reachedOnly)
        {
            int best = -1;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < _now.Length; i++)
            {
                if (!_now[i] || reachedOnly && float.IsPositiveInfinity(_cost[i])) continue;
                float d = (Centre(i) - p).SqrLength;
                if (d >= bestDistance) continue;
                bestDistance = d;
                best = i;
            }
            return best;
        }

        // Drops every point that can be skipped by walking straight on.
        private void Straighten(List<Vec2> path)
        {
            for (int i = 0; i + 2 < path.Count; i++)
            {
                int far = path.Count - 1;
                while (far > i + 1 && !ClearLine(path[i], path[far])) far--;
                path.RemoveRange(i + 1, far - i - 1);
            }
        }

        private bool ClearLine(Vec2 a, Vec2 b)
        {
            int samples = Math.Max(1, (int)Math.Ceiling(Vec2.Distance(a, b) / (Step * 0.25f)));
            for (int k = 0; k <= samples; k++)
            {
                var p = Vec2.Lerp(a, b, k / (float)samples);
                if (!IsOpen((int)Math.Round((p.X - _minX) / Step), (int)Math.Round((p.Y - _minY) / Step))) return false;
            }
            return true;
        }
    }

    // Walks a hunter's body along the way NavGrid finds, never through a wall.
    public sealed class BodyWalk
    {
        // Stuck this long (a door shut in its face): give up and wait.
        private const float GiveUpSeconds = 1f;

        private readonly NavGrid _nav;
        private readonly float _radius;
        private readonly List<Vec2> _path = new List<Vec2>();
        private int _next;
        private float _stuck;

        public Vec2 Position { get; private set; }
        public bool Moving => _next < _path.Count;

        public BodyWalk(LevelHunter hunter, LevelData level)
        {
            _radius = hunter.Radius;
            _nav = new NavGrid(level, _radius);
            Position = hunter.Stops[0];
        }

        public void GoTo(Vec2 target, Func<int, bool> doorOpen)
        {
            _nav.FindPath(Position, target, doorOpen, _path);
            _next = 0;
            _stuck = 0f;
        }

        // ownFirst/ownCount: the body's own edges in segments, which must
        // not stop it.
        public void Advance(float dt, float speed, IReadOnlyList<Segment> segments, int ownFirst, int ownCount)
        {
            float left = speed * dt;
            while (left > 1e-5f && Moving)
            {
                var way = _path[_next] - Position;
                float d = way.Length;
                if (d < 1e-3f)
                {
                    _next++;
                    continue;
                }
                float step = Math.Min(d, left);
                var before = Position;
                Position = PlayerMotion.Move(Position, way * (step / d), segments, _radius, out _, ownFirst, ownCount);
                left -= step;
                if (Vec2.Distance(before, Position) > step * 0.25f)
                {
                    _stuck = 0f;
                    continue;
                }
                _stuck += dt;
                if (_stuck >= GiveUpSeconds) _path.Clear();
                return;
            }
        }
    }

    // The mind of a hunter that listens: it stands still until a wave sent by
    // the player reaches it, walks to where that wave was sent from, and waits
    // there. A newer wave always wins, so it can be lured away.
    // A predictor (Gor, 24 Dec, after Pac-Man's pink ghost) goes on from there,
    // the way the player's last two waves lead. It knows only the waves, so
    // walking in silence hides the way, and two waves can send it wrong.
    public sealed class NoiseChase
    {
        // Two waves closer together than this show no direction.
        public const float SameSpot = 0.3f;

        private readonly LevelHunter _hunter;
        private readonly BodyWalk _walk;
        private readonly float _playerRadius;
        // Step: from the wave sent before this one (zero for the first).
        private readonly List<(float inSeconds, Vec2 where, Vec2 step)> _coming = new List<(float, Vec2, Vec2)>();
        private Vec2? _lastSent;

        public Vec2 Position => _walk.Position;
        public bool Moving => _walk.Moving;
        // Waves heard so far.
        public int Heard { get; private set; }
        // Where the last wave heard sent it.
        public Vec2 Target { get; private set; }

        public NoiseChase(LevelHunter hunter, LevelData level, float playerRadius = 0.15f)
        {
            _playerRadius = playerRadius;
            _hunter = hunter;
            _walk = new BodyWalk(hunter, level);
            Target = Position;
        }

        // A wave was sent at `where`; it takes a moment to get here.
        public void Hear(Vec2 where, float waveSpeed)
        {
            var step = _lastSent is Vec2 last ? where - last : Vec2.Zero;
            _lastSent = where;
            _coming.Add((Vec2.Distance(where, Position) / Math.Max(0.01f, waveSpeed), where, step));
        }

        // A decoy bell rang at `where`: it goes there, and a predictor forgets
        // the way it thought the player was going (Gor, 24 Dec).
        public void HearBell(Vec2 where, float waveSpeed)
        {
            _lastSent = null;
            _coming.Add((Vec2.Distance(where, Position) / Math.Max(0.01f, waveSpeed), where, Vec2.Zero));
        }

        // A predictor's guess: where the player would be after walking Lead
        // metres on the same way. Moved like the player, so it slides along
        // walls and never lands behind one.
        private Vec2 Aim(Vec2 where, Vec2 step, IReadOnlyList<Segment> segments, int ownFirst, int ownCount)
        {
            float length = step.Length;
            if (_hunter.Kind != HunterKind.Predictor || length < SameSpot) return where;
            return PlayerMotion.Move(where, step * (_hunter.Lead / length), segments, _playerRadius, out _, ownFirst, ownCount);
        }

        // ownFirst/ownCount: the hunter's own edges in segments, which must
        // not stop it.
        public void Advance(float dt, IReadOnlyList<Segment> segments, int ownFirst, int ownCount, Func<int, bool> doorOpen)
        {
            for (int i = 0; i < _coming.Count; i++)
            {
                var wave = _coming[i];
                wave.inSeconds -= dt;
                _coming[i] = wave;
                if (wave.inSeconds > 0f) continue;
                _coming.RemoveAt(i--);
                Heard++;
                Target = Aim(wave.where, wave.step, segments, ownFirst, ownCount);
                _walk.GoTo(Target, doorOpen);
            }
            _walk.Advance(dt, _hunter.Speed, segments, ownFirst, ownCount);
        }
    }
}
