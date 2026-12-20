using System;
using System.Text;

// https://www.codingame.com/training/hard/takuzu-solver
int n = Math.Clamp(int.Parse(Console.ReadLine()!), 1, 20);
var takuzu = new Takuzu(n);
takuzu.Read();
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

    public override string ToString() {
        var text = new StringBuilder();
        for (var y = 0; y < side; y++) {
            for (var x = 0; x < side; x++) {
                // this will print nothing for nulls until i solve the puzzle, but it's ok
                text.Append(cells[x, y]);
            }
            if (y != side - 1) {
                text.AppendLine();
            }
        }
        return text.ToString();
    }
}
