using System;
using System.Collections.Generic;
using System.Linq;

// https://www.codingame.com/training/medium/scrabble
int dictionaryWords = Math.Clamp(int.Parse(Console.ReadLine()!), 1, 100000 - 1);
HashSet<string> dictionary = [.. Enumerable.Range(0, dictionaryWords).Select(_ => Console.ReadLine()!)];
string letters = Console.ReadLine()!;
Console.WriteLine("invalid word");
