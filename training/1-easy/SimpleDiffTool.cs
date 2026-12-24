using System;
using System.Collections.Generic;
using System.Linq;

// https://www.codingame.com/training/easy/simple-diff-tool
string type = Debug.ReadLine()!;
int linesOriginal = Math.Clamp(int.Parse(Debug.ReadLine()!), 0, 20);
List<string> original = [.. Enumerable.Range(0, linesOriginal).Select(_ => Debug.ReadLine()!)];
int linesRevised = Math.Clamp(int.Parse(Debug.ReadLine()!), 0, 20);
List<string> revised = [.. Enumerable.Range(0, linesRevised).Select(_ => Debug.ReadLine()!)];
var differences = DiffTool.Compare(original, revised, type == "BY_NUMBER");
if (differences.Count == 0) {
    Console.WriteLine("No Diffs");
} else {
    differences.ForEach(Console.WriteLine);
}

static class DiffTool {
    public static List<string> Compare(List<string> original, List<string> revised, bool byNumber) {
        (HashSet<int> original, HashSet<int> revised) matches = ([], []);
        List<string> differences = [];
        if (byNumber) {
            for (int i = revised.Count - 1; i >= 0; i--) {
                if (i > original.Count - 1) {
                    continue;
                }
                string originalLine = original[i];
                string revisedLine = revised[i];
                if (originalLine != revisedLine) {
                    differences.Add($"CHANGE: {originalLine} ---> {revisedLine}");
                }
                matches.original.Add(i);
                matches.revised.Add(i);
            }
        } else {
            for (int iRevised = revised.Count - 1; iRevised >= 0; iRevised--) {
                string line = revised[iRevised];
                int iOriginal = original.IndexOf(line);
                if (iOriginal == -1) {
                    continue;
                }
                if (iOriginal != iRevised) {
                    differences.Add($"MOVE: {line} @:{iOriginal + 1} >>> @:{iRevised + 1}");
                }
                matches.original.Add(iOriginal);
                matches.revised.Add(iRevised);
            }
        }
        differences.AddRange(original.Where((_, i) => !matches.original.Contains(i)).Select(line => $"DELETE: {line}"));
        differences.AddRange(revised.Where((_, i) => !matches.revised.Contains(i)).Select(line => $"ADD: {line}"));
        differences.Sort(string.CompareOrdinal);
        return differences;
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
