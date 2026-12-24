using System;
using System.Collections.Generic;
using System.Linq;

// https://www.codingame.com/training/easy/simple-diff-tool
string type = Console.ReadLine()!;
int linesOriginal = Math.Clamp(int.Parse(Console.ReadLine()!), 0, 20);
List<string> original = [.. Enumerable.Range(0, linesOriginal).Select(_ => Console.ReadLine()!)];
int linesRevised = Math.Clamp(int.Parse(Console.ReadLine()!), 0, 20);
List<string> revised = [.. Enumerable.Range(0, linesRevised).Select(_ => Console.ReadLine()!)];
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
