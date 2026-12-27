using System;
using System.Collections.Generic;
using System.Linq;

// https://www.codingame.com/contribute/view/15970282b39580bf1e768ed27fcd6e58f05a1f
var track = new Track();
track.Read();
track.Race();
track.Rank();

class Track {
    const int PASSING_DISTANCE = 600;

    Point[] buoys = null!;
    int laps;
    Racer[] racers = null!;

    public void Read() {
        string[] input = Debug.ReadLine()!.Split(' ');
        int buoyCount = int.Clamp(int.Parse(input[0]), 2, 8);
        buoys = new Point[buoyCount];
        laps = int.Clamp(int.Parse(input[1]), 1, 3);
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

    public void Race() {
        List<Racer> active = [.. racers];
        while (active.Count > 0) {
            for (int i = active.Count - 1; i >= 0; i--) {
                var racer = racers[i];
                Turn(racer);
                if (racer.Laps == laps) {
                    active.RemoveAt(i);
                }
            }
        }
    }

    void Turn(Racer racer) {
        Debug.Log($"turn: {racer.Turns}");
        var nextBuoy = buoys[racer.NextBuoy];
        // 1. Aim: a is the angle in degrees of the vector from the racer to its next buoy (atan2(by - y, bx - x)),
        // and g = a - heading, brought into ]-180, 180] by adding or subtracting 360.
        double heading = Vector.Angle(nextBuoy - racer.Point);
        double turn = Vector.Angle(racer.Heading, heading);
        Debug.Log($"1. Aim: a: {heading}, g: {turn}", 1);
        // 2. Throttle: if |g| > 90, the power is 0 this turn; otherwise it is P.
        int power = double.Abs(turn) > 90 ? 0 : racer.Thrust;
        Debug.Log($"2. Throttle: power: {power}", 1);
        // 3. Turn: if |g| ≤ T, the heading becomes a;
        // otherwise the heading turns by T degrees towards a (heading + T if g > 0, heading - T otherwise).
        double newHeading = heading;
        if (double.Abs(turn) > racer.TurnRate) {
            newHeading = racer.Heading + (turn > 0 ? racer.TurnRate : -racer.TurnRate);
        }
        racer.Heading = (int)Math.Round(newHeading);
        Debug.Log($"3. Turn: newHeading: {racer.Heading}", 1);
        // 4. Accelerate: with the new heading, vx += power × cos(heading) and vy += power × sin(heading),
        // each term rounded to the nearest integer.
        double headingInRadians = double.DegreesToRadians(racer.Heading);
        var newSpeed = racer.Speed + new Vector(Math.Cos(headingInRadians), Math.Sin(headingInRadians)) * power;
        racer.Speed = Point.Round(newSpeed);
        Debug.Log($"4. Accelerate: newSpeed: {racer.Speed}", 1);
        // 5. Move: x += vx and y += vy.
        racer.Point += racer.Speed;
        Debug.Log($"5. Move: newPoint: {racer.Point}", 1);
        // 6. Buoy: if the racer is now close enough to its next buoy, it passes the buoy.
        // If that was its last buoy, the racer finishes on this turn and leaves the track.
        // A racer passes a buoy when, at the end of its move,
        // its squared distance to the buoy is strictly less than 600², i.e. (x - bx)² + (y - by)² < 360000.
        if (Point.Distance(racer.Point, nextBuoy) < PASSING_DISTANCE) {
            if (racer.NextBuoy == 0) {
                racer.Laps++;
            }
            racer.NextBuoy++;
            if (racer.NextBuoy == buoys.Length) {
                racer.NextBuoy = 0;
            }
        }
        Debug.Log($"6. Buoy: nextBuoy: {racer.NextBuoy}", 1);
        // 7. Friction: vx and vy are multiplied by 0.85 and truncated towards zero (e.g. 26.35 becomes 26, -26.35 becomes -26).
        newSpeed = (Vector)racer.Speed * 0.85;
        racer.Speed = Point.Truncate(newSpeed);
        Debug.Log($"7. Friction: newSpeed: {racer.Speed}", 1);
        racer.Turns++;
    }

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
    public int Turns { get; set; }
    public int NextBuoy { get; set; } = 1;
    public int Laps { get; set; }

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

    public static Point Round(Vector value) => new((int)Math.Round(value.X), (int)Math.Round(value.Y));
    public static Point Truncate(Vector value) => new((int)Math.Truncate(value.X), (int)Math.Truncate(value.Y));

    public static double Distance(Point a, Point b) {
        int diffX = a.X - b.X;
        int diffY = a.Y - b.Y;
        return Math.Sqrt(diffX * diffX + diffY * diffY);
    }

    public static Point operator +(Point a, Point b) => new(a.X + b.X, a.Y + b.Y);
    public static Point operator -(Point a, Point b) => new(a.X - b.X, a.Y - b.Y);

    public static implicit operator Vector(Point value) => new(value.X, value.Y);

    public override string ToString() => $"({X}, {Y})";
}

readonly record struct Vector(double X, double Y) {
    /// Calculates the absolute heading of a vector. <br/>
    /// RIGHT is 0°, UP is 90°, LEFT is 180°, and DOWN is 270°
    /// <returns>The angle in degrees from 0 to 360.</returns>
    public static double Angle(Vector value) {
        double radians = Math.Atan2(value.Y, value.X);
        double degrees = double.RadiansToDegrees(radians);
        return degrees < 0 ? degrees + 360 : Math.Abs(degrees);
    }

    /// Calculates the shortest delta between two absolute angles.
    /// <returns>The steering delta in degrees between -180 and 180 (negative means turn Left/CCW, positive means turn Right/CW).</returns>
    public static double Angle(double fromAngle, double toAngle) {
        double delta = toAngle - fromAngle;
        if (delta <= -180) {
            delta += 360;
        }
        if (delta > 180) {
            delta -= 360;
        }
        return delta;
    }

    public static Vector operator +(Vector a, Vector b) => new(a.X + b.X, a.Y + b.Y);
    public static Vector operator *(Vector a, double value) => new(a.X * value, a.Y * value);

    public override string ToString() => $"({X:F1}, {Y:F1})";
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
