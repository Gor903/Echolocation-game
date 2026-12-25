using System.Collections.Generic;
using UnityEngine;
using EchoLocation.Core;

namespace EchoLocation.Game
{
    // Turns a voice press into timed reveal + audio events, gated purely on
    // visibility polygons (Core.Visibility) - no Physics2D.Raycast anywhere.
    // At press time SurfaceMemoryGpu.Press() lights every visible interval
    // and reports which mesh chunk it wrote where; each chunk and one audio
    // candidate per visible interval are then queued for their own return
    // time. When one comes due, the player's current visibility polygon
    // decides whether the echo actually got back to them: if not, the chunk
    // is suppressed (live mesh and ledger) and no click plays.
    //
    // A bounced path can never enter either queue: both are built from the
    // press origin's own direct visibility, so findings.txt rule 3 ("a wave
    // that touched one surface and then another must not reveal") holds by
    // construction rather than by a filter.
    public class EchoScheduler : MonoBehaviour
    {
        public TuningAsset tuning;
        public RoomBuilder room;
        public WaveSystem waveSystem;
        // Driven directly (Press + SuppressChunk) rather than through its own
        // subscription to the wave event, so this class can read back
        // exactly which mesh vertices each reveal chunk owns.
        public SurfaceMemoryGpu surfaceMemoryGpu;
        public EchoAudio echoAudio;
        public Transform player;

        private struct AudioEvent
        {
            public float RevealAt;
            public Vector2 Point;
            public float Distance;
            public int MaterialId;
            public float Reflectivity;
            public int SegmentId;
            public float T; // Point's own parameter along that segment
        }

        // Each chunk's own mesh address lets Update() suppress precisely the
        // vertices it owns (SurfaceMemoryGpu.SuppressChunk).
        private readonly List<SurfaceMemoryGpu.ChunkAddress> _revealChunks = new List<SurfaceMemoryGpu.ChunkAddress>();
        private readonly List<AudioEvent> _audioEvents = new List<AudioEvent>();
        private readonly List<EchoAudio.Echo> _echoesNow = new List<EchoAudio.Echo>();
        private readonly List<VisibleInterval> _scratchPlayerIntervals = new List<VisibleInterval>();

        // The player's own visibility polygon, recomputed only once the
        // player has moved more than tuning.playerMoveEpsilon since the last
        // computation - this is the RevealAt-time gate (no Physics2D.Raycast,
        // no RevealGate.FacesPlayer), independent of the press-time origin a
        // reveal/audio candidate was scheduled from.
        private Vector2 _playerPolyOrigin;
        private bool _playerPolyValid;
        // The room it was computed against: a door or a moving wall since
        // then makes it old too.
        private RoomSegments _playerPolySegments;
        private int _playerPolyVersion;

        public void Awake()
        {
            waveSystem.OnVoiceEmitted += OnVoiceEmitted;
            waveSystem.OnSourceEmitted += OnSourceEmitted;
            waveSystem.OnSliderSounded += OnSliderSounded;
        }

        public void OnDestroy()
        {
            waveSystem.OnVoiceEmitted -= OnVoiceEmitted;
            waveSystem.OnSourceEmitted -= OnSourceEmitted;
            waveSystem.OnSliderSounded -= OnSliderSounded;
        }

        // A sound source's wave: lights walls (gated on the player's sight
        // like any reveal) but queues no echo clicks.
        private void OnSourceEmitted(Vector2 origin, IReadOnlyList<VisibleInterval> intervals)
        {
            surfaceMemoryGpu.Press(origin, ClockDriver.EchoClock.Now, intervals);
            foreach (var chunk in surfaceMemoryGpu.LastPressChunks)
                if (chunk.Recorded) _revealChunks.Add(chunk);
        }

        // The wall lights with its own sound as it reaches the player; the
        // edges the player can't see then are taken back like any reveal.
        private void OnSliderSounded(Vector2 at, int firstSegment, int count)
        {
            float reaches = Vector2.Distance(player.position, at);
            if (reaches > tuning.LifeDistance) return;
            surfaceMemoryGpu.FlashSlider(firstSegment, count, ClockDriver.EchoClock.Now + reaches / Mathf.Max(0.001f, tuning.waveSpeed), _revealChunks);
        }

        // intervals: the press origin's own visibility, computed once by WaveSystem.
        private void OnVoiceEmitted(Vector2 origin, IReadOnlyList<VisibleInterval> intervals)
        {
            float pressTime = ClockDriver.EchoClock.Now;
            float lifeDistance = tuning.LifeDistance;

            surfaceMemoryGpu.Press(origin, pressTime, intervals);
            foreach (var chunk in surfaceMemoryGpu.LastPressChunks)
            {
                // Nothing recorded means nothing drawn (a surface that
                // reflects nothing): nothing to suppress later.
                if (chunk.Recorded) _revealChunks.Add(chunk);
            }

            // Audio: one candidate per visible interval, at its own closest
            // point to the origin (clamped to [T0,T1], not the whole edge -
            // a pillar partly occluding a wall must not pick a point that
            // sits in the occluded part of it).
            foreach (var interval in intervals)
            {
                var segment = room.Segments.All[interval.SegmentId];
                float t = segment.ClosestT(origin.ToCore(), interval.T0, interval.T1);
                var point = segment.PointAt(t).ToUnity();
                float distance = Vector2.Distance(origin, point);
                if (!RevealGate.EchoReachesPlayer(distance, distance, lifeDistance, tuning.bounceKeep)) continue;

                float returnTime = EchoTiming.ReturnTime(distance, tuning.waveSpeed);
                _audioEvents.Add(new AudioEvent
                {
                    RevealAt = pressTime + returnTime,
                    Point = point,
                    Distance = distance,
                    MaterialId = segment.MaterialId,
                    Reflectivity = segment.Reflectivity,
                    SegmentId = interval.SegmentId,
                    T = t,
                });
            }
        }

        // No Physics2D anywhere here (Scheduler_RevealsAndPlaysEchoes_WithEveryColliderDisabled):
        // the player's own visibility polygon, recomputed only when they've
        // actually moved, is the entire RevealAt-time gate.
        public void Update()
        {
            // Nothing due: no need to refresh the player's polygon (it is
            // only read when an entry comes due).
            float now = ClockDriver.EchoClock.Now;
            if (!AnythingDue(now)) return;
            RefreshPlayerPolyIfNeeded();

            for (int i = _revealChunks.Count - 1; i >= 0; i--)
            {
                var chunk = _revealChunks[i];
                if (chunk.RevealTime > now) continue;
                _revealChunks.RemoveAt(i);

                if (!SightCheck.Sees(_scratchPlayerIntervals, chunk.SegmentId, (chunk.T0 + chunk.T1) * 0.5f))
                {
                    surfaceMemoryGpu.SuppressChunk(chunk);
                }
            }

            _echoesNow.Clear();
            for (int i = _audioEvents.Count - 1; i >= 0; i--)
            {
                var entry = _audioEvents[i];
                if (entry.RevealAt > now) continue;
                _audioEvents.RemoveAt(i);

                if (!SightCheck.Sees(_scratchPlayerIntervals, entry.SegmentId, entry.T)) continue;
                if (!RevealGate.PassesReflectivity(entry.Reflectivity)) continue;
                _echoesNow.Add(new EchoAudio.Echo
                {
                    Position = entry.Point, Distance = entry.Distance, MaterialId = entry.MaterialId, Reflectivity = entry.Reflectivity,
                });
            }
            echoAudio.TriggerEchoes(_echoesNow);
        }

        private bool AnythingDue(float now)
        {
            foreach (var chunk in _revealChunks) if (chunk.RevealTime <= now) return true;
            foreach (var entry in _audioEvents) if (entry.RevealAt <= now) return true;
            return false;
        }

        private void RefreshPlayerPolyIfNeeded()
        {
            var playerPos = (Vector2)player.position;
            bool sameRoom = _playerPolySegments == room.Segments && _playerPolyVersion == room.Segments.Version;
            if (_playerPolyValid && sameRoom && Vector2.Distance(playerPos, _playerPolyOrigin) <= tuning.playerMoveEpsilon) return;

            Visibility.Compute(playerPos.ToCore(), room.Segments, SightCheck.PlayerRadius(tuning.LifeDistance), _scratchPlayerIntervals);
            _playerPolyOrigin = playerPos;
            _playerPolyValid = true;
            _playerPolySegments = room.Segments;
            _playerPolyVersion = room.Segments.Version;
        }
    }
}
