using System;
using System.Collections.Generic;

namespace EchoLocation.Core
{
    // Keeps the echoes of many near walls as loud as one near wall (Gor, 25
    // Dec: near many walls the echoes hurt and no longer sounded like the
    // chosen sound). Every wall answers with the same clip, so echoes that
    // arrive together add up: 16 of them were far louder than the speaker can
    // play, which cuts the wave off into a harsh buzz. Here all that sounds at
    // once, the player's own call too, shares one loudness.
    //
    // Echoes that arrive together keep their sizes next to each other, so the
    // nearest wall still leads. One that arrives while an earlier one is still
    // loud gets what is left; once that has faded, it is as loud as ever.
    public sealed class EchoMix
    {
        // As loud as one echo of a wall right beside the player.
        public const float Loudest = 1f;
        // Too quiet to hear among the others: not worth a voice.
        public const float Silent = 0.02f;
        private const float StepSeconds = 0.01f;

        private struct Sounding
        {
            public float At;
            public float Volume;
        }

        private readonly List<Sounding> _sounding = new List<Sounding>();
        private float[] _fade = { 1f };

        // How the chosen clip dies away: for each hundredth of a second, the
        // loudest moment still to come, next to its loudest of all.
        public void SetClip(float[] clip, int sampleRate)
        {
            int step = Math.Max(1, (int)(sampleRate * StepSeconds));
            var fade = new float[clip.Length / step + 1];
            float peak = 0f;
            for (int i = clip.Length - 1; i >= 0; i--)
            {
                peak = MathF.Max(peak, MathF.Abs(clip[i]));
                if (i % step == 0) fade[i / step] = peak;
            }
            if (peak > 0f)
                for (int i = 0; i < fade.Length; i++) fade[i] /= peak;
            _fade = fade;
            _sounding.Clear();
        }

        // The player's own call, which plays at its own volume.
        public void Add(float now, float volume) => _sounding.Add(new Sounding { At = now, Volume = volume });

        // Everything sounding now, if all of it peaked together.
        public float LoudnessAt(float now)
        {
            float sum = 0f;
            for (int i = _sounding.Count - 1; i >= 0; i--)
            {
                int step = (int)((now - _sounding[i].At) / StepSeconds);
                if (step >= _fade.Length || step < 0) _sounding.RemoveAt(i);
                else sum += _sounding[i].Volume * _fade[step];
            }
            return sum;
        }

        // The echoes that start now, turned down in place to what there is room for.
        public void Fit(float now, List<float> volumes)
        {
            float sum = 0f, power = 0f;
            foreach (float v in volumes)
            {
                sum += v;
                power += v * v;
            }
            if (sum <= 0f) return;
            // Several walls at once are a little louder than one, not that many times.
            float room = MathF.Max(0f, Loudest - LoudnessAt(now));
            float gain = MathF.Min(MathF.Sqrt(power), room) / sum;
            for (int i = 0; i < volumes.Count; i++)
            {
                volumes[i] *= gain;
                if (volumes[i] >= Silent) Add(now, volumes[i]);
                else volumes[i] = 0f;
            }
        }
    }
}
