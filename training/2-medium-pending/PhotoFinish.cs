using System;
using System.Linq;

// https://www.codingame.com/contribute/view/15970282b39580bf1e768ed27fcd6e58f05a1f
var track = new Track();
track.Read();
track.Race();
track.Rank();

class Track {
    Point[] buoys = null!;
    Racer[] racers = null!;

    public void Read() {
        string[] input = Debug.ReadLine()!.Split(' ');
        int buoyCount = int.Clamp(int.Parse(input[0]), 2, 8);
        buoys = new Point[buoyCount];
        int laps = int.Clamp(int.Parse(input[1]), 1, 3);
        for (var i = 0; i < buoyCount; i++) {
            string[] coordinates = Debug.ReadLine()!.Split(' ');
            buoys[i] = Point.Parse(coordinates[0], coordinates[1]);
        }
        int racerCount = int.Clamp(int.Parse(Debug.ReadLine()!), 1, 6);
        racers = new Racer[racerCount];
        for (var i = 0; i < racerCount; i++) {
            string[] racerData = Debug.ReadLine()!.Split(' ');
            var racer = Racer.Parse(racerData);
            racer.Point = Point.Parse(racerData[1], racerData[2]);
            racers[i] = racer;
        }
    }

    public void Race() { }

    public void Rank() {
        foreach (var racer in racers.OrderBy(it => it.Turns)) {
            Console.WriteLine(racer);
        }
    }
}

record Racer(string Name, int Thrust, int TurnRate) {
    public Point Point { get; set; }
    public Point Speed { get; set; }
    public int Heading { get; set; }
    public int Turns { get; set; } = 1;

    public static Racer Parse(string[] data) {
        string name = data[0];
        int heading = int.Clamp(int.Parse(data[3]), 0, 359);
        int thrust = int.Clamp(int.Parse(data[4]), 1, 100);
        int turnRate = int.Clamp(int.Parse(data[5]), 1, 90);
        return new Racer(name, thrust, turnRate) {
            Heading = heading
        };
    }

    public override string ToString() => $"{Name} {Turns}";
}

readonly record struct Point(int X, int Y) {
    public static Point Parse(string x, string y) {
        int pointX = int.Clamp(int.Parse(x), 0, 16000);
        int pointY = int.Clamp(int.Parse(y), 0, 9000);
        return new Point(pointX, pointY);
    }

    public override string ToString() => $"({X}, {Y})";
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
