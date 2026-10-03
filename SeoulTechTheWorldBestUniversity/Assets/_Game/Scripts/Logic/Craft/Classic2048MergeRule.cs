using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Craft
{
    /// <summary>
    /// 기본 병합 규칙. 블록을 미는 방향으로 모으고, 앞에서부터 같은 레벨·같은 종류 2개를 +1로 합친다.
    /// 블록은 한 이동에 한 번만 병합한다: [2,2,2,2] → [3,3,0,0], [1,1,2,0] → [2,2,0,0] (레벨 표기).
    /// </summary>
    public sealed class Classic2048MergeRule : IMergeRule
    {
        /// <exception cref="ArgumentNullException">line이 null</exception>
        /// <exception cref="ArgumentOutOfRangeException">maxLevel &lt; 0</exception>
        public LineResult Resolve(IReadOnlyList<TileData> line, int maxLevel)
        {
            if (line == null) throw new ArgumentNullException(nameof(line));
            if (maxLevel < 0) throw new ArgumentOutOfRangeException(nameof(maxLevel), maxLevel, "0(상한 없음) 이상이어야 합니다.");

            int length = line.Count;
            var result = new TileData[length];
            var firstSource = new int[length];
            var secondSource = new int[length];
            int count = 0;

            for (int i = 0; i < length; i++)
            {
                TileData tile = line[i];
                if (tile.IsEmpty)
                    continue;

                int last = count - 1;
                if (last >= 0 && secondSource[last] < 0 && CanMerge(result[last], tile, maxLevel))
                {
                    result[last] = new TileData(tile.Level + 1, tile.Kind);
                    secondSource[last] = i;
                    continue;
                }

                result[count] = tile;
                firstSource[count] = i;
                secondSource[count] = -1;
                count++;
            }

            var moves = new List<LineMove>(length);
            for (int to = 0; to < count; to++)
            {
                if (secondSource[to] >= 0)
                {
                    moves.Add(new LineMove(firstSource[to], to, true));
                    moves.Add(new LineMove(secondSource[to], to, true));
                }
                else if (firstSource[to] != to)
                {
                    moves.Add(new LineMove(firstSource[to], to, false));
                }
            }

            return new LineResult(result, moves);
        }

        private static bool CanMerge(TileData a, TileData b, int maxLevel)
        {
            return a.Level == b.Level && a.Kind == b.Kind && (maxLevel == 0 || a.Level < maxLevel);
        }
    }
}
