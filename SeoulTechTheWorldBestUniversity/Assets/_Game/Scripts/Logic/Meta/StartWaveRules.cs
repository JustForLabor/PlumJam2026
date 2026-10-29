using System;
using System.Collections.Generic;

namespace Game.Meta
{
    /// <summary>
    /// 세이브포인트(10/29 피드백): interval(기본 10)웨이브마다 보스 웨이브 n0를 넘기면(n0 + 1웨이브 시작) 다음 판부터 n0 + 1웨이브에서 시작할 수 있다.
    /// 시작 웨이브 후보 = 1, interval + 1, 2 × interval + 1, … (해금한 웨이브까지).
    /// </summary>
    public static class StartWaveRules
    {
        /// <summary>이 웨이브가 시작될 때 해금되는 시작 웨이브. 세이브포인트가 아니면 0.</summary>
        /// <exception cref="ArgumentOutOfRangeException">startedWave &lt; 1 또는 interval &lt; 1</exception>
        public static int CheckpointAt(int startedWave, int interval)
        {
            if (startedWave < 1) throw new ArgumentOutOfRangeException(nameof(startedWave), startedWave, "웨이브는 1 이상이어야 합니다.");
            if (interval < 1) throw new ArgumentOutOfRangeException(nameof(interval), interval, "세이브포인트 간격은 1 이상이어야 합니다.");
            return startedWave > 1 && (startedWave - 1) % interval == 0 ? startedWave : 0;
        }

        /// <summary>고를 수 있는 시작 웨이브(오름차순, 항상 1 포함).</summary>
        /// <exception cref="ArgumentOutOfRangeException">unlocked &lt; 1 또는 interval &lt; 1</exception>
        public static List<int> Options(int unlocked, int interval)
        {
            if (unlocked < 1) throw new ArgumentOutOfRangeException(nameof(unlocked), unlocked, "해금한 시작 웨이브는 1 이상이어야 합니다.");
            if (interval < 1) throw new ArgumentOutOfRangeException(nameof(interval), interval, "세이브포인트 간격은 1 이상이어야 합니다.");
            var result = new List<int>();
            for (long wave = 1; wave <= unlocked; wave += interval) result.Add((int)wave);
            return result;
        }

        /// <summary>current에서 delta칸(음수 = 이전) 옮긴 후보. 끝에서 멈춘다. current가 후보가 아니면 그보다 작은 가장 큰 후보에서 출발한다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">unlocked &lt; 1 또는 interval &lt; 1</exception>
        public static int Step(int current, int delta, int unlocked, int interval)
        {
            List<int> options = Options(unlocked, interval);
            int index = 0;
            for (int i = 0; i < options.Count; i++) if (options[i] <= current) index = i;
            index = Math.Max(0, Math.Min(options.Count - 1, (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, (long)index + delta))));
            return options[index];
        }

        /// <summary>
        /// 세이브포인트에서 시작할 때 처음 놓이는 블록 레벨(10/29 측정: 블록 2개 레벨 1·2로는 W11 적 HP 약 9를 못 버팀).
        /// = 1 + levelsPerCheckpoint × (지나온 세이브포인트 수). 1웨이브면 1(보통 시작). 예(간격 10, 2레벨): W11 → 3, W21 → 5, W31 → 7.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">startWave &lt; 1, interval &lt; 1, levelsPerCheckpoint &lt; 0</exception>
        public static int StartBlockLevel(int startWave, int interval, int levelsPerCheckpoint) =>
            (int)Math.Min(1L + LevelBonus(startWave, interval, levelsPerCheckpoint), int.MaxValue);

        /// <summary>
        /// 세이브포인트에서 시작한 판 동안 새 블록 레벨에 더할 값(10/30 측정: W11 시작 때 +1이면 W14~15까지 감).
        /// = levelsPerCheckpoint × (지나온 세이브포인트 수). 1웨이브면 0. 예(간격 10, 1레벨): W11 → +1, W21 → +2.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">startWave &lt; 1, interval &lt; 1, levelsPerCheckpoint &lt; 0</exception>
        public static int SpawnLevelBonus(int startWave, int interval, int levelsPerCheckpoint) => LevelBonus(startWave, interval, levelsPerCheckpoint);

        private static int LevelBonus(int startWave, int interval, int levelsPerCheckpoint)
        {
            if (startWave < 1) throw new ArgumentOutOfRangeException(nameof(startWave), startWave, "시작 웨이브는 1 이상이어야 합니다.");
            if (interval < 1) throw new ArgumentOutOfRangeException(nameof(interval), interval, "세이브포인트 간격은 1 이상이어야 합니다.");
            if (levelsPerCheckpoint < 0) throw new ArgumentOutOfRangeException(nameof(levelsPerCheckpoint), levelsPerCheckpoint, "세이브포인트당 레벨은 0 이상이어야 합니다.");
            long bonus = (long)levelsPerCheckpoint * ((startWave - 1) / interval);
            return (int)Math.Min(bonus, int.MaxValue - 1);
        }

        /// <summary>wave가 해금한 후보 중 하나인지.</summary>
        public static bool IsOption(int wave, int unlocked, int interval) =>
            interval >= 1 && wave >= 1 && wave <= unlocked && (wave - 1) % interval == 0;
    }
}
