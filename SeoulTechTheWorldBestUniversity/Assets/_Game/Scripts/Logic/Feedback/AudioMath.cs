using System;
using System.Collections.Generic;

namespace Game.Feedback
{
    /// <summary>
    /// 소리 계산 순수 함수(Mathf 대신 System.Math). 믹서 볼륨용 dB 변환(T22)과 머지음 음정·음계·콤보 배정(T23).
    /// </summary>
    public static class AudioMath
    {
        /// <summary>이 값 이하의 선형 볼륨은 무음(MinDecibel)으로 본다.</summary>
        public const float MinLinear = 0.0001f;

        /// <summary>무음 dB(AudioMixer 볼륨 하한).</summary>
        public const float MinDecibel = -80f;

        /// <summary>한 옥타브의 반음 수. 음계 도수가 음계 길이를 한 바퀴 넘을 때마다 더한다.</summary>
        public const int OctaveSemitones = 12;

        /// <summary>반음 → 피치 배율 2^(semitones/12). 0 = 1배, +12 = 2배, −12 = 0.5배.</summary>
        /// <exception cref="ArgumentOutOfRangeException">semitones가 NaN·무한대이거나, 너무 멀어 결과가 float 범위를 벗어남(0 또는 무한대)</exception>
        public static float SemitonesToPitch(float semitones)
        {
            if (float.IsNaN(semitones) || float.IsInfinity(semitones))
                throw new ArgumentOutOfRangeException(nameof(semitones), semitones, "semitones는 유한한 값이어야 합니다.");

            float pitch = (float)Math.Pow(2.0, semitones / (double)OctaveSemitones);
            if (pitch <= 0f || float.IsInfinity(pitch))
                throw new ArgumentOutOfRangeException(nameof(semitones), semitones, "피치가 float 범위를 벗어납니다(반음이 너무 멂).");
            return pitch;
        }

        /// <summary>선형 볼륨(0~1) → dB(20·log10). MinLinear 이하는 MinDecibel.</summary>
        /// <exception cref="ArgumentOutOfRangeException">linear가 NaN·무한대</exception>
        public static float LinearToDecibel(float linear)
        {
            if (float.IsNaN(linear) || float.IsInfinity(linear))
                throw new ArgumentOutOfRangeException(nameof(linear), linear, "linear는 유한한 값이어야 합니다.");
            if (linear <= MinLinear)
                return MinDecibel;
            return (float)(20.0 * Math.Log10(linear));
        }

        /// <summary>
        /// 음계 도수 → 반음. 도수가 음계 길이를 넘으면 한 바퀴마다 OctaveSemitones(한 옥타브)를 더한다.
        /// 예: {0, 2, 4, 7, 9}에서 도수 4 = 9, 도수 5 = 12, 도수 7 = 16.
        /// </summary>
        /// <exception cref="ArgumentNullException">scale이 null</exception>
        /// <exception cref="ArgumentException">scale이 비어 있음</exception>
        /// <exception cref="ArgumentOutOfRangeException">degree가 음수이거나 결과가 int 범위를 벗어남</exception>
        public static int ScaleSemitones(int degree, IReadOnlyList<int> scale)
        {
            CheckScale(scale);
            if (degree < 0)
                throw new ArgumentOutOfRangeException(nameof(degree), degree, "degree는 0 이상이어야 합니다.");

            long semitones = ScaleSemitonesLong(degree, scale);
            if (semitones < int.MinValue || semitones > int.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(degree), degree, "결과 반음이 int 범위를 벗어납니다.");
            return (int)semitones;
        }

        /// <summary>
        /// 머지음 피치 배율. 도수 = max(0, level − 2) + min(max(0, combo − 1), comboMaxSteps),
        /// 반음 = baseSemitone + ScaleSemitones(도수, scale), 피치 = 2^(반음/12)을 [minPitch, maxPitch]로 자른다.
        /// 레벨 2·콤보 1 이하가 기준 음(도수 0)이고, 콤보는 comboMaxSteps 도수까지만 올린다.
        /// 레벨·콤보가 아무리 커도 넘치지 않고 maxPitch에서 멈춘다.
        /// </summary>
        /// <exception cref="ArgumentNullException">scale이 null</exception>
        /// <exception cref="ArgumentException">scale이 비어 있음</exception>
        /// <exception cref="ArgumentOutOfRangeException">
        /// level &lt; 1, combo 음수, comboMaxSteps 음수, baseSemitone이 NaN·무한대,
        /// minPitch·maxPitch가 0 이하·NaN·무한대, minPitch &gt; maxPitch
        /// </exception>
        public static float MergePitch(int level, int combo, IReadOnlyList<int> scale, float baseSemitone, int comboMaxSteps, float minPitch, float maxPitch)
        {
            if (level < 1)
                throw new ArgumentOutOfRangeException(nameof(level), level, "level은 1 이상이어야 합니다.");
            if (combo < 0)
                throw new ArgumentOutOfRangeException(nameof(combo), combo, "combo는 0 이상이어야 합니다.");
            CheckScale(scale);
            if (float.IsNaN(baseSemitone) || float.IsInfinity(baseSemitone))
                throw new ArgumentOutOfRangeException(nameof(baseSemitone), baseSemitone, "baseSemitone은 유한한 값이어야 합니다.");
            if (comboMaxSteps < 0)
                throw new ArgumentOutOfRangeException(nameof(comboMaxSteps), comboMaxSteps, "comboMaxSteps는 0 이상이어야 합니다.");
            if (!(minPitch > 0f) || float.IsInfinity(minPitch))
                throw new ArgumentOutOfRangeException(nameof(minPitch), minPitch, "minPitch는 0보다 큰 유한한 값이어야 합니다.");
            if (!(maxPitch > 0f) || float.IsInfinity(maxPitch))
                throw new ArgumentOutOfRangeException(nameof(maxPitch), maxPitch, "maxPitch는 0보다 큰 유한한 값이어야 합니다.");
            if (minPitch > maxPitch)
                throw new ArgumentOutOfRangeException(nameof(minPitch), minPitch, $"minPitch는 maxPitch({maxPitch}) 이하여야 합니다.");

            // int 끝값(레벨·콤보·comboMaxSteps가 int.MaxValue)에서도 넘치지 않게 도수는 long, 반음·피치는 double로 계산한다.
            long degree = Math.Max(0L, level - 2L) + Math.Min(Math.Max(0L, combo - 1L), comboMaxSteps);
            double semitones = baseSemitone + (double)ScaleSemitonesLong(degree, scale);
            double pitch = Math.Pow(2.0, semitones / OctaveSemitones);
            return (float)Math.Min(maxPitch, Math.Max(minPitch, pitch));
        }

        /// <summary>
        /// 같은 프레임 병합 batchCount건 중 index번째(발생 순)의 콤보. 프레임이 끝난 뒤의 최신 콤보에서 거꾸로 1씩 배정한다(최소 1).
        /// 예: 최신 5, 3건 → 3, 4, 5. 프레임 끝 값만 쓰므로 Merged·ComboChanged 발행 순서와 무관하다.
        /// latestCombo가 batchCount보다 작으면(배치 도중 콤보가 새로 시작됨, 개인 씬처럼 ComboChanged가 없음) 앞쪽 병합은 1.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">latestCombo 음수, batchCount ≤ 0, index가 0 ~ batchCount − 1 밖</exception>
        public static int ComboForBatch(int latestCombo, int batchCount, int index)
        {
            if (latestCombo < 0)
                throw new ArgumentOutOfRangeException(nameof(latestCombo), latestCombo, "latestCombo는 0 이상이어야 합니다.");
            if (batchCount <= 0)
                throw new ArgumentOutOfRangeException(nameof(batchCount), batchCount, "batchCount는 1 이상이어야 합니다.");
            if (index < 0 || index >= batchCount)
                throw new ArgumentOutOfRangeException(nameof(index), index, $"index는 0 ~ {batchCount - 1}이어야 합니다.");

            return Math.Max(1, latestCombo - (batchCount - 1 - index));
        }

        private static void CheckScale(IReadOnlyList<int> scale)
        {
            if (scale == null)
                throw new ArgumentNullException(nameof(scale));
            if (scale.Count == 0)
                throw new ArgumentException("scale(음계)이 비어 있습니다. 반음 값을 1개 이상 넣어 주세요.", nameof(scale));
        }

        // degree ≥ 0, scale은 CheckScale을 통과한 상태로 부른다.
        private static long ScaleSemitonesLong(long degree, IReadOnlyList<int> scale)
        {
            int count = scale.Count;
            return scale[(int)(degree % count)] + OctaveSemitones * (degree / count);
        }
    }
}
