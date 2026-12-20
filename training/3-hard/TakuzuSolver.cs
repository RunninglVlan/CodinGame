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
            for (var symbol = 0; symbol <= 1; symbol++) {
                cells[x, y] = symbol;
                if (IsValid(x, y) && TrySolve(x + 1, y)) {
                    return true;
                }
                // revert
                cells[x, y] = null;
            }
            return false;
        }
    }

    // todo: no identical rows and no identical columns
    [SuppressMessage("ReSharper", "ConvertIfStatementToReturnStatement")]
    bool IsValid(int testX, int testY) {
        if (!IsLineValid(testX: testX) || !IsLineValid(testY: testY)) {
            return false;
        }
        return true;
    }

    [SuppressMessage("ReSharper", "ConvertIfStatementToReturnStatement")]
    [SuppressMessage("ReSharper", "ConvertIfStatementToSwitchStatement")]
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
        if (empty > 0 && (zeros > side / 2 || ones > side / 2) || empty == 0 && zeros != ones) {
            return false;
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
