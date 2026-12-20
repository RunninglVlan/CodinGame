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

    // todo: no more than two of either number adjacent to each other
    // todo: no identical rows and no identical columns
    [SuppressMessage("ReSharper", "ConvertIfStatementToSwitchStatement")]
    bool IsValid(int testX, int testY) {
        int empty, zeros, ones;
        // check column
        empty = zeros = ones = 0;
        for (var y = 0; y < side; y++) {
            int? cell = cells[testX, y];
            if (cell == null) {
                empty++;
            } else if (cell == 0) {
                zeros++;
            } else if (cell == 1) {
                ones++;
            }
        }
        if (empty > 0 && (zeros > side / 2 || ones > side / 2) || empty == 0 && zeros != ones) {
            return false;
        }
        // check row
        empty = zeros = ones = 0;
        for (var x = 0; x < side; x++) {
            int? cell = cells[x, testY];
            if (cell == null) {
                empty++;
            } else if (cell == 0) {
                zeros++;
            } else if (cell == 1) {
                ones++;
            }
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
