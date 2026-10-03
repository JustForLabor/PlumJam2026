using System;
using Game.Core;

namespace Game.Craft
{
    /// <summary>판 위 이동 1건(화면 연출용). 병합에 참여한 블록은 From == To여도 기록한다.</summary>
    public readonly struct TileMove : IEquatable<TileMove>
    {
        public readonly Cell From;
        public readonly Cell To;
        public readonly bool Merged;

        public TileMove(Cell from, Cell to, bool merged)
        {
            From = from;
            To = to;
            Merged = merged;
        }

        public bool Equals(TileMove other) => From == other.From && To == other.To && Merged == other.Merged;
        public override bool Equals(object obj) => obj is TileMove other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(From, To, Merged);
        public override string ToString() => Merged ? $"{From}->{To}(병합)" : $"{From}->{To}";
    }
}
