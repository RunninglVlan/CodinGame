using System;
using System.Collections.Generic;

// https://www.codingame.com/training/easy/simple-diff-tool
string type = Debug.ReadLine()!;
int linesOriginal = Math.Clamp(int.Parse(Debug.ReadLine()!), 0, 20);
HashSet<string> original = [];
for (var i = 0; i < linesOriginal; i++) {
    string line = Debug.ReadLine()!;
    original.Add(line);
}
int linesRevised = Math.Clamp(int.Parse(Debug.ReadLine()!), 0, 20);
List<string> added = [];
for (var i = 0; i < linesRevised; i++) {
    string line = Debug.ReadLine()!;
    if (!original.Contains(line)) {
        added.Add(line);
    }
}
foreach (string line in added) {
    Console.WriteLine($"ADD: {line}");
}

static class Debug {
    const int TAB_LENGTH = 2;

    public static bool Enabled { get; set; } = true;

    /// Reads the line from Console and also writes it to Console.Error
    public static string? ReadLine() {
        string? line = Console.ReadLine();
        Console.Error.WriteLine(line);
        return line;
    }

    public static void Log(object? line = null, int tab = 0, ConsoleColor? color = null) {
        if (!Enabled) {
            return;
        }
        Console.ForegroundColor = color ?? ConsoleColor.Red;
        var padding = new string(' ', tab * TAB_LENGTH);
        Console.Error.WriteLine($"{padding}{line}");
        Console.ResetColor();
    }
}
