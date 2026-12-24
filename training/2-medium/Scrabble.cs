using System;
using System.Collections.Generic;
using System.Linq;

// https://www.codingame.com/training/medium/scrabble
var scrabble = new Scrabble();
scrabble.ReadDictionary();
string letters = Debug.ReadLine()!;
Console.WriteLine(scrabble.BestWord(letters));

class Scrabble {
    static readonly Dictionary<char, int> LETTER_POINTS = [];
    readonly HashSet<string> dictionary = [];

    public Scrabble() {
        AddPoints("e, a, i, o, n, r, t, l, s, u", 1);
        AddPoints("d, g", 2);
        AddPoints("b, c, m, p", 3);
        AddPoints("f, h, v, w, y", 4);
        AddPoints("k", 5);
        AddPoints("j, x", 8);
        AddPoints("q, z", 10);
        return;

        void AddPoints(string letters, int points) {
            foreach (char letter in letters.Split(", ").Select(it => it.First())) {
                LETTER_POINTS.Add(letter, points);
            }
        }
    }

    public void ReadDictionary() {
        int dictionaryWords = Math.Clamp(int.Parse(Console.ReadLine()!), 1, 100000 - 1);
        for (var _ = 0; _ < dictionaryWords; _++) {
            dictionary.Add(Debug.ReadLine()!);
        }
    }

    public string BestWord(string letters) {
        (string word, int score) best = ("", 0);
        foreach (string word in dictionary) {
            int score = Score(word, [.. letters]);
            if (score > best.score) {
                best = (word, score);
            }
        }
        return best.word;
    }

    static int Score(string word, List<char> letters) {
        var score = 0;
        foreach (char letter in word) {
            score += LETTER_POINTS[letter];
            if (!letters.Remove(letter)) {
                return 0;
            }
        }
        return score;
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
