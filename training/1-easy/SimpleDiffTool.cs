using System;

// https://www.codingame.com/training/easy/simple-diff-tool
string type = Console.ReadLine()!;
int linesOriginal = Math.Clamp(int.Parse(Console.ReadLine()!), 0, 20);
for (var i = 0; i < linesOriginal; i++) {
    string line = Console.ReadLine()!;
}
int linesRevised = Math.Clamp(int.Parse(Console.ReadLine()!), 0, 20);
for (var i = 0; i < linesRevised; i++) {
    string line = Console.ReadLine()!;
}
Console.WriteLine("diffs");
