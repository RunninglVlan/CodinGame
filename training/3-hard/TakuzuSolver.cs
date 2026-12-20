using System;
using System.Diagnostics.CodeAnalysis;
using System.Text;

// https://www.codingame.com/training/hard/takuzu-solver
int n = Math.Clamp(int.Parse(Console.ReadLine()!), 1, 20);
var takuzu = new Takuzu(n);
takuzu.Read();
takuzu.Solve();
Console.WriteLine(takuzu);

class Takuzu(int size) {
    const string EMPTY = ".";

    readonly int?[,] cells = new int?[size, size];

    public void Read() {
        for (var y = 0; y < size; y++) {
            string line = Console.ReadLine()!;
            for (var x = 0; x < size; x++) {
                string cell = line[x..(x + 1)];
                cells[x, y] = cell != EMPTY ? int.Parse(cell) : null;
            }
        }
    }

    /// Backtracking
    [SuppressMessage("ReSharper", "TailRecursiveCall")]
    public void Solve() {
        TrySolve();
        return;

        bool TrySolve(int x = 0, int y = 0) {
            if (x >= size) {
                x = 0;
                y++;
                if (y >= size) {
                    return true;
                }
            }
            if (cells[x, y] != null) {
                return TrySolve(x + 1, y);
            }
            for (var number = 0; number <= 1; number++) {
                cells[x, y] = number;
                if (IsLineValid(testX: x) && IsLineValid(testY: y) && TrySolve(x + 1, y)) {
                    return true;
                }
                // revert
                cells[x, y] = null;
            }
            return false;
        }
    }

    [SuppressMessage("ReSharper", "ConvertIfStatementToSwitchStatement")]
    [SuppressMessage("ReSharper", "ConvertIfStatementToReturnStatement")]
    bool IsLineValid(int? testX = null, int? testY = null) {
        (int? previous2, int? previous1) adjacent = (-1, -1);
        int empty = 0, zeros = 0, ones = 0;
        for (var i = 0; i < size; i++) {
            int? cell = cells[testX ?? i, testY ?? i];
            if (cell == null) {
                empty++;
            } else if (cell == 0) {
                zeros++;
            } else if (cell == 1) {
                ones++;
            }
            if (cell != null && cell == adjacent.previous1 && cell == adjacent.previous2) {
                return false;
            }
            adjacent = (adjacent.previous1, cell);
        }
        if (empty > 0 && (zeros > size / 2 || ones > size / 2)) {
            return false;
        }
        if (empty == 0 && (zeros != ones || HasIdenticalLine(testX, testY))) {
            return false;
        }
        return true;
    }

    bool HasIdenticalLine(int? testX = null, int? testY = null) {
        for (var i = 0; i < size; i++) {
            if (i == testX || i == testY) {
                continue;
            }
            var same = 0;
            for (var j = 0; j < size; j++) {
                int? cell = null, testCell = null;
                if (testX != null) {
                    cell = cells[i, j];
                    testCell = cells[testX.Value, j];
                } else if (testY != null) {
                    cell = cells[j, i];
                    testCell = cells[j, testY.Value];
                }
                if (cell == testCell) {
                    same++;
                }
            }
            if (same == size) {
                return true;
            }
        }
        return false;
    }

    public override string ToString() {
        var text = new StringBuilder();
        for (var y = 0; y < size; y++) {
            for (var x = 0; x < size; x++) {
                text.Append(cells[x, y]);
            }
            if (y != size - 1) {
                text.AppendLine();
            }
        }
        return text.ToString();
    }
}
