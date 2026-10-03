using System;

namespace Game.Feedback
{
    /// <summary>
    /// 소리 계산 순수 함수(Mathf 대신 System.Math). T22는 믹서 볼륨용 dB 변환만 쓰고, 음정·음계·콤보 함수는 T23에서 추가한다.
    /// </summary>
    public static class AudioMath
    {
        /// <summary>이 값 이하의 선형 볼륨은 무음(MinDecibel)으로 본다.</summary>
        public const float MinLinear = 0.0001f;

        /// <summary>무음 dB(AudioMixer 볼륨 하한).</summary>
        public const float MinDecibel = -80f;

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
    }
}
