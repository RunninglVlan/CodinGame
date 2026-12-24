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
        for (int iRevised = revised.Count - 1; iRevised >= 0; iRevised--) {
            string revisedLine = revised[iRevised];
            int iOriginal = byNumber ? iRevised : original.IndexOf(revisedLine);
            if (iOriginal < 0 || iOriginal > original.Count - 1) {
                continue;
            }
            switch (byNumber) {
                case true when original[iRevised] != revisedLine:
                    differences.Add($"CHANGE: {original[iRevised]} ---> {revisedLine}");
                    break;
                case false when iOriginal != iRevised:
                    differences.Add($"MOVE: {revisedLine} @:{iOriginal + 1} >>> @:{iRevised + 1}");
                    break;
            }
            matches.original.Add(iOriginal);
            matches.revised.Add(iRevised);
        }
        differences.AddRange(original.Where((_, i) => !matches.original.Contains(i)).Select(line => $"DELETE: {line}"));
        differences.AddRange(revised.Where((_, i) => !matches.revised.Contains(i)).Select(line => $"ADD: {line}"));
        differences.Sort(string.CompareOrdinal);
        return differences;
    }
}
