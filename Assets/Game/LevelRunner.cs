using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using EchoLocation.Core;

namespace EchoLocation.Game
{
    // Runs one level from a world file: the exit marker, the wave counter,
    // the level title at the start, and the level-complete screen with
    // stars when the player walks onto the exit. All UI is built at
    // runtime (cloning the pause menu's buttons for their look), so the
    // Gameplay scene needs no edits.
    public class LevelRunner : MonoBehaviour
    {
        private const float TitleSeconds = 4f;
        private const float TitleFadeSeconds = 1f;

        private LevelData _level;
        private PlayerController _player;
        private PauseOverlay _pause;
        private FloorMarker _exit;
        private RoomBuilder _room;
        private TuningAsset _tuning;
        private readonly System.Collections.Generic.List<FloorMarker> _keyMarkers = new System.Collections.Generic.List<FloorMarker>();
        private readonly System.Collections.Generic.List<FloorMarker> _plateMarkers = new System.Collections.Generic.List<FloorMarker>();
        private readonly System.Collections.Generic.HashSet<string> _keysHeld = new System.Collections.Generic.HashSet<string>();
        private bool[] _keyTaken;
        // Per plate: pressed for good (latching plate), and when a timed
        // plate's doors close again (+inf while it is held down).
        private bool[] _plateLatched;
        private float[] _plateOpenUntil;
        private AudioSource _sfx;
        // Top-left: a small key per key in the level, in its door's colour,
        // faint until picked up.
        private const float KeySize = 0.72f;
        private const float KeyIconSize = 52f;
        private const float KeyIconGap = 14f;
        private const float KeyIconFaint = 0.3f;
        private Image[] _keyIcons;
        private LockColors _lockColors;
        private Image _deathFlash;
        private float _diedAt = -1f;
        private bool _gameOverShown;
        private const float DeathFlashSeconds = 0.5f;
        // The game-over screen waits this long, so the player sees the red
        // wall, block or hunter that killed them (Gor, 23 Dec). Out of waves:
        // nothing to show, so only the flash.
        private const float KillerShownSeconds = 1.6f;
        // Without menu buttons to copy (tests), restart on our own after this.
        private const float DeathRestartSeconds = 1.8f;
        // Player centre within this of a red edge = touching it (the
        // collider stops the player about one frame's step from a wall).
        private const float TouchMargin = 0.06f;
        // ...and within this of a door, holding its key, opens it.
        private const float DoorReach = 0.15f;
        private RectTransform _uiRoot;
        private WaveSystem _waves;
        private SurfaceMemoryGpu _memory;
        // Seconds into the level (stops while paused or dead): sources and
        // timed doors keep their beat from this.
        private float _levelTime;
        private readonly System.Collections.Generic.List<SoundSourceMarker> _sourceMarkers = new System.Collections.Generic.List<SoundSourceMarker>();
        private int[] _sourceCounts;
        // Per door: its bell (timed doors only), and the last tick played.
        private SoundSourceMarker[] _doorBells;
        private int[] _doorTicks;

        // Under the wave counter while a timed plate holds a door open
        // (Gor, 22 Dec): the seconds left, and a bar that runs out.
        private const float CountdownBarWidth = 320f;
        private const int CountdownRedSeconds = 3;
        private Text _doorCountdown;
        private Image _doorCountdownBar;
        private int _countdownShown;

        private Text _waveCounter;
        private Text _hudLevel;
        private Text _title;
        private Text _hint;
        private float _startedAt;
        private float _titleAge;

        public int WavesUsed { get; private set; }
        // Why the level was lost (red, a hunter, a dead zone, or no waves left on a boss level).
        public enum LossReason { None, TouchedRed, OutOfWaves, Caught, DeadZone }
        public LossReason Loss { get; private set; }
        // Boss level: every tenth (Core.Boss), or any level with a wave
        // limit when it is played on its own (tests, forced level).
        public bool IsBoss { get; private set; }
        public bool Completed { get; private set; }
        public bool Dead => _diedAt >= 0f;
        public bool GameOverShown => _gameOverShown;
        public int KeysHeld => _keysHeld.Count;
        public LevelData Level => _level;
        public FloorMarker Exit => _exit;
        public ExitWaves ExitWaves { get; private set; }
        public float LevelTime => _levelTime;
        public int SourceWaves { get; private set; }
        // Until the next plate-timed door shuts; 0 when none is running.
        public float DoorSecondsLeft { get; private set; }

        public void Init(LevelData level, RoomBuilder room, PlayerController player, PauseOverlay pause, TuningAsset tuning, WaveSystem waves = null)
        {
            _level = level;
            _player = player;
            _pause = pause;
            _room = room;
            _tuning = tuning;
            _waves = waves;
            var listener = player != null ? player.transform : null;
            _exit = FloorMarker.CreateGoal(room.transform, level.Exit.Center, level.Exit.Size, tuning, room, listener);
            // A faint warm ring from the exit with each twinkle (drawn with
            // the player's wave material; none in scenes without one).
            var boot = GetComponent<GameBootstrap>();
            _memory = boot != null ? boot.surfaceMemoryGpu : null;
            ExitWaves = ExitWaves.Attach(_exit, tuning, boot != null ? boot.waveRendererGpu : null);
            for (int i = 0; i < level.Sources.Count; i++)
                _sourceMarkers.Add(SoundSourceMarker.Create($"Source_{i + 1}_{level.Sources[i].Sound}", room.transform,
                    level.Sources[i].Position, level.Sources[i].Sound, room, tuning, listener));
            _sourceCounts = new int[level.Sources.Count];
            _doorBells = new SoundSourceMarker[level.Doors.Count];
            _doorTicks = new int[level.Doors.Count];
            for (int d = 0; d < level.Doors.Count; d++)
            {
                if (!level.Doors[d].Timed) continue;
                _doorBells[d] = SoundSourceMarker.Create($"DoorBell_{d + 1}", room.transform, Centroid(level.Doors[d].Points),
                    SourceSound.Bell, room, tuning, listener);
                _doorTicks[d] = -1;
            }
            _lockColors = new LockColors(level);
            for (int i = 0; i < level.Keys.Count; i++)
                _keyMarkers.Add(FloorMarker.Create($"Key_{level.Keys[i].Id}", room.transform, level.Keys[i].Position, KeySize,
                    EchoAudio.ColorOf(_lockColors.Keys[i]), chimePitch: 1.25f, tuning, room, ProceduralSprites.KeyIcon(), roundGlow: true));
            for (int i = 0; i < level.Plates.Count; i++)
                _plateMarkers.Add(FloorMarker.Create($"Plate_{level.Plates[i].Id}", room.transform, level.Plates[i].Center, level.Plates[i].Size,
                    EchoAudio.ColorOf(_lockColors.Plates[i]), chimePitch: 0.75f, tuning, room));
            InitMoving(listener);
            _bells = new BellClock[level.Bells.Count];
            for (int i = 0; i < _bells.Length; i++)
            {
                _bells[i] = new BellClock(level.Bells[i]);
                _bellViews.Add(DecoyBellView.Create($"DecoyBell_{i + 1}", room.transform, level.Bells[i], room, tuning, listener,
                    boot != null ? boot.waveRendererGpu : null));
            }
            _zones = new ZoneClock[level.Zones.Count];
            for (int i = 0; i < _zones.Length; i++)
            {
                _zones[i] = new ZoneClock(level.Zones[i]);
                _zoneViews.Add(DeadZoneView.Create($"DeadZone_{i + 1}", room.transform, level.Zones[i], tuning.noEchoWallColor));
            }
            _keyTaken = new bool[level.Keys.Count];
            _plateLatched = new bool[level.Plates.Count];
            _plateOpenUntil = new float[level.Plates.Count];
            for (int i = 0; i < _plateOpenUntil.Length; i++) _plateOpenUntil[i] = float.NegativeInfinity;
            _sfx = gameObject.AddComponent<AudioSource>();
            _sfx.playOnAwake = false;
            _sfx.spatialBlend = 0f;
            _startedAt = Time.unscaledTime;
            {
                int n = LevelSession.ForcedLevelId == null ? LevelSession.CurrentIndex + 1 : 0;
                IsBoss = Boss.IsBossLevel(n) || (n == 0 && level.HasWaveLimit);
            }

            _uiRoot = pause != null && pause.panel != null ? pause.panel.transform.parent as RectTransform : null;
            if (_uiRoot == null) return; // no UI in this scene (tests)

            // HUD: back arrow and level top-left, keys under it, waves top-centre. The big
            // title and the hint show at the start and fade out.
            int number = LevelSession.ForcedLevelId == null ? LevelSession.CurrentIndex + 1 : 0;
            _hudLevel = SonarStyle.MakeText(_uiRoot, "HudLevel", new Vector2(0f, 1f), new Vector2(SonarStyle.BesideBackX, SonarStyle.HeaderY), new Vector2(1000f, 50f), TextAnchor.MiddleLeft);
            SonarStyle.Label(_hudLevel, SonarStyle.LabelFontSize, SonarStyle.Ink);
            _hudLevel.text = SonarStyle.Caps(number > 0 ? Strings.Format(StringKey.HudLevel, number, level.Name) : level.Name);
            // Red like its level select tile; the word "boss" is never shown.
            if (IsBoss) _hudLevel.color = SonarStyle.Red;
            PerfReadout.Attach(_hudLevel, _uiRoot);
            _waveCounter = SonarStyle.MakeText(_uiRoot, "WaveCounter", new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(500f, 50f));
            SonarStyle.Label(_waveCounter, SonarStyle.LabelFontSize, SonarStyle.Echo);
            if (level.Plates.Exists(p => p.Seconds > 0f))
            {
                _doorCountdown = SonarStyle.MakeText(_uiRoot, "DoorCountdown", new Vector2(0.5f, 1f), new Vector2(0f, -98f), new Vector2(500f, 50f));
                SonarStyle.Label(_doorCountdown, 36, SonarStyle.Ink); // ShowDoorCountdown gives it the door's colour
                _doorCountdownBar = SonarStyle.MakeImage(_uiRoot, "DoorCountdownBar", ProceduralSprites.White(), SonarStyle.Ink,
                    new Vector2(CountdownBarWidth, 6f), Vector2.zero);
                var barRect = _doorCountdownBar.rectTransform;
                barRect.anchorMin = barRect.anchorMax = new Vector2(0.5f, 1f);
                barRect.anchoredPosition = new Vector2(0f, -130f);
                _doorCountdown.gameObject.SetActive(false);
                _doorCountdownBar.gameObject.SetActive(false);
            }
            _title = SonarStyle.MakeText(_uiRoot, "LevelTitle", new Vector2(0.5f, 1f), new Vector2(0f, -190f), new Vector2(1600f, 90f));
            SonarStyle.Title(_title, 56, SonarStyle.Ink, 0.3f);
            _title.text = SonarStyle.Caps(number > 0 ? Strings.Format(StringKey.LevelTitle, number, level.Name) : level.Name);
            if (IsBoss) _title.color = SonarStyle.Red;
            _hint = SonarStyle.MakeText(_uiRoot, "LevelHint", new Vector2(0.5f, 1f), new Vector2(0f, -265f), new Vector2(1600f, 60f));
            SonarStyle.Label(_hint, 30, SonarStyle.Muted, 0f);
            _hint.text = level.Hint;
            if (level.Keys.Count > 0)
            {
                _keyIcons = new Image[level.Keys.Count];
                for (int i = 0; i < _keyIcons.Length; i++)
                {
                    _keyIcons[i] = SonarStyle.MakeImage(_uiRoot, $"KeyIcon{i + 1}", ProceduralSprites.KeyIcon(),
                        EchoAudio.ColorOf(_lockColors.Keys[i]), new Vector2(KeyIconSize, KeyIconSize), Vector2.zero);
                    var iconRect = _keyIcons[i].rectTransform;
                    iconRect.anchorMin = iconRect.anchorMax = new Vector2(0f, 1f);
                    iconRect.anchoredPosition = new Vector2(SonarStyle.BesideBackX + KeyIconSize * 0.5f + i * (KeyIconSize + KeyIconGap), -100f);
                }
            }
            _deathFlash = new GameObject("DeathFlash", typeof(RectTransform)).AddComponent<Image>();
            var flashRect = _deathFlash.rectTransform;
            flashRect.SetParent(_uiRoot, false);
            flashRect.anchorMin = Vector2.zero;
            flashRect.anchorMax = Vector2.one;
            flashRect.offsetMin = Vector2.zero;
            flashRect.offsetMax = Vector2.zero;
            _deathFlash.sprite = ProceduralSprites.White();
            _deathFlash.color = new Color(SonarStyle.Red.r, SonarStyle.Red.g, SonarStyle.Red.b, 0f);
            _deathFlash.raycastTarget = false;
            var back = SonarStyle.BackArrow(_uiRoot, () =>
            {
                if (!pause.IsPaused && !Dead) pause.Pause();
            });
            // Keep the HUD under the pause panel so pausing covers it.
            int panelIndex = pause.panel.transform.GetSiblingIndex();
            foreach (var t in new Graphic[] { _hint, _title, _hudLevel, _waveCounter, _doorCountdown, _doorCountdownBar, _deathFlash })
                if (t != null) t.transform.SetSiblingIndex(panelIndex);
            if (_keyIcons != null)
                foreach (var icon in _keyIcons) icon.transform.SetSiblingIndex(panelIndex);
            back.transform.SetSiblingIndex(panelIndex);
            RefreshCounter();

            if (pause.resumeButton != null)
            {
                var restart = CloneButton(pause.resumeButton, pause.resumeButton.transform.parent);
                restart.onClick.AddListener(() =>
                {
                    pause.Resume();
                    Reload();
                });
                pause.AddRestart(restart);
            }
        }

        // Asked before each voice press goes out. On a boss level with every
        // wave used, the press loses the level instead (OUT OF WAVES).
        public bool AllowWave()
        {
            if (Completed || Dead) return false;
            if (Boss.CanSendWave(WavesUsed, _level.WaveLimit)) return true;
            Die(LossReason.OutOfWaves);
            return false;
        }

        // One per voice press, counted when the wave actually goes out.
        public void OnWave(Vector2 origin)
        {
            if (Completed) return;
            WavesUsed++;
            RefreshCounter();
            RevealMarkers(origin);
            foreach (var chase in _chases) chase?.Hear(origin.ToCore(), _tuning.waveSpeed);
            foreach (var sleeper in _sleepers) sleeper?.Hear(origin.ToCore(), _tuning.waveSpeed);
        }

        // Exit, keys, plates and bells answer any wave, the player's or a source's.
        private void RevealMarkers(Vector2 origin)
        {
            _exit.OnWave(origin);
            for (int i = 0; i < _keyMarkers.Count; i++) if (!_keyTaken[i]) _keyMarkers[i].OnWave(origin);
            foreach (var m in _plateMarkers) m.OnWave(origin);
            foreach (var b in _bellViews) b.OnWave(origin);
        }

        public void Update()
        {
            if (_title != null)
            {
                // Stands still while paused, so an interrupted player still reads it.
                _titleAge += Time.deltaTime;
                float t = _titleAge;
                float a = 1f - Mathf.Clamp01((t - TitleSeconds) / TitleFadeSeconds);
                SetAlpha(_title, a);
                SetAlpha(_hint, 0.8f * a);
            }

            if (Dead)
            {
                float t = Time.unscaledTime - _diedAt;
                if (_deathFlash != null) _deathFlash.color = new Color(SonarStyle.Red.r, SonarStyle.Red.g, SonarStyle.Red.b, 0.5f * Mathf.Clamp01(1f - t / DeathFlashSeconds));
                bool canShowPanel = _uiRoot != null && _pause != null && _pause.resumeButton != null;
                if (canShowPanel && !_gameOverShown && t >= (Loss == LossReason.OutOfWaves ? DeathFlashSeconds : KillerShownSeconds))
                {
                    _gameOverShown = true;
                    ShowGameOverPanel();
                }
                if (!canShowPanel && t >= DeathRestartSeconds) Reload();
                return;
            }
            if (Completed || _player == null) return;

            var pos = ((Vector2)_player.transform.position).ToCore();
            _levelTime += Time.deltaTime;
            UpdateSources();
            UpdateKeys(pos);
            UpdatePlates(pos);
            UpdateTimedDoors(pos);
            UpdateBells(pos);
            // Before red: a hunter's edges are red too.
            int hunter = TouchedHunter(pos);
            if (hunter >= 0)
            {
                ShowKiller(_room.BodyFirstSegment(_level.Movers.Count + hunter));
                Die(LossReason.Caught);
                return;
            }
            int red = _level.RedKills ? TouchedRed(pos) : -1;
            if (red >= 0)
            {
                ShowKiller(red);
                Die(LossReason.TouchedRed);
                return;
            }
            if (StruckByZone(pos))
            {
                Die(LossReason.DeadZone);
                return;
            }
            if (_level.Exit.Contains(pos)) Complete();
        }

        // Decoy bells (Gor, 24 Dec).
        private BellClock[] _bells = System.Array.Empty<BellClock>();
        private readonly System.Collections.Generic.List<DecoyBellView> _bellViews = new System.Collections.Generic.List<DecoyBellView>();

        public BellClock Bell(int bell) => _bells[bell];

        private void UpdateBells(Vec2 pos)
        {
            for (int i = 0; i < _bells.Length; i++)
            {
                var bell = _level.Bells[i];
                bool rang = _bells[i].Advance(Time.deltaTime, bell.TouchedFrom(pos));
                _bellViews[i].Show(_bells[i], rang);
                if (!rang) continue;
                foreach (var chase in _chases) chase?.HearBell(bell.Position, _tuning.waveSpeed);
                foreach (var sleeper in _sleepers) sleeper?.Hear(bell.Position, _tuning.waveSpeed, bell: true);
            }
        }

        // Dead zones (Gor, 24 Dec). The red of the strike stays on the floor
        // while the player is shown what killed them.
        private ZoneClock[] _zones = System.Array.Empty<ZoneClock>();
        private readonly System.Collections.Generic.List<DeadZoneView> _zoneViews = new System.Collections.Generic.List<DeadZoneView>();

        public ZoneClock Zone(int zone) => _zones[zone];

        private bool StruckByZone(Vec2 pos)
        {
            bool struck = false;
            for (int i = 0; i < _zones.Length; i++)
            {
                struck |= _zones[i].Advance(Time.deltaTime, new Polygon(_level.Zones[i].Points).Contains(pos));
                _zoneViews[i].Show(_zones[i]);
            }
            return struck;
        }

        private void UpdateKeys(Vec2 pos)
        {
            for (int i = 0; i < _level.Keys.Count; i++)
            {
                if (_keyTaken[i] || Vec2.Distance(pos, _level.Keys[i].Position) > LevelCheck.KeyPickupRadius) continue;
                _keyTaken[i] = true;
                _keysHeld.Add(_level.Keys[i].Id);
                _keyMarkers[i].gameObject.SetActive(false);
                Play(Sfx.Pickup);
                RefreshCounter();
            }

            for (int d = 0; d < _level.Doors.Count; d++)
            {
                var door = _level.Doors[d];
                if (door.Key == null || _room.IsDoorOpen(d) || !_keysHeld.Contains(door.Key)) continue;
                if (DistanceToLoop(door.Points, pos) <= _tuning.playerRadius + DoorReach) OpenDoor(d, true);
            }
        }

        private void UpdatePlates(Vec2 pos)
        {
            float now = Time.time;
            for (int i = 0; i < _level.Plates.Count; i++)
            {
                var plate = _level.Plates[i];
                bool on = plate.Contains(pos);
                if (on && !_plateLatched[i] && _plateOpenUntil[i] < now) Play(Sfx.Click);
                if (on)
                {
                    if (plate.Seconds <= 0f) _plateLatched[i] = true;
                    else _plateOpenUntil[i] = now + plate.Seconds;
                }
                _plateMarkers[i].ForceLit = _plateLatched[i] || _plateOpenUntil[i] >= now;
            }

            float left = float.PositiveInfinity, full = 0f;
            var leftColor = LockColor.Clock;
            for (int d = 0; d < _level.Doors.Count; d++)
            {
                var door = _level.Doors[d];
                if (door.Plate == null) continue;
                int p = _level.Plates.FindIndex(pl => pl.Id == door.Plate);
                bool shouldOpen = _plateLatched[p] || _plateOpenUntil[p] >= now;
                if (shouldOpen && !_plateLatched[p] && _plateOpenUntil[p] - now < left)
                {
                    left = _plateOpenUntil[p] - now;
                    full = _level.Plates[p].Seconds;
                    leftColor = _lockColors.Doors[d];
                }
                // Never shut a door on the player standing in it.
                if (!shouldOpen && _room.IsDoorOpen(d) && DistanceToLoop(door.Points, pos) <= _tuning.playerRadius + 0.02f) continue;
                if (!shouldOpen && _room.IsDoorOpen(d) && new Polygon(door.Points).Contains(pos)) continue;
                OpenDoor(d, shouldOpen);
            }
            ShowDoorCountdown(full > 0f ? left : 0f, full, EchoAudio.ColorOf(leftColor));
        }

        // Full while the player stands on the plate, then runs down; red for
        // the last seconds. With two doors running, the one that shuts first.
        private void ShowDoorCountdown(float left, float full, Color color)
        {
            DoorSecondsLeft = left;
            if (_doorCountdown == null) return;
            bool show = left > 0f;
            if (_doorCountdown.gameObject.activeSelf != show)
            {
                _doorCountdown.gameObject.SetActive(show);
                _doorCountdownBar.gameObject.SetActive(show);
            }
            if (!show) return;
            _doorCountdownBar.rectTransform.sizeDelta = new Vector2(CountdownBarWidth * left / full, 6f);
            int seconds = Mathf.CeilToInt(left);
            _doorCountdown.color = _doorCountdownBar.color = seconds <= CountdownRedSeconds ? SonarStyle.Red : color;
            if (seconds == _countdownShown) return;
            _countdownShown = seconds;
            _doorCountdown.text = SonarStyle.Caps(Strings.Format(StringKey.DoorCountdown, seconds));
        }

        // Each source sounds on its own beat: its sound, a flash, and a wave
        // from where it is that lights walls like the player's would.
        private void UpdateSources()
        {
            for (int i = 0; i < _level.Sources.Count; i++)
            {
                var source = _level.Sources[i];
                int count = source.CountAt(_levelTime);
                if (count <= _sourceCounts[i]) continue;
                _sourceCounts[i] = count;
                _sourceMarkers[i].Sound(source.Sound);
                var at = source.Position.ToUnity();
                if (_waves != null) _waves.EmitSource(at);
                RevealMarkers(at);
                SourceWaves++;
            }
        }

        // A timed door ticks three times before it opens, rings its bell
        // as it opens, and shuts again after "open" seconds (never on the
        // player standing in it).
        private void UpdateTimedDoors(Vec2 pos)
        {
            for (int d = 0; d < _level.Doors.Count; d++)
            {
                var door = _level.Doors[d];
                if (!door.Timed) continue;
                bool shouldOpen = door.OpenAt(_levelTime);

                // Seconds until the next opening (ticks at 3, 2, 1).
                float until = NextOpening(door, _levelTime) - _levelTime;
                int tick = Mathf.CeilToInt(until);
                if (!shouldOpen && tick >= 1 && tick <= 3 && tick != _doorTicks[d])
                {
                    _doorTicks[d] = tick;
                    _doorBells[d].Sound(SourceSound.Tick, 0.8f, flash: false);
                }

                if (shouldOpen && !_room.IsDoorOpen(d))
                {
                    _doorTicks[d] = -1;
                    _doorBells[d].Sound(SourceSound.Bell);
                    OpenDoor(d, true);
                    continue;
                }
                if (!shouldOpen && _room.IsDoorOpen(d))
                {
                    if (DistanceToLoop(door.Points, pos) <= _tuning.playerRadius + 0.02f) continue;
                    if (new Polygon(door.Points).Contains(pos)) continue;
                    OpenDoor(d, false);
                }
            }
        }

        // When a timed door next opens (beats so far = the next one's index).
        private static float NextOpening(LevelDoor door, float now) =>
            door.Offset + door.Every * Schedule.Count(now, door.Every, door.Offset);

        private static Vec2 Centroid(Vec2[] pts)
        {
            var sum = Vec2.Zero;
            foreach (var p in pts) sum = sum + p;
            return sum * (1f / pts.Length);
        }

        private void OpenDoor(int d, bool open)
        {
            if (_room.IsDoorOpen(d) == open) return;
            _room.SetDoorOpen(d, open);
            Play(open ? Sfx.DoorOpen : Sfx.DoorClose);
        }

        // --- Things that move: sliding walls, then hunters (the same order
        // as RoomBuilder's bodies). ---

        // A sliding wall held up by the player this long turns back, so it
        // can never shut them in for good.
        private const float PinnedSeconds = 0.5f;
        // A listening hunter at rest breathes this often, so it can be found.
        private const float BreathSeconds = 3f;
        private const float ChaseStepSeconds = 0.45f;
        // A woken sleeper runs.
        private const float RunStepSeconds = 0.28f;
        // A sliding wall scrapes (a red block buzzes) this often, and a small
        // light on it shows with each sound (Gor, 22 Dec).
        private const float SliderSoundSeconds = 1f;
        // Each sound lights that wall's own outline and nothing else (Gor,
        // 22 Dec: a wave through the room showed too much).
        private const float ScrapeLoudness = 0.6f;
        // How far from its edge that sound (and its light) carries. A red
        // block: 1.5 x the range at which a red wall shows (Gor, 22 Dec).
        private const float ScrapeRange = 6f;
        private const float BuzzRangeOfRedWall = 1.5f;

        private PathWalker[] _walkers = System.Array.Empty<PathWalker>();
        private float[] _pinnedFor;
        // Per hunter: its mind (null for one of another kind; a patrol has none).
        private NoiseChase[] _chases = System.Array.Empty<NoiseChase>();
        private SleeperMind[] _sleepers = System.Array.Empty<SleeperMind>();
        private SleeperView[] _sleeperViews;
        private SoundSourceMarker[] _bodySounds;
        private float[] _nextSound;

        public Vec2 MoverPosition(int mover) => _walkers[mover].Position;
        public Vec2 HunterPosition(int hunter) =>
            _chases[hunter] != null ? _chases[hunter].Position
            : _sleepers[hunter] != null ? _sleepers[hunter].Position : _walkers[_level.Movers.Count + hunter].Position;
        public bool HunterChasing(int hunter) => _chases[hunter] != null && _chases[hunter].Moving;
        public SleeperMind Sleeper(int hunter) => _sleepers[hunter];

        private void InitMoving(Transform listener)
        {
            int movers = _level.Movers.Count, hunters = _level.Hunters.Count, count = movers + hunters;
            if (count == 0) return;
            _walkers = new PathWalker[count];
            _pinnedFor = new float[movers];
            _chases = new NoiseChase[hunters];
            _sleepers = new SleeperMind[hunters];
            _sleeperViews = new SleeperView[hunters];
            _bodySounds = new SoundSourceMarker[count];
            _nextSound = new float[count];
            for (int b = 0; b < count; b++)
            {
                var body = Body(b);
                _walkers[b] = new PathWalker(body);
                _bodySounds[b] = SoundSourceMarker.Create(b < movers ? $"Mover_{b + 1}" : $"Hunter_{b - movers + 1}", _room.transform,
                    body.Stops[0], b < movers ? SliderSound(b) : SourceSound.Step, _room, _tuning, listener);
                if (b < movers) _bodySounds[b].RideOn(body, _room.BodyFirstSegment(b), SliderRange(b));
                _bodySounds[b].Carry(body.Stops[0], body.Radius);
                // Neighbours take turns instead of sounding at once.
                _nextSound[b] = b < movers ? 0.4f + SliderSoundSeconds * b / movers : 1f;
                if (b < movers) continue;
                int h = b - movers;
                var hunter = _level.Hunters[h];
                if (hunter.Kind == HunterKind.Sleeper)
                {
                    _sleepers[h] = new SleeperMind(hunter, _level);
                    _sleeperViews[h] = SleeperView.Create($"Sleeper_{h + 1}", _room.transform, hunter, _bodySounds[b]);
                }
                else if (hunter.Kind != HunterKind.Patrol)
                {
                    _chases[h] = new NoiseChase(hunter, _level, _tuning.playerRadius);
                }
            }
            if (_player != null) _player.MoveWorld = StepMoving;
        }

        private SourceSound SliderSound(int m) =>
            _level.Movers[m].Reflectivity is float r && !RevealGate.PassesReflectivity(r) ? SourceSound.Buzz : SourceSound.Scrape;

        private float SliderRange(int m) =>
            SliderSound(m) == SourceSound.Buzz ? BuzzRangeOfRedWall * _tuning.noEchoNearRadius : ScrapeRange;

        private LevelBody Body(int b) =>
            b < _level.Movers.Count ? (LevelBody)_level.Movers[b] : _level.Hunters[b - _level.Movers.Count];

        // One physics step of everything that moves. Returns the player's
        // position after any push.
        private Vec2 StepMoving(Vec2 player, float dt)
        {
            if (Completed || Dead) return player;
            for (int m = 0; m < _level.Movers.Count; m++) player = StepMover(m, player, dt);
            for (int h = 0; h < _level.Hunters.Count; h++)
            {
                if (_sleepers[h] != null) StepSleeper(h, player, dt);
                else StepHunter(h, dt);
            }
            return player;
        }

        private void SoundSlider(int m)
        {
            var sound = SliderSound(m);
            _bodySounds[m].Sound(sound, sound == SourceSound.Scrape ? ScrapeLoudness : 1f);
            if (_waves == null || _player == null) return;
            var player = ((Vector2)_player.transform.position).ToCore();
            if (_level.Movers[m].DistanceTo(MoverPosition(m), player) < SliderRange(m))
                _waves.OnSliderSounded?.Invoke(MoverPosition(m).ToUnity(), _room.BodyFirstSegment(m), _level.Movers[m].Shape.Length);
        }

        private Vec2 StepMover(int m, Vec2 player, float dt)
        {
            _nextSound[m] -= dt;
            if (_nextSound[m] <= 0f)
            {
                _nextSound[m] += SliderSoundSeconds;
                SoundSlider(m);
            }
            var mover = _level.Movers[m];
            var next = _walkers[m];
            next.Advance(dt);
            float reach = _tuning.playerRadius - 1e-3f;
            if (mover.Touches(next.Position, player, reach))
            {
                var pushed = PlayerMotion.Move(player, next.Position - _walkers[m].Position, _room.Segments.All, _tuning.playerRadius, out _);
                if (mover.Touches(next.Position, pushed, reach))
                {
                    // Pinned against something: never crush, never pass through.
                    _pinnedFor[m] += dt;
                    if (_pinnedFor[m] < PinnedSeconds) return player;
                    _pinnedFor[m] = 0f;
                    _walkers[m].Reverse();
                    return player;
                }
                player = pushed;
            }
            _pinnedFor[m] = 0f;
            bool arrived = next.Arrivals != _walkers[m].Arrivals;
            _walkers[m] = next;
            _room.MoveBody(m, next.Position);
            _bodySounds[m].Carry(next.Position, mover.Radius);
            // A soft thud at each end: its rhythm can be heard in the dark.
            if (arrived) _bodySounds[m].Sound(SourceSound.Step, 0.5f, flash: false);
            return player;
        }

        private void StepHunter(int h, float dt)
        {
            var hunter = _level.Hunters[h];
            int b = _level.Movers.Count + h;
            var chase = _chases[h];
            bool heard = false;
            if (chase != null)
            {
                int before = chase.Heard;
                chase.Advance(dt, _room.Segments.All, _room.BodyFirstSegment(b), hunter.Shape.Length, _room.IsDoorOpen);
                heard = chase.Heard != before;
            }
            else
            {
                _walkers[b].Advance(dt);
            }
            var at = HunterPosition(h);
            _room.MoveBody(b, at);
            _bodySounds[b].Carry(at, hunter.Radius);

            _nextSound[b] -= dt;
            if (heard)
            {
                _bodySounds[b].Sound(SourceSound.Growl, 1.4f); // it heard you
                _nextSound[b] = ChaseStepSeconds;
            }
            else if (_nextSound[b] <= 0f)
            {
                bool resting = chase != null && !chase.Moving;
                _bodySounds[b].Sound(resting ? SourceSound.Growl : SourceSound.Step, resting ? 0.5f : 1f);
                _nextSound[b] = resting ? BreathSeconds : chase != null ? ChaseStepSeconds : hunter.Every;
            }
        }

        private void StepSleeper(int h, Vec2 player, float dt)
        {
            var hunter = _level.Hunters[h];
            int b = _level.Movers.Count + h;
            var sleeper = _sleepers[h];
            int before = sleeper.Heard;
            sleeper.Advance(dt, player, _room.Segments.All, _room.BodyFirstSegment(b), hunter.Shape.Length, _room.IsDoorOpen);
            if (sleeper.Chasing)
            {
                _room.MoveBody(b, sleeper.Position);
                _bodySounds[b].Carry(sleeper.Position, hunter.Radius);
            }
            _sleeperViews[h].Show(sleeper);

            _nextSound[b] -= dt;
            if (sleeper.Heard != before)
            {
                // It stirs, louder each time; the last one wakes it.
                _bodySounds[b].Sound(SourceSound.Growl, sleeper.Awake ? 1.8f : 0.5f + 0.5f * sleeper.Heard / hunter.Wakes);
                _nextSound[b] = sleeper.Awake ? SleeperMind.RiseSeconds : BreathSeconds;
            }
            else if (_nextSound[b] <= 0f)
            {
                _bodySounds[b].Sound(sleeper.Awake ? SourceSound.Step : SourceSound.Snore, sleeper.Awake ? 1.2f : 0.7f);
                _nextSound[b] = sleeper.Awake ? RunStepSeconds : BreathSeconds;
            }
        }

        // The hunter touching the player, or -1.
        private int TouchedHunter(Vec2 pos)
        {
            for (int h = 0; h < _level.Hunters.Count; h++)
                if (_level.Hunters[h].Touches(HunterPosition(h), pos, _tuning.playerRadius + TouchMargin)) return h;
            return -1;
        }

        // The red segment the player touches (the closest one), or -1.
        private int TouchedRed(Vec2 pos)
        {
            float closest = _tuning.playerRadius + TouchMargin;
            int touched = -1;
            foreach (var seg in _room.Segments.All)
            {
                if (RevealGate.PassesReflectivity(seg.Reflectivity)) continue;
                float distance = LevelCheck.DistanceToSegment(pos, seg.A, seg.B);
                if (distance > closest) continue;
                closest = distance;
                touched = seg.Id;
            }
            return touched;
        }

        // Everything that moves stands still once the player is dead, so it
        // is shown where it hit them.
        private void ShowKiller(int segmentId)
        {
            if (_memory != null) _memory.ShowKiller(RedOutline.Of(_room.Segments.All, segmentId));
        }

        private void Die(LossReason reason)
        {
            Loss = reason;
            _diedAt = Time.unscaledTime;
            // Quiet like the pause menu (Gor, 23 Dec): no exit twinkle over the game-over screen.
            _exit.BeaconOn = false;
            if (_player != null) _player.enabled = false;
            if (_deathFlash != null) SonarStyle.FillScreen(_deathFlash.rectTransform);
            Play(Sfx.Death);
            Debug.Log($"Level {_level.Id} lost: {reason}");
        }

        private static float DistanceToLoop(Vec2[] loop, Vec2 p)
        {
            float best = float.MaxValue;
            for (int i = 0; i < loop.Length; i++)
                best = Mathf.Min(best, LevelCheck.DistanceToSegment(p, loop[i], loop[(i + 1) % loop.Length]));
            return best;
        }

        private enum Sfx { Pickup, Click, DoorOpen, DoorClose, Death }

        private static readonly System.Collections.Generic.Dictionary<Sfx, AudioClip> Clips = new System.Collections.Generic.Dictionary<Sfx, AudioClip>();

        private void Play(Sfx which)
        {
            if (_sfx == null) return;
            if (!Clips.TryGetValue(which, out var clip) || clip == null)
            {
                clip = BuildSfx(which);
                Clips[which] = clip;
            }
            _sfx.PlayOneShot(clip, which == Sfx.Death ? 0.7f : 0.5f);
        }

        // Small synthesized cues, so no audio files are needed.
        private static AudioClip BuildSfx(Sfx which)
        {
            const int rate = 44100;
            float seconds = which == Sfx.Death ? 0.9f : which == Sfx.Click ? 0.08f : 0.45f;
            int n = (int)(rate * seconds);
            var data = new float[n];
            var rng = new System.Random(7);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                float attack = Mathf.Clamp01(t * 300f);
                float v;
                switch (which)
                {
                    case Sfx.Pickup: // rising two-note sparkle
                        v = Mathf.Sin(2f * Mathf.PI * (t < 0.12f ? 1046.5f : 1568f) * t) * Mathf.Exp(-t * 7f);
                        break;
                    case Sfx.Click: // short tick
                        v = (float)(rng.NextDouble() * 2 - 1) * Mathf.Exp(-t * 80f);
                        break;
                    case Sfx.DoorOpen: // low slide going up
                        v = Mathf.Sin(2f * Mathf.PI * (110f + 220f * t) * t) * Mathf.Exp(-t * 4f);
                        break;
                    case Sfx.DoorClose: // low slide going down
                        v = Mathf.Sin(2f * Mathf.PI * (220f - 180f * t) * t) * Mathf.Exp(-t * 4f);
                        break;
                    default: // death: low buzzing fall
                        float f = 160f - 100f * t;
                        v = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * f * t)) * 0.5f * Mathf.Exp(-t * 2.5f);
                        break;
                }
                data[i] = attack * v;
            }
            var clip = AudioClip.Create("Sfx" + which, n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private void Complete()
        {
            Completed = true;
            _exit.BeaconOn = false;
            _player.enabled = false;
            int stars = _level.StarsFor(WavesUsed);
            LevelSession.RecordStars(_level.Id, stars);
            Debug.Log($"Level {_level.Id} complete: {WavesUsed} waves, {stars} stars");
            if (_uiRoot != null) ShowCompletePanel(stars);
        }

        // Game over (touched red): SIGNAL LOST / RED IS DEADLY over a dark
        // red panel, with TRY AGAIN and QUIT TO MENU.
        private void ShowGameOverPanel()
        {
            var panel = SonarStyle.MakePanel(_uiRoot, "GameOverPanel", SonarStyle.RedGround);
            BackdropBlur.AddTo(panel).Capture();
            var label = SonarStyle.MakeText(panel, "SignalLost", new Vector2(0.5f, 0.5f), new Vector2(0f, 140f), new Vector2(1200f, 50f));
            SonarStyle.Label(label, 30, SonarStyle.Red);
            label.text = SonarStyle.Caps(Strings.Get(StringKey.SignalLost));
            var title = SonarStyle.MakeText(panel, "Title", new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(1600f, 110f));
            SonarStyle.Title(title, 70, SonarStyle.Red);
            bool outOfWaves = Loss == LossReason.OutOfWaves;
            bool caught = Loss == LossReason.Caught;
            bool deadZone = Loss == LossReason.DeadZone;
            title.text = SonarStyle.Caps(Strings.Get(deadZone ? StringKey.DeadZone : outOfWaves ? StringKey.OutOfWaves : caught ? StringKey.Caught : StringKey.RedIsDeadly));
            int number = LevelSession.ForcedLevelId == null ? LevelSession.CurrentIndex + 1 : 0;
            var detail = SonarStyle.MakeText(panel, "Detail", new Vector2(0.5f, 0.5f), new Vector2(0f, -25f), new Vector2(1600f, 50f));
            SonarStyle.Label(detail, SonarStyle.LabelFontSize, SonarStyle.Muted);
            if (outOfWaves)
                detail.text = SonarStyle.Caps(Strings.Format(StringKey.OutOfWavesOnLevel, _level.WaveLimit, number));
            else if (deadZone)
                detail.text = SonarStyle.Caps(number > 0 ? Strings.Format(StringKey.DeadZoneOnLevel, number) : Strings.Get(StringKey.DeadZoneDetail));
            else if (caught)
                detail.text = SonarStyle.Caps(number > 0 ? Strings.Format(StringKey.CaughtOnLevel, number) : Strings.Get(StringKey.CaughtDetail));
            else
                detail.text = SonarStyle.Caps(number > 0 ? Strings.Format(StringKey.TouchedRedOnLevel, number) : Strings.Get(StringKey.TouchedRed));

            var retry = CloneButton(_pause.resumeButton, panel);
            SonarStyle.StyleButton(retry, SonarStyle.Kind.Danger, Strings.Get(StringKey.TryAgain), 455f, new Vector2(-243.5f, -160f));
            retry.onClick.AddListener(Reload);
            var menu = CloneButton(_pause.resumeButton, panel);
            SonarStyle.StyleButton(menu, SonarStyle.Kind.Secondary, Strings.Get(StringKey.PauseQuit), 455f, new Vector2(243.5f, -160f));
            menu.onClick.AddListener(ToMenu);
            SonarStyle.BackArrow(panel, ToMenu);
        }

        // Level complete: level name, LEVEL COMPLETE, stars, waves used and
        // the three-star target, then NEXT LEVEL / RETRY / MENU.
        private void ShowCompletePanel(int stars)
        {
            var rect = SonarStyle.MakePanel(_uiRoot, "LevelCompletePanel", SonarStyle.Overlay);
            BackdropBlur.AddTo(rect).Capture();
            bool last = LevelSession.IsLast;
            int number = LevelSession.ForcedLevelId == null ? LevelSession.CurrentIndex + 1 : 0;

            var name = SonarStyle.MakeText(rect, "LevelName", new Vector2(0.5f, 0.5f), new Vector2(0f, 200f), new Vector2(1600f, 50f));
            SonarStyle.Label(name, SonarStyle.LabelFontSize, SonarStyle.Muted);
            name.text = SonarStyle.Caps(number > 0 ? Strings.Format(StringKey.HudLevel, number, _level.Name) : _level.Name);
            var title = SonarStyle.MakeText(rect, "Title", new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(1700f, 110f));
            SonarStyle.Title(title, 64, SonarStyle.Ink);
            title.text = SonarStyle.Caps(Strings.Get(last ? StringKey.AllLevelsComplete : StringKey.LevelComplete));

            SonarStyle.Stars(rect, new Vector2(0f, 20f), stars, 92f, 132f);

            var waves = SonarStyle.MakeText(rect, "Waves", new Vector2(0.5f, 0.5f), new Vector2(-30f, -75f), new Vector2(700f, 50f), TextAnchor.MiddleRight);
            SonarStyle.Label(waves, SonarStyle.LabelFontSize, SonarStyle.Ink);
            waves.text = SonarStyle.Caps(Strings.Format(StringKey.WavesUsed, WavesUsed));
            var target = SonarStyle.MakeText(rect, "ThreeStarTarget", new Vector2(0.5f, 0.5f), new Vector2(30f, -75f), new Vector2(700f, 50f), TextAnchor.MiddleLeft);
            SonarStyle.Label(target, SonarStyle.LabelFontSize, SonarStyle.Muted);
            target.text = SonarStyle.Caps(Strings.Format(StringKey.ThreeStarsAt, _level.ThreeStarWaves));

            if (_pause == null || _pause.resumeButton == null) return;
            const float y = -190f;
            var next = CloneButton(_pause.resumeButton, rect);
            // After the last level the player has: MORE LEVELS opens the
            // popup (PackOfferPanel); a downloaded pack plays from its first level.
            bool offerMore = last && LevelSession.ForcedLevelId == null;
            SonarStyle.StyleButton(next, SonarStyle.Kind.Primary, Strings.Get(offerMore ? StringKey.MoreLevels : StringKey.NextLevel), 455f, new Vector2(-282f, y));
            next.onClick.AddListener(() =>
            {
                if (LevelSession.ForcedLevelId != null)
                {
                    LevelSession.ForcedLevelId = LevelSession.NextForced(LevelSession.ForcedLevelId);
                    Reload();
                }
                // Asked again on every tap: MORE LEVELS may have added levels.
                else if (LevelSession.IsLast) ShowMoreLevels(next, rect);
                else PlayNext(next, rect);
            });
            if (!last && LevelSession.ForcedLevelId == null)
            {
                if (LevelSession.NeedsStars(LevelSession.CurrentIndex + 1)) StarPopup.Mark(next, rect, LevelSession.CurrentIndex + 1);
                else MarkIfAd(next, rect);
            }
            var retry = CloneButton(_pause.resumeButton, rect);
            SonarStyle.StyleButton(retry, SonarStyle.Kind.Secondary, Strings.Get(StringKey.Retry), 300f, new Vector2(128f, y));
            retry.onClick.AddListener(Reload);
            var menu = CloneButton(_pause.resumeButton, rect);
            SonarStyle.StyleButton(menu, SonarStyle.Kind.Plain, Strings.Get(StringKey.Menu), 200f, new Vector2(410f, y));
            menu.onClick.AddListener(ToMenu);
            SonarStyle.BackArrow(rect, ToMenu);
        }

        // The next level, or first its ad when it starts ten levels that need one.
        private void PlayNext(Button button, RectTransform panel)
        {
            if (LevelSession.NeedsStars(LevelSession.CurrentIndex + 1))
            {
                StarPopup.Show(panel, button, LevelSession.CurrentIndex + 1, GameBootstrap.ShowLevels);
                return;
            }
            if (LevelUnlocks.IsLevelOpen(LevelSession.CurrentIndex + 1))
            {
                PlayNow(button, panel);
                return;
            }
            MarkIfAd(button, panel);
            _nextAd.Watch();
        }

        private BlockAd _nextAd;

        // NEXT LEVEL says it plays an ad before the player taps it.
        private void MarkIfAd(Button button, RectTransform panel)
        {
            int index = LevelSession.CurrentIndex + 1;
            if (_nextAd == null && !LevelUnlocks.IsLevelOpen(index))
                _nextAd = BlockAd.Mark(button, panel, LevelBlocks.Of(index), () => PlayNow(button, panel));
        }

        private static void PlayNow(Button button, RectTransform panel) => OfflinePlay.Start(LevelSession.CurrentIndex + 1, panel, button, () =>
        {
            LevelSession.CurrentIndex++;
            Reload();
        });

        // New levels were just downloaded: play on, or show that the next tap plays an ad.
        private void PlayOrMark(Button button, RectTransform panel, bool play)
        {
            var label = button.GetComponentInChildren<Text>(true);
            if (label != null) label.text = SonarStyle.Caps(Strings.Get(StringKey.NextLevel));
            if (!LevelUnlocks.IsLevelOpen(LevelSession.CurrentIndex + 1)) MarkIfAd(button, panel);
            else if (play) PlayNow(button, panel);
        }

        // The popup. If the player closed it while the levels were
        // downloading, the button only changes to NEXT LEVEL.
        private void ShowMoreLevels(Button button, RectTransform panel) =>
            PackOfferPanel.Show(panel, button, (_, open) =>
            {
                if (button != null) PlayOrMark(button, panel, open);
            });

        private static void ToMenu()
        {
            GameBootstrap.ShowMenu();
        }

        private static void Reload()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        private void RefreshCounter()
        {
            if (_waveCounter != null)
            {
                if (_level.HasWaveLimit)
                {
                    _waveCounter.text = Strings.Format(StringKey.WaveCounterLimit, WavesUsed, _level.WaveLimit);
                    // Red for the last two waves.
                    _waveCounter.color = Boss.WavesLeft(WavesUsed, _level.WaveLimit) <= 2 ? SonarStyle.Red : SonarStyle.Echo;
                }
                else
                {
                    _waveCounter.text = Strings.Format(StringKey.WaveCounter, WavesUsed);
                }
            }
            if (_keyIcons != null)
                for (int i = 0; i < _keyIcons.Length; i++) SetAlpha(_keyIcons[i], _keyTaken[i] ? 1f : KeyIconFaint);
        }

        private static void SetAlpha(Graphic text, float a)
        {
            if (text == null) return;
            var c = text.color;
            text.color = new Color(c.r, c.g, c.b, a);
        }

        // Same trick as SoundChoiceButton: copy an existing menu button,
        // drop its actions; the caller styles and places it.
        private static Button CloneButton(Button template, Transform parent)
        {
            var go = Instantiate(template.gameObject, parent, false);
            var button = go.GetComponent<Button>();
            button.onClick.RemoveAllListeners();
            return button;
        }
    }
}
