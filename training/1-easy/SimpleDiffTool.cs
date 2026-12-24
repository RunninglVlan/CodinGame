using System;
using System.Collections.Generic;
using System.Linq;

// https://www.codingame.com/training/easy/simple-diff-tool
string type = Debug.ReadLine()!;
int linesOriginal = Math.Clamp(int.Parse(Debug.ReadLine()!), 0, 20);
List<string> original = [.. Enumerable.Range(0, linesOriginal).Select(_ => Debug.ReadLine()!)];
int linesRevised = Math.Clamp(int.Parse(Debug.ReadLine()!), 0, 20);
List<string> revised = [.. Enumerable.Range(0, linesRevised).Select(_ => Debug.ReadLine()!)];
DiffTool.Compare(original, revised, type);

static class DiffTool {
    const string BY_NUMBER = "BY_NUMBER";

    public static void Compare(List<string> original, List<string> revised, string type) {
        List<string> added = [];
        List<(string, string)> changed = [];
        if (type == BY_NUMBER) {
            for (var i = 0; i < revised.Count; i++) {
                if (i > original.Count - 1) {
                    added.Add(revised[i]);
                    continue;
                }
                if (original[i] != revised[i]) {
                    changed.Add((original[i], revised[i]));
                }
            }
        } else {
            foreach (string line in revised) {
                if (!original.Contains(line)) {
                    added.Add(line);
                }
            }
        }
        foreach (string line in added) {
            Console.WriteLine($"ADD: {line}");
        }
        foreach ((string originalLine, string revisedLine) in changed) {
            Console.WriteLine($"CHANGE: {originalLine} ---> {revisedLine}");
        }
    }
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
