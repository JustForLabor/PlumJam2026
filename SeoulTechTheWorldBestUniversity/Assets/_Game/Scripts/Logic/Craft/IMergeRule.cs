using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Craft
{
    /// <summary>한 줄 안에서의 이동 1건. From·To는 줄 안의 인덱스(0 = 미는 방향 쪽 끝).</summary>
    public readonly struct LineMove : IEquatable<LineMove>
    {
        public readonly int From;
        public readonly int To;
        public readonly bool Merged;

        public LineMove(int from, int to, bool merged)
        {
            From = from;
            To = to;
            Merged = merged;
        }

        public bool Equals(LineMove other) => From == other.From && To == other.To && Merged == other.Merged;
        public override bool Equals(object obj) => obj is LineMove other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(From, To, Merged);
        public override string ToString() => Merged ? $"{From}->{To}(병합)" : $"{From}->{To}";
    }

    /// <summary>한 줄 병합 결과. Line 길이 = 입력 길이.</summary>
    public readonly struct LineResult
    {
        public readonly TileData[] Line;
        public readonly IReadOnlyList<LineMove> Moves;

        public LineResult(TileData[] line, IReadOnlyList<LineMove> moves)
        {
            Line = line ?? throw new ArgumentNullException(nameof(line));
            Moves = moves ?? throw new ArgumentNullException(nameof(moves));
        }
    }

    /// <summary>
    /// 한 줄 단위 병합 규칙. 순수 함수(상태·랜덤·이벤트 없음).
    /// line[0] = 미는 방향 쪽 끝, 빈 칸 = TileData.Empty.
    /// 병합 = 같은 To를 가진 LineMove 2개(Merged = true). 안 움직인 일반 타일은 Moves에서 제외. maxLevel 0 = 상한 없음.
    /// </summary>
    public interface IMergeRule
    {
        LineResult Resolve(IReadOnlyList<TileData> line, int maxLevel);
    }
}
