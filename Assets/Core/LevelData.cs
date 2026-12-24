using System;
using System.Collections.Generic;
using System.Globalization;

namespace EchoLocation.Core
{
    // What a level object is. The number is also its material id
    // (EchoAudio's tables: 0 = wall, 1..5 = Box, Table, Pillar, Chair,
    // Shelf), which picks its reveal colour, echo pitch and default
    // reflectivity.
    public enum LevelObjectKind { Wall = 0, Box = 1, Table = 2, Pillar = 3, Chair = 4, Shelf = 5, Door = 6 }

    // One solid thing inside the room: furniture, or an inner wall.
    public sealed class LevelObject
    {
        public LevelObjectKind Kind;
        // World-space outline, counter-clockwise.
        public Vec2[] Points;
        // null = the kind's own default; 0 = silent (red, never echoes).
        public float? Reflectivity;
    }

    // A key on the floor. Walking over it picks it up; it opens every door
    // with the same Id.
    public sealed class LevelKey
    {
        public string Id;
        public Vec2 Position;
    }

    // A pressure plate: a square on the floor. Stepping on it opens every
    // door that names it. Seconds 0 = it stays open for good; otherwise the
    // doors close again that many seconds after the player steps off.
    public sealed class LevelPlate
    {
        public string Id;
        public Vec2 Center;
        public float Size;
        public float Seconds;

        public bool Contains(Vec2 p) =>
            Math.Abs(p.X - Center.X) <= Size * 0.5f && Math.Abs(p.Y - Center.Y) <= Size * 0.5f;
    }

    // A door: a solid block (like an object) that blocks the player and
    // the wave until it opens - by a key (Key), a plate (Plate), or on its
    // own on a beat (Every > 0: open for OpenSeconds out of every Every
    // seconds, starting Offset seconds into the level; a bell rings as it
    // opens).
    public sealed class LevelDoor
    {
        public Vec2[] Points; // counter-clockwise
        public string Key;
        public string Plate;
        public float Every;
        public float OpenSeconds;
        public float Offset;

        public bool Timed => Every > 0f;

        // Is a timed door open this many seconds into the level?
        public bool OpenAt(float levelTime) => Schedule.InWindow(levelTime, Every, Offset, OpenSeconds);
    }

    // What a sound source sounds like. Each has its own pitch and colour.
    // Step and Growl are the hunters', Scrape and Buzz the sliding walls'
    // and moving red blocks', Throb and Strike the dead zones', Snore the
    // sleepers'; a world file's sources can't use them.
    public enum SourceSound { Drip, Bell, Tick, Hum, Step, Growl, Scrape, Buzz, Throb, Strike, Snore }

    // A sound source: something in the room that makes a noise on a
    // schedule (every Every seconds, the first one Offset seconds into the
    // level). Each sound sends out a wave from where it is, so walls near
    // it light up as if the player had sent one there - for free.
    public sealed class LevelSource
    {
        public Vec2 Position;
        public SourceSound Sound;
        public float Every;
        public float Offset;

        // How many times it has sounded by levelTime (0 before Offset).
        public int CountAt(float levelTime) => Schedule.Count(levelTime, Every, Offset);
    }

    public static class Schedule
    {
        // Number of beats at Offset, Offset + Every, ... up to and including t.
        public static int Count(float t, float every, float offset)
        {
            if (every <= 0f || t < offset) return 0;
            return (int)Math.Floor((t - offset) / every) + 1;
        }

        // True during the first `length` seconds after each beat.
        public static bool InWindow(float t, float every, float offset, float length)
        {
            if (every <= 0f || t < offset) return false;
            float since = (t - offset) % every;
            return since < length;
        }
    }

    // The win point: an axis-aligned square the player walks onto.
    public sealed class LevelExit
    {
        public Vec2 Center;
        public float Size;

        public bool Contains(Vec2 p) =>
            Math.Abs(p.X - Center.X) <= Size * 0.5f && Math.Abs(p.Y - Center.Y) <= Size * 0.5f;
    }

    // One level, read from a world file (Assets/Resources/Levels/*.json,
    // format described in docs/LEVELS.md). Engine-free: RoomBuilder turns
    // it into colliders and segments.
    public sealed class LevelData
    {
        // 2 (20 Dec): round and many-sided shapes ("circle", "sides",
        // "arc") and boss wave limits ("waveLimit"). A file that uses them
        // must say "format": 2, so older games skip it ("Update the game").
        // 3 (22 Dec): things that move ("movers", "hunters").
        // 4 (24 Dec): the "predictor" hunter.
        // 5 (24 Dec): dead zones ("zones").
        // 6 (24 Dec): the "sleeper" hunter and decoy bells ("bells").
        public const int FormatVersion = 6;
        // The format the file declared (1 when it says nothing).
        public int Format = 1;

        public string Id;
        public string Name;
        public string Hint;
        // Room outline, counter-clockwise. RoomReflectivity[i] belongs to
        // the wall from Room[i] to Room[i + 1].
        public Vec2[] Room;
        public float[] RoomReflectivity;
        public List<LevelObject> Objects = new List<LevelObject>();
        public List<LevelKey> Keys = new List<LevelKey>();
        public List<LevelPlate> Plates = new List<LevelPlate>();
        public List<LevelDoor> Doors = new List<LevelDoor>();
        public List<LevelSource> Sources = new List<LevelSource>();
        public List<LevelMover> Movers = new List<LevelMover>();
        public List<LevelHunter> Hunters = new List<LevelHunter>();
        public List<LevelZone> Zones = new List<LevelZone>();
        public List<LevelBell> Bells = new List<LevelBell>();
        // Danger stage: touching a red (silent) wall or object kills.
        public bool RedKills;
        public Vec2 Spawn;
        public LevelExit Exit;
        // Waves allowed for 3 and for 2 stars; more than TwoStarWaves = 1 star.
        public int ThreeStarWaves;
        public int TwoStarWaves;
        // Boss levels: waves allowed in all (0 = no limit). See Boss.
        public int WaveLimit;
        public bool HasWaveLimit => WaveLimit > 0;

        public int StarsFor(int wavesUsed) => LevelScore.Stars(wavesUsed, ThreeStarWaves, TwoStarWaves);

        // Default footprint (width, height) of each kind when a file gives
        // only "at". Same sizes the random furniture used before levels.
        public static (float w, float h) DefaultSize(LevelObjectKind kind)
        {
            switch (kind)
            {
                case LevelObjectKind.Table: return (1.0f, 0.6f);
                case LevelObjectKind.Pillar: return (0.7f, 0.7f);
                case LevelObjectKind.Chair: return (0.4f, 0.4f);
                case LevelObjectKind.Shelf: return (1.2f, 0.3f);
                case LevelObjectKind.Box: return (0.6f, 0.6f);
                default: return (0f, 0f); // a wall needs an explicit size
            }
        }
    }

    public static class LevelScore
    {
        public static int Stars(int wavesUsed, int threeStarWaves, int twoStarWaves)
        {
            if (wavesUsed <= threeStarWaves) return 3;
            if (wavesUsed <= twoStarWaves) return 2;
            return 1;
        }
    }

    public sealed class LevelFormatException : Exception
    {
        public LevelFormatException(string message) : base(message) { }
    }

    // Reads a world file into LevelData. Errors name the level and the
    // field, so a typo in a hand-edited file says where it is.
    public static class LevelParser
    {
        public const float SilentReflectivity = 0f;

        public static LevelData Parse(string json, string id = "level")
        {
            object root;
            try
            {
                root = JsonLite.Parse(json);
            }
            catch (JsonParseException e)
            {
                throw new LevelFormatException($"{id}: {e.Message}");
            }

            var obj = root as Dictionary<string, object>;
            if (obj == null) throw new LevelFormatException($"{id}: the file must be one {{ ... }} object");

            var level = new LevelData { Id = id };
            int format = (int)Number(obj, "format", id, required: false, fallback: 1);
            if (format > LevelData.FormatVersion)
                throw new LevelFormatException($"{id}: format {format} is newer than this game understands ({LevelData.FormatVersion})");
            level.Format = format;

            level.Name = Text(obj, "name", id) ?? id;
            level.Hint = Text(obj, "hint", id) ?? "";

            ParseRoom(obj, level, id);
            level.Spawn = Point(Required(obj, "spawn", id), $"{id}: spawn");
            ParseExit(obj, level, id);
            ParseObjects(obj, level, id);
            ParseKeysPlatesDoors(obj, level, id);
            ParseSources(obj, level, id);
            ParseMovers(obj, level, id);
            ParseHunters(obj, level, id);
            ParseZones(obj, level, id);
            ParseBells(obj, level, id);
            ParseStars(obj, level, id);
            ParseWaveLimit(obj, level, id);
            if (level.Format < 2 && UsesFormat2(root))
                throw new LevelFormatException($"{id}: round or many-sided shapes and waveLimit need \"format\": 2 at the top of the file");
            if (level.Format < 3 && (level.Movers.Count > 0 || level.Hunters.Count > 0))
                throw new LevelFormatException($"{id}: movers and hunters need \"format\": 3 at the top of the file");
            if (level.Format < 4 && level.Hunters.Exists(h => h.Kind == HunterKind.Predictor))
                throw new LevelFormatException($"{id}: a predictor needs \"format\": 4 at the top of the file");
            if (level.Format < 5 && level.Zones.Count > 0)
                throw new LevelFormatException($"{id}: zones need \"format\": 5 at the top of the file");
            if (level.Format < 6 && (level.Bells.Count > 0 || level.Hunters.Exists(h => h.Kind == HunterKind.Sleeper)))
                throw new LevelFormatException($"{id}: bells and sleepers need \"format\": 6 at the top of the file");
            if (obj.TryGetValue("redKills", out var redKills) && redKills != null)
            {
                if (!(redKills is bool b)) throw new LevelFormatException($"{id}: redKills must be true or false");
                level.RedKills = b;
            }
            return level;
        }

        private static void ParseRoom(Dictionary<string, object> obj, LevelData level, string id)
        {
            var raw = Required(obj, "room", id);
            var points = new List<Vec2>();
            var reflectivity = new List<float>();

            if (raw is Dictionary<string, object> whole)
            {
                // The whole room is one shape: { "circle": 5, "at": [0, 0] }
                // or { "sides": 6, "radius": 5, "at": [0, 0], "turn": 90 }.
                string where = $"{id}: room";
                var shape = RoundOrRegular(whole, where) ?? throw new LevelFormatException(
                    $"{where} must be a list of corners, or {{ \"circle\": 5, \"at\": [0, 0] }} or {{ \"sides\": 6, \"radius\": 5, \"at\": [0, 0] }}");
                float type = whole.TryGetValue("type", out var t) && t != null ? Surface(t, where) ?? 1f : 1f;
                foreach (var p in shape)
                {
                    points.Add(p);
                    reflectivity.Add(type);
                }
            }
            else
            {
                var list = raw as List<object>;
                if (list == null || list.Count < 3 && !list.Exists(e => e is Dictionary<string, object>))
                    throw new LevelFormatException($"{id}: room must be a list of at least 3 corners, like [[0,0],[4,0],[4,3]]");
                for (int i = 0; i < list.Count; i++)
                {
                    string where = $"{id}: room corner {i + 1}";
                    if (list[i] is Dictionary<string, object> arc)
                    {
                        // A curved stretch of wall in the outline:
                        // { "arc": [cx, cy], "radius": 4, "from": 0, "to": 90 }
                        // (degrees from +x; to > from runs counter-clockwise).
                        var centre = Point(Required(arc, "arc", where), $"{where}: arc");
                        float radius = Number(arc, "radius", where, required: true, fallback: 0f);
                        if (radius <= 0f) throw new LevelFormatException($"{where}: radius must be above 0");
                        float from = Number(arc, "from", where, required: true, fallback: 0f);
                        float to = Number(arc, "to", where, required: true, fallback: 0f);
                        if (Math.Abs(to - from) < 1f || Math.Abs(to - from) > 360f)
                            throw new LevelFormatException($"{where}: an arc must turn between 1 and 360 degrees");
                        float type = arc.TryGetValue("type", out var t) && t != null ? Surface(t, where) ?? 1f : 1f;
                        var arcPoints = Shapes.Arc(centre, radius, from, to);
                        // A full turn ends where it started: drop the repeat.
                        int count = Math.Abs(Math.Abs(to - from) - 360f) < 1e-3f ? arcPoints.Length - 1 : arcPoints.Length;
                        for (int k = 0; k < count; k++)
                        {
                            points.Add(arcPoints[k]);
                            reflectivity.Add(type);
                        }
                        continue;
                    }
                    var corner = list[i] as List<object>;
                    if (corner == null || corner.Count < 2 || corner.Count > 3)
                        throw new LevelFormatException($"{where} must be [x, y], [x, y, wall type] or an arc {{ \"arc\": [x, y], ... }}");
                    points.Add(new Vec2(ToFloat(corner[0], where), ToFloat(corner[1], where)));
                    reflectivity.Add(corner.Count == 3 ? Surface(corner[2], where) ?? 1f : 1f);
                }
                // Arcs that meet (one ends where the next starts) give the
                // same corner twice: keep one, with the later wall type -
                // it is the wall that runs on from there.
                for (int k = points.Count - 1; k > 0; k--)
                {
                    if (Vec2.Distance(points[k], points[k - 1]) > 1e-3f) continue;
                    reflectivity[k - 1] = reflectivity[k];
                    points.RemoveAt(k);
                    reflectivity.RemoveAt(k);
                }
                if (points.Count > 1 && Vec2.Distance(points[points.Count - 1], points[0]) <= 1e-3f)
                {
                    points.RemoveAt(points.Count - 1);
                    reflectivity.RemoveAt(reflectivity.Count - 1);
                }
                if (points.Count < 3)
                    throw new LevelFormatException($"{id}: room must have at least 3 corners");
            }

            Orient(points.ToArray(), reflectivity.ToArray(), out var room, out var walls);
            level.Room = room;
            level.RoomReflectivity = walls;
        }

        // Walls must run counter-clockwise (the room's inside on their
        // left). Accept either winding and fix it here, carrying each wall's
        // type with it.
        private static void Orient(Vec2[] points, float[] reflectivity, out Vec2[] outPoints, out float[] outReflectivity)
        {
            if (new Polygon(points).SignedArea() < 0f)
            {
                int n = points.Length;
                var p2 = new Vec2[n];
                var r2 = new float[n];
                for (int k = 0; k < n; k++)
                {
                    p2[k] = points[n - 1 - k];
                    r2[k] = reflectivity[((n - 2 - k) % n + n) % n];
                }
                points = p2;
                reflectivity = r2;
            }
            outPoints = points;
            outReflectivity = reflectivity;
        }

        // { "circle": r, "at": [x, y] } or { "sides": n, "radius": r,
        // "at": [x, y], "turn": degrees }; null when the object has neither.
        private static Vec2[] RoundOrRegular(Dictionary<string, object> o, string where)
        {
            bool circle = o.ContainsKey("circle");
            bool regular = o.ContainsKey("sides");
            if (!circle && !regular) return null;
            if (circle && regular) throw new LevelFormatException($"{where}: use \"circle\" or \"sides\", not both");
            var at = Point(Required(o, "at", where), $"{where}: at");
            if (circle)
            {
                float r = Number(o, "circle", where, required: true, fallback: 0f);
                if (r <= 0f) throw new LevelFormatException($"{where}: circle (the radius) must be above 0");
                return Shapes.Circle(at, r);
            }
            float sides = Number(o, "sides", where, required: true, fallback: 0f);
            if (sides < 3f || sides > 24f || sides != (int)sides)
                throw new LevelFormatException($"{where}: sides must be a whole number from 3 to 24");
            float radius = Number(o, "radius", where, required: true, fallback: 0f);
            if (radius <= 0f) throw new LevelFormatException($"{where}: radius must be above 0");
            float turn = Number(o, "turn", where, required: false, fallback: 90f);
            return Shapes.Regular(at, radius, (int)sides, turn);
        }

        private static void ParseExit(Dictionary<string, object> obj, LevelData level, string id)
        {
            var exit = Required(obj, "exit", id);
            if (exit is List<object>)
            {
                level.Exit = new LevelExit { Center = Point(exit, $"{id}: exit"), Size = 0.8f };
                return;
            }
            var e = exit as Dictionary<string, object>;
            if (e == null) throw new LevelFormatException($"{id}: exit must be [x, y] or {{ \"at\": [x, y], \"size\": 0.8 }}");
            level.Exit = new LevelExit
            {
                Center = Point(Required(e, "at", $"{id}: exit"), $"{id}: exit.at"),
                Size = Number(e, "size", $"{id}: exit", required: false, fallback: 0.8f),
            };
            if (level.Exit.Size <= 0f) throw new LevelFormatException($"{id}: exit.size must be above 0");
        }

        private static void ParseObjects(Dictionary<string, object> obj, LevelData level, string id)
        {
            if (!obj.TryGetValue("objects", out var raw) || raw == null) return;
            var list = raw as List<object>;
            if (list == null) throw new LevelFormatException($"{id}: objects must be a list [ ... ]");

            for (int i = 0; i < list.Count; i++)
            {
                string where = $"{id}: object {i + 1}";
                var o = list[i] as Dictionary<string, object>;
                if (o == null) throw new LevelFormatException($"{where} must be {{ ... }}");

                string kindName = Text(o, "kind", where) ?? "box";
                if (kindName.Equals("door", StringComparison.OrdinalIgnoreCase))
                    throw new LevelFormatException($"{where}: doors go in \"doors\", not \"objects\"");
                if (kindName.Length == 0 || char.IsDigit(kindName[0]) || !Enum.TryParse(kindName, ignoreCase: true, out LevelObjectKind kind) || !Enum.IsDefined(typeof(LevelObjectKind), kind))
                    throw new LevelFormatException($"{where}: unknown kind \"{kindName}\" (use wall, box, table, pillar, chair or shelf)");

                var points = Shape(o, kind, where);

                float? reflectivity = null;
                if (o.TryGetValue("type", out var type) && type != null) reflectivity = Surface(type, where);

                level.Objects.Add(new LevelObject { Kind = kind, Points = points, Reflectivity = reflectivity });
            }
        }

        // "points": [[x,y],...] or "at": [x,y] + "size": [w,h] (size
        // optional when the kind has a default).
        private static Vec2[] Shape(Dictionary<string, object> o, LevelObjectKind kind, string where)
        {
            if (o.TryGetValue("arc", out var rawArc))
            {
                // A curved wall: { "arc": [cx, cy], "radius": 4, "from": 0,
                // "to": 270, "width": 0.2 }.
                if (o.ContainsKey("points") || o.ContainsKey("size") || o.ContainsKey("circle") || o.ContainsKey("sides"))
                    throw new LevelFormatException($"{where}: an arc wall takes \"arc\", \"radius\", \"from\", \"to\" and \"width\" only");
                var centre = Point(rawArc, $"{where}: arc");
                float radius = Number(o, "radius", where, required: true, fallback: 0f);
                float width = Number(o, "width", where, required: false, fallback: 0.2f);
                float from = Number(o, "from", where, required: true, fallback: 0f);
                float to = Number(o, "to", where, required: true, fallback: 0f);
                if (width <= 0f || radius <= width) throw new LevelFormatException($"{where}: width must be above 0 and less than radius");
                if (Math.Abs(to - from) < 1f || Math.Abs(to - from) >= 360f)
                    throw new LevelFormatException($"{where}: an arc wall must turn between 1 and 359 degrees");
                return Shapes.ArcBand(centre, radius, width, from, to);
            }
            var round = RoundOrRegular(o, where);
            if (round != null)
            {
                if (o.ContainsKey("points") || o.ContainsKey("size"))
                    throw new LevelFormatException($"{where}: give \"circle\"/\"sides\" or \"points\"/\"size\", not both");
                return round;
            }
            if (o.TryGetValue("points", out var rawPoints))
            {
                var pl = rawPoints as List<object>;
                if (pl == null || pl.Count < 3) throw new LevelFormatException($"{where}: points must list at least 3 corners");
                var points = new Vec2[pl.Count];
                for (int k = 0; k < pl.Count; k++) points[k] = Point(pl[k], $"{where}: point {k + 1}");
                if (new Polygon(points).SignedArea() < 0f) Array.Reverse(points);
                return points;
            }

            var at = Point(Required(o, "at", where), $"{where}: at");
            var (w, h) = LevelData.DefaultSize(kind);
            if (o.TryGetValue("size", out var rawSize))
            {
                var size = Point(rawSize, $"{where}: size");
                w = size.X;
                h = size.Y;
            }
            if (w <= 0f || h <= 0f) throw new LevelFormatException($"{where}: needs \"size\": [width, height] above 0");
            return new[]
            {
                new Vec2(at.X - w / 2, at.Y - h / 2), new Vec2(at.X + w / 2, at.Y - h / 2),
                new Vec2(at.X + w / 2, at.Y + h / 2), new Vec2(at.X - w / 2, at.Y + h / 2),
            };
        }

        private static List<object> OptionalList(Dictionary<string, object> obj, string key, string id)
        {
            if (!obj.TryGetValue(key, out var raw) || raw == null) return new List<object>();
            if (raw is List<object> list) return list;
            throw new LevelFormatException($"{id}: {key} must be a list [ ... ]");
        }

        private static void ParseKeysPlatesDoors(Dictionary<string, object> obj, LevelData level, string id)
        {
            var keys = OptionalList(obj, "keys", id);
            for (int i = 0; i < keys.Count; i++)
            {
                string where = $"{id}: key {i + 1}";
                var k = keys[i] as Dictionary<string, object> ?? throw new LevelFormatException($"{where} must be {{ ... }}");
                level.Keys.Add(new LevelKey
                {
                    Id = Text(k, "id", where) ?? "key",
                    Position = Point(Required(k, "at", where), $"{where}: at"),
                });
            }

            var plates = OptionalList(obj, "plates", id);
            for (int i = 0; i < plates.Count; i++)
            {
                string where = $"{id}: plate {i + 1}";
                var p = plates[i] as Dictionary<string, object> ?? throw new LevelFormatException($"{where} must be {{ ... }}");
                var plate = new LevelPlate
                {
                    Id = Text(p, "id", where) ?? throw new LevelFormatException($"{where}: \"id\" is missing"),
                    Center = Point(Required(p, "at", where), $"{where}: at"),
                    Size = Number(p, "size", where, required: false, fallback: 0.8f),
                    Seconds = Number(p, "seconds", where, required: false, fallback: 0f),
                };
                if (plate.Size <= 0f || plate.Seconds < 0f) throw new LevelFormatException($"{where}: size must be above 0 and seconds 0 or more");
                foreach (var other in level.Plates)
                    if (other.Id == plate.Id) throw new LevelFormatException($"{where}: id \"{plate.Id}\" is used twice");
                level.Plates.Add(plate);
            }

            var doors = OptionalList(obj, "doors", id);
            for (int i = 0; i < doors.Count; i++)
            {
                string where = $"{id}: door {i + 1}";
                var d = doors[i] as Dictionary<string, object> ?? throw new LevelFormatException($"{where} must be {{ ... }}");
                var door = new LevelDoor
                {
                    Points = Shape(d, LevelObjectKind.Door, where),
                    Key = Text(d, "key", where),
                    Plate = Text(d, "plate", where),
                    Every = Number(d, "every", where, required: false, fallback: 0f),
                    OpenSeconds = Number(d, "open", where, required: false, fallback: 0f),
                    Offset = Number(d, "offset", where, required: false, fallback: 0f),
                };
                int ways = (door.Key != null ? 1 : 0) + (door.Plate != null ? 1 : 0) + (door.Timed ? 1 : 0);
                if (ways != 1)
                    throw new LevelFormatException($"{where}: needs one of \"key\", \"plate\" or \"every\" (exactly one)");
                if (door.Every < 0f || door.Offset < 0f)
                    throw new LevelFormatException($"{where}: every and offset must be 0 or more");
                if (door.Timed && (door.OpenSeconds < 1f || door.OpenSeconds >= door.Every))
                    throw new LevelFormatException($"{where}: \"open\" must be at least 1 and shorter than \"every\"");
                if (door.Key != null && !level.Keys.Exists(k => k.Id == door.Key))
                    throw new LevelFormatException($"{where}: no key with id \"{door.Key}\"");
                if (door.Plate != null && !level.Plates.Exists(p => p.Id == door.Plate))
                    throw new LevelFormatException($"{where}: no plate with id \"{door.Plate}\"");
                level.Doors.Add(door);
            }
        }

        private static void ParseSources(Dictionary<string, object> obj, LevelData level, string id)
        {
            var sources = OptionalList(obj, "sources", id);
            for (int i = 0; i < sources.Count; i++)
            {
                string where = $"{id}: source {i + 1}";
                var s = sources[i] as Dictionary<string, object> ?? throw new LevelFormatException($"{where} must be {{ ... }}");
                string soundName = Text(s, "sound", where) ?? "drip";
                if (soundName.Length == 0 || char.IsDigit(soundName[0]) || !Enum.TryParse(soundName, ignoreCase: true, out SourceSound sound) || !Enum.IsDefined(typeof(SourceSound), sound)
                    || sound >= SourceSound.Step)
                    throw new LevelFormatException($"{where}: unknown sound \"{soundName}\" (use drip, bell, tick or hum)");
                var source = new LevelSource
                {
                    Position = Point(Required(s, "at", where), $"{where}: at"),
                    Sound = sound,
                    Every = Number(s, "every", where, required: false, fallback: 3f),
                    Offset = Number(s, "offset", where, required: false, fallback: 0f),
                };
                // Waves from one source must not pile up on each other (a
                // wave lives 1.5 s; the reveal memory has 8 slots).
                if (source.Every < 2f) throw new LevelFormatException($"{where}: every must be 2 seconds or more");
                if (source.Offset < 0f) throw new LevelFormatException($"{where}: offset must be 0 or more");
                level.Sources.Add(source);
            }
        }

        // "movers": blocks that slide. "at" + "path" (the stops after it),
        // "speed", "wait", "loop"; shape, kind and type as for objects.
        private static void ParseMovers(Dictionary<string, object> obj, LevelData level, string id)
        {
            var movers = OptionalList(obj, "movers", id);
            for (int i = 0; i < movers.Count; i++)
            {
                string where = $"{id}: mover {i + 1}";
                var m = movers[i] as Dictionary<string, object> ?? throw new LevelFormatException($"{where} must be {{ ... }}");
                string kindName = Text(m, "kind", where) ?? "wall";
                if (kindName.Length == 0 || char.IsDigit(kindName[0]) || !Enum.TryParse(kindName, ignoreCase: true, out LevelObjectKind kind)
                    || !Enum.IsDefined(typeof(LevelObjectKind), kind) || kind == LevelObjectKind.Door)
                    throw new LevelFormatException($"{where}: unknown kind \"{kindName}\" (use wall, box, table, pillar, chair or shelf)");
                var mover = new LevelMover { Kind = kind };
                if (m.TryGetValue("type", out var type) && type != null) mover.Reflectivity = Surface(type, where);
                ParseBody(m, mover, kind, 1f, where);
                if (mover.Stops.Length < 2) throw new LevelFormatException($"{where}: \"path\" must list at least one [x, y] to move to");
                level.Movers.Add(mover);
            }
        }

        // "hunters": "kind" "patrol" (walks its "path"), "noise" (goes to
        // where the player last sent a wave), "predictor" (goes "lead"
        // metres past it, the way the last two waves lead) or "sleeper"
        // ("wakes" waves sent within "hears" metres wake it, then it runs
        // after the player). A 0.25 m circle, a predictor a triangle, a
        // sleeper a square, unless the file gives a shape.
        private static void ParseHunters(Dictionary<string, object> obj, LevelData level, string id)
        {
            var hunters = OptionalList(obj, "hunters", id);
            for (int i = 0; i < hunters.Count; i++)
            {
                string where = $"{id}: hunter {i + 1}";
                var h = hunters[i] as Dictionary<string, object> ?? throw new LevelFormatException($"{where} must be {{ ... }}");
                string kindName = Text(h, "kind", where) ?? "patrol";
                bool predictor = kindName.Equals("predictor", StringComparison.OrdinalIgnoreCase);
                bool sleeper = kindName.Equals("sleeper", StringComparison.OrdinalIgnoreCase);
                bool listens = predictor || sleeper || kindName.Equals("noise", StringComparison.OrdinalIgnoreCase);
                if (!listens && !kindName.Equals("patrol", StringComparison.OrdinalIgnoreCase))
                    throw new LevelFormatException($"{where}: unknown kind \"{kindName}\" (use patrol, noise, predictor or sleeper)");
                var hunter = new LevelHunter
                {
                    Kind = predictor ? HunterKind.Predictor : sleeper ? HunterKind.Sleeper : listens ? HunterKind.Noise : HunterKind.Patrol,
                    Every = Number(h, "every", where, required: false, fallback: 0.8f),
                    Lead = Number(h, "lead", where, required: false, fallback: 2.5f),
                    Hears = Number(h, "hears", where, required: false, fallback: 2.5f),
                };
                float wakes = Number(h, "wakes", where, required: false, fallback: 3f);
                hunter.Wakes = (int)wakes;
                if (hunter.Wakes != wakes || hunter.Wakes < 1 || hunter.Wakes > 5) throw new LevelFormatException($"{where}: wakes must be a whole number from 1 to 5");
                if (hunter.Hears < 1f || hunter.Hears > 6f) throw new LevelFormatException($"{where}: hears must be from 1 to 6 metres");
                if (hunter.Lead < 0.5f || hunter.Lead > 6f) throw new LevelFormatException($"{where}: lead must be from 0.5 to 6 metres");
                if (hunter.Every < 0.3f) throw new LevelFormatException($"{where}: every must be 0.3 seconds or more");
                if (!h.ContainsKey("size") && !h.ContainsKey("circle") && !h.ContainsKey("sides"))
                {
                    h = new Dictionary<string, object>(h);
                    if (predictor)
                    {
                        h["sides"] = 3.0;
                        h["radius"] = 0.32;
                    }
                    else if (sleeper)
                    {
                        h["size"] = new List<object> { 0.5, 0.5 };
                    }
                    else
                    {
                        h["circle"] = 0.25;
                    }
                }
                // A sleeper is meant to be faster than the player (Gor, 24 Dec): once awake, only being near the exit helps.
                ParseBody(h, hunter, LevelObjectKind.Wall, sleeper ? 2.6f : listens ? 1.5f : 1.2f, where, maxSpeed: sleeper ? 3f : 2f);
                if (listens && hunter.Stops.Length > 1) throw new LevelFormatException($"{where}: a {kindName} hunter has no \"path\"; it finds its own way");
                if (!listens && hunter.Stops.Length < 2) throw new LevelFormatException($"{where}: \"path\" must list at least one [x, y] to walk to");
                level.Hunters.Add(hunter);
            }
        }

        private static void ParseBody(Dictionary<string, object> o, LevelBody body, LevelObjectKind kind, float defaultSpeed, string where, float maxSpeed = 2f)
        {
            // A body is moved by its centre and pushes the player: plain
            // convex shapes only.
            if (o.ContainsKey("points") || o.ContainsKey("arc"))
                throw new LevelFormatException($"{where}: something that moves takes \"size\", \"circle\" or \"sides\", not \"points\" or \"arc\"");
            var at = Point(Required(o, "at", where), $"{where}: at");
            body.Shape = Shape(o, kind, where);
            for (int k = 0; k < body.Shape.Length; k++) body.Shape[k] = body.Shape[k] - at;

            var stops = new List<Vec2> { at };
            var path = OptionalList(o, "path", where);
            for (int k = 0; k < path.Count; k++) stops.Add(Point(path[k], $"{where}: path point {k + 1}"));
            body.Speed = Number(o, "speed", where, required: false, fallback: defaultSpeed);
            body.Wait = Number(o, "wait", where, required: false, fallback: 0f);
            if (o.TryGetValue("loop", out var loop) && loop != null)
            {
                if (!(loop is bool l)) throw new LevelFormatException($"{where}: loop must be true or false");
                body.Loop = l;
            }
            for (int k = 0; k < stops.Count; k++)
            {
                if (k + 1 == stops.Count && !body.Loop) break;
                if (stops.Count > 1 && Vec2.Distance(stops[k], stops[(k + 1) % stops.Count]) < 0.05f)
                    throw new LevelFormatException($"{where}: two stops in a row are the same place");
            }
            // Faster than 2 m/s the player (2.2 m/s) can't get away.
            if (body.Speed <= 0f || body.Speed > maxSpeed) throw new LevelFormatException($"{where}: speed must be above 0 and at most {maxSpeed.ToString(CultureInfo.InvariantCulture)}");
            if (body.Wait < 0f) throw new LevelFormatException($"{where}: wait must be 0 or more");
            body.Stops = stops.ToArray();
        }

        // "zones": dead zones. Shape as for doors ("at" + "size", "points",
        // "circle"...), "warn" and "rest" seconds.
        private static void ParseZones(Dictionary<string, object> obj, LevelData level, string id)
        {
            var zones = OptionalList(obj, "zones", id);
            for (int i = 0; i < zones.Count; i++)
            {
                string where = $"{id}: zone {i + 1}";
                var z = zones[i] as Dictionary<string, object> ?? throw new LevelFormatException($"{where} must be {{ ... }}");
                var zone = new LevelZone
                {
                    Points = Shape(z, LevelObjectKind.Wall, where),
                    Warn = Number(z, "warn", where, required: false, fallback: 2.1f),
                    Rest = Number(z, "rest", where, required: false, fallback: 1f),
                };
                // Less than a second is no warning at all.
                if (zone.Warn < 1f) throw new LevelFormatException($"{where}: warn must be 1 second or more");
                if (zone.Rest < 0f) throw new LevelFormatException($"{where}: rest must be 0 or more");
                level.Zones.Add(zone);
            }
        }

        // "bells": decoy bells. "at", and "seconds" from the touch to the ring.
        private static void ParseBells(Dictionary<string, object> obj, LevelData level, string id)
        {
            var bells = OptionalList(obj, "bells", id);
            for (int i = 0; i < bells.Count; i++)
            {
                string where = $"{id}: bell {i + 1}";
                var b = bells[i] as Dictionary<string, object> ?? throw new LevelFormatException($"{where} must be {{ ... }}");
                var bell = new LevelBell
                {
                    Position = Point(Required(b, "at", where), $"{where}: at"),
                    Seconds = Number(b, "seconds", where, required: false, fallback: 3f),
                };
                if (bell.Seconds < 1f || bell.Seconds > 9f) throw new LevelFormatException($"{where}: seconds must be from 1 to 9");
                level.Bells.Add(bell);
            }
        }

        private static void ParseStars(Dictionary<string, object> obj, LevelData level, string id)
        {
            level.ThreeStarWaves = 3;
            level.TwoStarWaves = 6;
            if (!obj.TryGetValue("stars", out var raw) || raw == null) return;
            var s = raw as Dictionary<string, object>;
            if (s == null) throw new LevelFormatException($"{id}: stars must be {{ \"three\": 2, \"two\": 4 }}");
            level.ThreeStarWaves = (int)Number(s, "three", $"{id}: stars", required: true, fallback: 0);
            level.TwoStarWaves = (int)Number(s, "two", $"{id}: stars", required: true, fallback: 0);
            if (level.ThreeStarWaves < 1 || level.TwoStarWaves < level.ThreeStarWaves)
                throw new LevelFormatException($"{id}: stars needs 1 <= three <= two");
        }

        // Does any object in the file use a format 2 key?
        private static bool UsesFormat2(object node)
        {
            if (node is Dictionary<string, object> d)
            {
                foreach (var kv in d)
                {
                    if (kv.Key == "circle" || kv.Key == "sides" || kv.Key == "arc" || kv.Key == "waveLimit") return true;
                    if (UsesFormat2(kv.Value)) return true;
                }
            }
            else if (node is List<object> list)
            {
                foreach (var item in list) if (UsesFormat2(item)) return true;
            }
            return false;
        }

        // Boss levels (every tenth): "waveLimit": n waves in all. Pressing
        // once more with none left loses the level. Stars still count, so
        // the star targets must fit inside the limit.
        private static void ParseWaveLimit(Dictionary<string, object> obj, LevelData level, string id)
        {
            if (!obj.TryGetValue("waveLimit", out var raw) || raw == null) return;
            float n = ToFloat(raw, $"{id}: waveLimit");
            if (n < 1f || n != (int)n) throw new LevelFormatException($"{id}: waveLimit must be a whole number, 1 or more");
            level.WaveLimit = (int)n;
            if (level.TwoStarWaves > level.WaveLimit)
                throw new LevelFormatException($"{id}: stars.two ({level.TwoStarWaves}) can't be more than waveLimit ({level.WaveLimit})");
        }

        // "echo" (default), "silent" (red, reflectivity 0) or a number 0..1.
        // "echo" gives null: the surface's own default.
        private static float? Surface(object value, string where)
        {
            switch (value)
            {
                case double d:
                    if (d < 0 || d > 1) throw new LevelFormatException($"{where}: reflectivity {d} must be from 0 to 1");
                    return (float)d;
                case string s when s.Equals("silent", StringComparison.OrdinalIgnoreCase):
                    return SilentReflectivity;
                case string s when s.Equals("echo", StringComparison.OrdinalIgnoreCase):
                    return null;
                default:
                    throw new LevelFormatException($"{where}: wall type must be \"echo\", \"silent\" or a number 0..1, not {Describe(value)}");
            }
        }

        private static object Required(Dictionary<string, object> obj, string key, string where)
        {
            if (!obj.TryGetValue(key, out var value) || value == null)
                throw new LevelFormatException($"{where}: \"{key}\" is missing");
            return value;
        }

        private static string Text(Dictionary<string, object> obj, string key, string where)
        {
            if (!obj.TryGetValue(key, out var value) || value == null) return null;
            if (value is string s) return s;
            throw new LevelFormatException($"{where}: \"{key}\" must be text in quotes");
        }

        private static float Number(Dictionary<string, object> obj, string key, string where, bool required, float fallback)
        {
            if (!obj.TryGetValue(key, out var value) || value == null)
            {
                if (required) throw new LevelFormatException($"{where}: \"{key}\" is missing");
                return fallback;
            }
            return ToFloat(value, $"{where}: {key}");
        }

        private static Vec2 Point(object value, string where)
        {
            var list = value as List<object>;
            if (list == null || list.Count != 2) throw new LevelFormatException($"{where} must be [x, y]");
            return new Vec2(ToFloat(list[0], where), ToFloat(list[1], where));
        }

        private static float ToFloat(object value, string where)
        {
            if (value is double d) return (float)d;
            throw new LevelFormatException($"{where}: expected a number, found {Describe(value)}");
        }

        private static string Describe(object value) => value switch
        {
            null => "null",
            string s => $"\"{s}\"",
            double d => d.ToString(CultureInfo.InvariantCulture),
            _ => value.GetType().Name,
        };
    }
}
