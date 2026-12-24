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
        List<string> differences = [];
        if (type == BY_NUMBER) {
            for (var i = 0; i < int.Max(original.Count, revised.Count); i++) {
                if (i > revised.Count - 1) {
                    differences.Add(Delete(original[i]));
                    continue;
                }
                if (i > original.Count - 1) {
                    differences.Add(Add(revised[i]));
                    continue;
                }
                string originalLine = original[i];
                string revisedLine = revised[i];
                if (originalLine != revisedLine) {
                    differences.Add($"CHANGE: {originalLine} ---> {revisedLine}");
                }
            }
        } else {
            for (int i = revised.Count - 1; i >= 0; i--) {
                string revisedLine = revised[i];
                if (!original.Contains(revisedLine)) {
                    differences.Add(Add(revised[i]));
                }
            }
        }
        foreach (string difference in differences.OrderBy(it => it, StringComparer.OrdinalIgnoreCase)) {
            Console.WriteLine(difference);
        }
    }

    static string Delete(string line) => $"DELETE: {line}";
    static string Add(string line) => $"ADD: {line}";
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
