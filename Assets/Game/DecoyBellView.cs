using UnityEngine;
using EchoLocation.Core;

namespace EchoLocation.Game
{
    // How a decoy bell looks and sounds (Gor, 24 Dec): a small gold bell,
    // dark until a wave reaches it, like a key. Touched, it stays lit and
    // counts 3, 2, 1 with a tick each; then it rings and gold rings go out.
    // They light no walls: the bell calls hunters, it doesn't show the room.
    // LevelRunner runs its clock.
    public class DecoyBellView : MonoBehaviour
    {
        private const float Size = 0.5f;
        private const int Rings = 3;
        private const float RingGapSeconds = 0.3f;

        private FloorMarker _marker;
        private SoundSourceMarker _voice;
        private TextMesh _number;
        private readonly ExitWaves[] _waves = new ExitWaves[Rings];
        private int _count;
        private int _ringsLeft;
        private float _nextRingAt;

        // The number over the bell now, 0 when there is none (tests).
        public int Count => _count;

        public static DecoyBellView Create(string name, Transform parent, LevelBell bell, RoomBuilder room, TuningAsset tuning,
            Transform listener, WaveRendererGpu playerWaves)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = Vector3.zero;
            var view = go.AddComponent<DecoyBellView>();
            var gold = SoundSourceMarker.ColourOf(SourceSound.Bell);
            view._marker = FloorMarker.Create("Bell", go.transform, bell.Position, Size, gold, diamond: false, chimePitch: 1f, tuning, room,
                ProceduralSprites.BellIcon());
            view._voice = SoundSourceMarker.Create("Voice", go.transform, bell.Position, SourceSound.Bell, room, tuning, listener);
            for (int i = 0; i < Rings; i++)
                view._waves[i] = ExitWaves.Create($"Ring_{i + 1}", go.transform, bell.Position, gold, 1f, room, tuning, playerWaves);

            var number = new GameObject("Number");
            number.transform.SetParent(go.transform, false);
            number.transform.position = bell.Position.ToUnity() + new Vector2(0f, Size * 0.5f + 0.3f);
            var renderer = number.AddComponent<MeshRenderer>();
            view._number = number.AddComponent<TextMesh>();
            view._number.font = SonarStyle.Mono;
            view._number.fontSize = 64;
            view._number.characterSize = 0.07f;
            view._number.anchor = TextAnchor.MiddleCenter;
            view._number.color = gold;
            if (SonarStyle.Mono != null) renderer.sharedMaterial = SonarStyle.Mono.material;
            renderer.sortingOrder = 11;
            return view;
        }

        public void OnWave(Vector2 origin) => _marker.OnWave(origin);

        public void Show(in BellClock clock, bool rang)
        {
            if (clock.Count != _count)
            {
                _count = clock.Count;
                _marker.ForceLit = _count > 0;
                _number.text = _count > 0 ? _count.ToString() : "";
                if (_count > 0) _voice.Sound(SourceSound.Tick, 0.9f, flash: false);
            }
            if (rang)
            {
                _voice.Sound(SourceSound.Bell, 1.6f);
                _ringsLeft = Rings;
                _nextRingAt = Time.time;
            }
            if (_ringsLeft == 0 || Time.time < _nextRingAt) return;
            var wave = _waves[Rings - _ringsLeft];
            if (wave != null) wave.Emit();
            _ringsLeft--;
            _nextRingAt += RingGapSeconds;
        }
    }
}
