using System.Collections.Generic;
using NUnit.Framework;
using EchoLocation.Core;

namespace EchoLocation.Tests
{
    // Gor, 25 Dec: near many walls the echoes hurt, because each one played
    // at full volume on top of the others.
    public class EchoMixTests
    {
        private const int Rate = 44100;

        private static EchoMix Mix(EchoSound sound)
        {
            var mix = new EchoMix();
            mix.SetClip(EchoSounds.Echo(sound, Rate), Rate);
            return mix;
        }

        private static float[] Fit(EchoMix mix, float now, params float[] volumes)
        {
            var list = new List<float>(volumes);
            mix.Fit(now, list);
            return list.ToArray();
        }

        [Test]
        public void OneWall_KeepsItsOwnVolume([Values] EchoSound sound)
        {
            Assert.AreEqual(0.7f, Fit(Mix(sound), 0f, 0.7f)[0], 1e-4f);
        }

        [Test]
        public void ManyWalls_TogetherOrOneAfterAnother_StayWithinOne([Values] EchoSound sound)
        {
            var mix = Mix(sound);
            mix.Add(0f, 0.8f);
            for (int frame = 6; frame < 60; frame++)
            {
                float now = frame / 60f;
                Fit(mix, now, 1f, 0.9f, 0.8f, 0.7f);
                Assert.LessOrEqual(mix.LoudnessAt(now), EchoMix.Loudest + 0.001f, $"at {now:F2} s");
            }
        }

        [Test]
        public void WallsTogether_KeepTheirOrder()
        {
            var v = Fit(Mix(EchoSound.WaterDrop), 0f, 1f, 0.5f, 0.25f);
            Assert.AreEqual(0.5f, v[1] / v[0], 1e-3f);
            Assert.AreEqual(0.25f, v[2] / v[0], 1e-3f);
        }

        [Test]
        public void ALaterWall_IsAsLoudAsEver_OnceTheFirstHasFaded([Values] EchoSound sound)
        {
            var mix = Mix(sound);
            Fit(mix, 0f, 1f);
            Assert.Less(Fit(mix, 0.02f, 0.6f)[0], 0.6f, "the first is still loud");
            Assert.AreEqual(0.6f, Fit(mix, 3f, 0.6f)[0], 1e-3f);
        }

        [Test]
        public void NothingToHear_StaysSilent()
        {
            CollectionAssert.AreEqual(new[] { 0f, 0f }, Fit(Mix(EchoSound.Sonar), 0f, 0f, 0f));
        }
    }
}
