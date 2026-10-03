using System;
using System.Collections.Generic;
using Game.Feedback;
using NUnit.Framework;

namespace Game.Tests.FeedbackTests
{
    public class AudioMathTests
    {
        // FeedbackSettings 기본값(메이저 펜타토닉, 기준 −7반음, 콤보 4도수, 0.5~2.5배)
        private static readonly int[] Pentatonic = { 0, 2, 4, 7, 9 };
        private const float BaseSemitone = -7f;
        private const int ComboMaxSteps = 4;
        private const float MinPitch = 0.5f;
        private const float MaxPitch = 2.5f;

        private static float Pitch(int level, int combo) =>
            AudioMath.MergePitch(level, combo, Pentatonic, BaseSemitone, ComboMaxSteps, MinPitch, MaxPitch);

        private static float Expected(float semitones) => (float)Math.Pow(2.0, semitones / 12.0);

        [Test]
        public void SemitonesToPitch_ZeroTwelveMinusTwelve_ReturnsOneTwoHalf()
        {
            Assert.That(AudioMath.SemitonesToPitch(0f), Is.EqualTo(1f).Within(1e-6f));
            Assert.That(AudioMath.SemitonesToPitch(12f), Is.EqualTo(2f).Within(1e-6f));
            Assert.That(AudioMath.SemitonesToPitch(-12f), Is.EqualTo(0.5f).Within(1e-6f));
            Assert.That(AudioMath.SemitonesToPitch(7f), Is.EqualTo(1.4983f).Within(1e-4f), "완전5도");
        }

        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        [TestCase(float.NegativeInfinity)]
        [TestCase(3000f)]
        [TestCase(-3000f)]
        public void SemitonesToPitch_NonFiniteOrTooFar_ThrowsArgumentOutOfRange(float semitones)
        {
            Assert.That(() => AudioMath.SemitonesToPitch(semitones), Throws.TypeOf<ArgumentOutOfRangeException>());
        }

        [Test]
        public void LinearToDecibel_OneAndHalf_ReturnsZeroAndAboutMinusSix()
        {
            Assert.That(AudioMath.LinearToDecibel(1f), Is.EqualTo(0f).Within(1e-4f));
            Assert.That(AudioMath.LinearToDecibel(0.5f), Is.EqualTo(-6.0206f).Within(1e-3f));
        }

        [TestCase(0f)]
        [TestCase(0.0001f)]
        [TestCase(-1f)]
        public void LinearToDecibel_Zero_ReturnsFloor(float linear)
        {
            Assert.That(AudioMath.LinearToDecibel(linear), Is.EqualTo(AudioMath.MinDecibel));
        }

        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        [TestCase(float.NegativeInfinity)]
        public void LinearToDecibel_NonFinite_ThrowsArgumentOutOfRange(float linear)
        {
            Assert.That(() => AudioMath.LinearToDecibel(linear), Throws.TypeOf<ArgumentOutOfRangeException>());
        }

        [Test]
        public void ScaleSemitones_BeyondScaleLength_AddsOctave()
        {
            Assert.That(AudioMath.ScaleSemitones(0, Pentatonic), Is.EqualTo(0));
            Assert.That(AudioMath.ScaleSemitones(4, Pentatonic), Is.EqualTo(9));
            Assert.That(AudioMath.ScaleSemitones(5, Pentatonic), Is.EqualTo(12), "한 바퀴 = 한 옥타브 위 0");
            Assert.That(AudioMath.ScaleSemitones(7, Pentatonic), Is.EqualTo(16));
            Assert.That(AudioMath.ScaleSemitones(11, Pentatonic), Is.EqualTo(26), "두 바퀴 = 두 옥타브 위 2");
        }

        [Test]
        public void ScaleSemitones_EmptyScale_ThrowsArgumentException()
        {
            var empty = new List<int>();

            Assert.That(() => AudioMath.ScaleSemitones(0, empty), Throws.TypeOf<ArgumentException>());
            Assert.That(() => AudioMath.MergePitch(2, 1, empty, BaseSemitone, ComboMaxSteps, MinPitch, MaxPitch), Throws.TypeOf<ArgumentException>());
            Assert.That(() => AudioMath.ScaleSemitones(0, null), Throws.TypeOf<ArgumentNullException>());
        }

        [Test]
        public void ScaleSemitones_NegativeDegree_ThrowsArgumentOutOfRange()
        {
            Assert.That(() => AudioMath.ScaleSemitones(-1, Pentatonic), Throws.TypeOf<ArgumentOutOfRangeException>());
        }

        [Test]
        public void MergePitch_HigherLevel_IsHigherPitch()
        {
            Assert.That(Pitch(1, 1), Is.EqualTo(Expected(-7f)).Within(1e-5f), "레벨 1도 기준 음(도수 하한 0)");
            Assert.That(Pitch(2, 1), Is.EqualTo(Expected(-7f)).Within(1e-5f), "레벨 2 = 기준 음(도수 0)");
            Assert.That(Pitch(7, 1), Is.EqualTo(Expected(5f)).Within(1e-5f), "레벨 7 = 도수 5(옥타브 위 0) → −7 + 12");

            for (int level = 3; level <= 7; level++)
                Assert.That(Pitch(level, 1), Is.GreaterThan(Pitch(level - 1, 1)), $"레벨 {level - 1} → {level}");
        }

        [Test]
        public void MergePitch_HigherCombo_IsHigherPitch()
        {
            Assert.That(Pitch(2, 0), Is.EqualTo(Pitch(2, 1)), "콤보 0·1은 같은 기준 음");
            Assert.That(Pitch(2, 2), Is.EqualTo(Expected(-5f)).Within(1e-5f), "콤보 2 = 도수 1");

            for (int combo = 2; combo <= 1 + ComboMaxSteps; combo++)
                Assert.That(Pitch(2, combo), Is.GreaterThan(Pitch(2, combo - 1)), $"콤보 {combo - 1} → {combo}");
        }

        [Test]
        public void MergePitch_ComboAboveMaxSteps_StopsRising()
        {
            float capped = Pitch(3, 1 + ComboMaxSteps);

            Assert.That(Pitch(3, 2 + ComboMaxSteps), Is.EqualTo(capped));
            Assert.That(Pitch(3, 100), Is.EqualTo(capped));
            Assert.That(Pitch(7, 100), Is.EqualTo(Expected(14f)).Within(1e-5f), "기본값 최고음: 레벨 7 + 콤보 5↑ = 도수 9 → −7 + 21");
        }

        [Test]
        public void MergePitch_ExtremeInput_ClampedToMinMax()
        {
            Assert.That(Pitch(1000, 1000), Is.EqualTo(MaxPitch));
            Assert.That(Pitch(int.MaxValue, int.MaxValue), Is.EqualTo(MaxPitch), "int 끝값에서도 넘치지 않음");
            Assert.That(AudioMath.MergePitch(int.MaxValue, int.MaxValue, Pentatonic, BaseSemitone, int.MaxValue, MinPitch, MaxPitch), Is.EqualTo(MaxPitch));
            Assert.That(AudioMath.MergePitch(2, 1, Pentatonic, -100f, ComboMaxSteps, MinPitch, MaxPitch), Is.EqualTo(MinPitch));
            Assert.That(AudioMath.MergePitch(2, 1, Pentatonic, 0f, ComboMaxSteps, 1.2f, 1.2f), Is.EqualTo(1.2f), "min = max면 그 값");
        }

        [TestCase(0)]
        [TestCase(-1)]
        [TestCase(int.MinValue)]
        public void MergePitch_LevelBelowOne_ThrowsArgumentException(int level)
        {
            Assert.That(() => Pitch(level, 1), Throws.TypeOf<ArgumentOutOfRangeException>());
        }

        [TestCase(-1, BaseSemitone, ComboMaxSteps, MinPitch, MaxPitch)]
        [TestCase(1, float.NaN, ComboMaxSteps, MinPitch, MaxPitch)]
        [TestCase(1, float.PositiveInfinity, ComboMaxSteps, MinPitch, MaxPitch)]
        [TestCase(1, BaseSemitone, -1, MinPitch, MaxPitch)]
        [TestCase(1, BaseSemitone, ComboMaxSteps, 0f, MaxPitch)]
        [TestCase(1, BaseSemitone, ComboMaxSteps, float.NaN, MaxPitch)]
        [TestCase(1, BaseSemitone, ComboMaxSteps, MinPitch, float.PositiveInfinity)]
        [TestCase(1, BaseSemitone, ComboMaxSteps, MinPitch, -1f)]
        [TestCase(1, BaseSemitone, ComboMaxSteps, 2f, 1f)]
        public void MergePitch_InvalidArguments_ThrowsArgumentOutOfRange(int combo, float baseSemitone, int comboMaxSteps, float minPitch, float maxPitch)
        {
            Assert.That(() => AudioMath.MergePitch(2, combo, Pentatonic, baseSemitone, comboMaxSteps, minPitch, maxPitch), Throws.TypeOf<ArgumentOutOfRangeException>());
        }

        [Test]
        public void ComboForBatch_SingleMerge_ReturnsLatest()
        {
            Assert.That(AudioMath.ComboForBatch(1, 1, 0), Is.EqualTo(1));
            Assert.That(AudioMath.ComboForBatch(7, 1, 0), Is.EqualTo(7));
        }

        [Test]
        public void ComboForBatch_ThreeMerges_ReturnsConsecutiveEndingAtLatest()
        {
            Assert.That(AudioMath.ComboForBatch(5, 3, 0), Is.EqualTo(3));
            Assert.That(AudioMath.ComboForBatch(5, 3, 1), Is.EqualTo(4));
            Assert.That(AudioMath.ComboForBatch(5, 3, 2), Is.EqualTo(5));
        }

        [Test]
        public void ComboForBatch_BatchLargerThanCombo_ClampsToOne()
        {
            Assert.That(AudioMath.ComboForBatch(2, 3, 0), Is.EqualTo(1));
            Assert.That(AudioMath.ComboForBatch(2, 3, 1), Is.EqualTo(1));
            Assert.That(AudioMath.ComboForBatch(2, 3, 2), Is.EqualTo(2));
            Assert.That(AudioMath.ComboForBatch(0, 2, 1), Is.EqualTo(1), "ComboChanged 없이 Merged만(개인 씬)");
        }

        [TestCase(-1, 1, 0)]
        [TestCase(3, 0, 0)]
        [TestCase(3, 2, -1)]
        [TestCase(3, 2, 2)]
        public void ComboForBatch_InvalidArguments_ThrowsArgumentOutOfRange(int latestCombo, int batchCount, int index)
        {
            Assert.That(() => AudioMath.ComboForBatch(latestCombo, batchCount, index), Throws.TypeOf<ArgumentOutOfRangeException>());
        }
    }
}
