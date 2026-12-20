using System;
using System.Diagnostics.CodeAnalysis;
using System.Text;

// https://www.codingame.com/training/hard/takuzu-solver
int n = Math.Clamp(int.Parse(Console.ReadLine()!), 1, 20);
var takuzu = new Takuzu(n);
takuzu.Read();
takuzu.Solve();
Console.WriteLine(takuzu);

class Takuzu(int side) {
    const string EMPTY = ".";

    readonly int?[,] cells = new int?[side, side];

    public void Read() {
        for (var y = 0; y < side; y++) {
            string line = Console.ReadLine()!;
            for (var x = 0; x < side; x++) {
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
            if (x >= side) {
                x = 0;
                y++;
                if (y >= side) {
                    return true;
                }
            }
            if (cells[x, y] != null) {
                return TrySolve(x + 1, y);
            }
            for (var number = 0; number <= 1; number++) {
                cells[x, y] = number;
                if (IsValid(x, y) && TrySolve(x + 1, y)) {
                    return true;
                }
                // revert
                cells[x, y] = null;
            }
            return false;
        }
    }

    bool IsValid(int testX, int testY) {
        return IsLineValid(testX: testX) && IsLineValid(testY: testY);
    }

    [SuppressMessage("ReSharper", "ConvertIfStatementToSwitchStatement")]
    [SuppressMessage("ReSharper", "ConvertIfStatementToReturnStatement")]
    bool IsLineValid(int? testX = null, int? testY = null) {
        (int? previous2, int? previous1) adjacent = (-1, -1);
        int empty = 0, zeros = 0, ones = 0;
        for (var i = 0; i < side; i++) {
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
        if (empty > 0 && (zeros > side / 2 || ones > side / 2)) {
            return false;
        }
        if (empty == 0 && (zeros != ones || !IsUniqueLine(testX, testY))) {
            return false;
        }
        return true;
    }

    bool IsUniqueLine(int? testX = null, int? testY = null) {
        if (testX != null) {
            for (var x = 0; x < side; x++) {
                if (x == testX) {
                    continue;
                }
                var same = 0;
                for (var y = 0; y < side; y++) {
                    if (cells[x, y] == cells[testX.Value, y]) {
                        same++;
                    }
                }
                if (same == side) {
                    return false;
                }
            }
        }
        if (testY != null) {
            for (var y = 0; y < side; y++) {
                if (y == testY) {
                    continue;
                }
                var same = 0;
                for (var x = 0; x < side; x++) {
                    if (cells[x, y] == cells[x, testY.Value]) {
                        same++;
                    }
                }
                if (same == side) {
                    return false;
                }
            }
        }
        return true;
    }

    public override string ToString() {
        var text = new StringBuilder();
        for (var y = 0; y < side; y++) {
            for (var x = 0; x < side; x++) {
                text.Append(cells[x, y]);
            }
            if (y != side - 1) {
                text.AppendLine();
            }
        }
        return text.ToString();
    }
}
