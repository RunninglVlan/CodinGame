using System;

// https://www.codingame.com/contribute/view/15970282b39580bf1e768ed27fcd6e58f05a1f
string[] inputs = Debug.ReadLine()!.Split(' ');
int buoys = int.Clamp(int.Parse(inputs[0]), 2, 8);
int laps = int.Clamp(int.Parse(inputs[1]), 1, 3);
for (var _ = 0; _ < buoys; _++) {
    inputs = Debug.ReadLine()!.Split(' ');
    int x = int.Clamp(int.Parse(inputs[0]), 0, 16000);
    int y = int.Clamp(int.Parse(inputs[1]), 0, 9000);
}
int racers = int.Clamp(int.Parse(Debug.ReadLine()!), 1, 6);
for (var _ = 0; _ < racers; _++) {
    inputs = Debug.ReadLine()!.Split(' ');
    string name = inputs[0];
    int x = int.Clamp(int.Parse(inputs[1]), 0, 16000);
    int y = int.Clamp(int.Parse(inputs[2]), 0, 9000);
    int heading = int.Clamp(int.Parse(inputs[3]), 0, 359);
    int thrust = int.Clamp(int.Parse(inputs[4]), 1, 100);
    int turnRate = int.Clamp(int.Parse(inputs[5]), 1, 90);
}
for (var _ = 0; _ < racers; _++) {
    // the name of a racer and its finishing turn, from first to last
    Console.WriteLine("Comet 41");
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
