using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Craft;

namespace Game.Tests.CraftTests
{
    /// <summary>테스트용 판 표기: 행은 위에서 아래 순서, 칸은 공백으로 구분한 레벨(0 = 빈 칸).</summary>
    internal static class CraftTestUtil
    {
        public static MergeGrid Grid(params string[] rowsTopToBottom) => Grid(0, rowsTopToBottom);

        public static MergeGrid Grid(int maxLevel, params string[] rowsTopToBottom)
        {
            int height = rowsTopToBottom.Length;
            int width = Parse(rowsTopToBottom[0]).Length;
            var grid = new MergeGrid(new BoardRules(width, height, maxLevel));
            Fill(grid, rowsTopToBottom);
            return grid;
        }

        public static void Fill(MergeGrid grid, params string[] rowsTopToBottom)
        {
            for (int row = 0; row < rowsTopToBottom.Length; row++)
            {
                int[] levels = Parse(rowsTopToBottom[row]);
                int y = grid.Height - 1 - row;
                for (int x = 0; x < levels.Length; x++)
                {
                    if (levels[x] > 0)
                        grid.TryPlace(new Cell(x, y), new TileData(levels[x]));
                }
            }
        }

        public static string[] Rows(MergeGrid grid)
        {
            var rows = new string[grid.Height];
            for (int row = 0; row < grid.Height; row++)
            {
                int y = grid.Height - 1 - row;
                var levels = new int[grid.Width];
                for (int x = 0; x < grid.Width; x++)
                    levels[x] = grid.GetTile(new Cell(x, y)).Level;
                rows[row] = string.Join(" ", levels);
            }
            return rows;
        }

        public static int CountTiles(MergeGrid grid) => grid.Width * grid.Height - grid.EmptyCells.Count;

        public static TileData[] Line(string csv) => csv.Split(',').Select(s => int.Parse(s.Trim())).Select(l => l == 0 ? TileData.Empty : new TileData(l)).ToArray();

        public static string LineText(TileData[] line) => string.Join(",", line.Select(t => t.Level));

        /// <summary>"0>0m,1>0m,2>1" 형식(m = 병합).</summary>
        public static string MovesText(IReadOnlyList<LineMove> moves) => string.Join(",", moves.Select(m => $"{m.From}>{m.To}{(m.Merged ? "m" : "")}"));

        private static int[] Parse(string row) => row.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToArray();
    }

    /// <summary>테스트용 Random: Next(max)가 정해 둔 값을 차례로 돌려준다(범위 밖이면 max − 1).</summary>
    internal sealed class FixedRandom : Random
    {
        private readonly int[] _values;
        private int _index;

        public FixedRandom(params int[] values) => _values = values;

        public override int Next(int maxValue)
        {
            int value = _values.Length == 0 ? 0 : _values[_index++ % _values.Length];
            return Math.Min(value, maxValue - 1);
        }
    }
}
