using System;
using System.Collections.Generic;
using System.Linq;

// https://www.codingame.com/training/medium/scrabble
var letterPoints = LetterPoints();
int dictionaryWords = Math.Clamp(int.Parse(Console.ReadLine()!), 1, 100000 - 1);
HashSet<string> dictionary = [.. Enumerable.Range(0, dictionaryWords).Select(_ => Debug.ReadLine()!)];
string letters = Debug.ReadLine()!;
Console.WriteLine("invalid word");
return;

Dictionary<char, int> LetterPoints() {
    Dictionary<char, int> points = [];
    Add("e, a, i, o, n, r, t, l, s, u", 1);
    Add("d, g", 2);
    Add("b, c, m, p", 3);
    Add("f, h, v, w, y", 4);
    Add("k", 5);
    Add("j, x", 8);
    Add("q, z", 10);
    return points;

    void Add(string scoreLetters, int score) {
        foreach (char letter in scoreLetters.Split(", ").Select(it => it.First())) {
            points.Add(letter, score);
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
