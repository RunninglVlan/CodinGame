static class LogGroups { }

static class Debug {
    const int TAB_LENGTH = 2;

    public static bool Enabled { get; set; } = true;

    /// Usage: <code>Debug.GroupMask = LogGroups.GHOST_STATE | LogGroups.PATHS_TO</code>
    public static uint GroupMask { get; set; }

    /// Usage: <code>Debug.Forward = (line, tab, color) => Test.Log(line, tab, color: color)</code>
    public static Action<object?, int, ConsoleColor?>? Forward { get; set; }

    /// Reads the line from Console and also writes it to Console.Error
    public static string? ReadLine() {
        string? line = Console.ReadLine();
        Console.Error.WriteLine(line);
        return line;
    }

    public static void Log(object? line = null, int tab = 0, ConsoleColor? color = null, uint group = 0) {
        if (!Enabled) {
            return;
        }
        if (GroupMask != 0 && (GroupMask & group) == 0) {
            return;
        }
        if (Forward != null) {
            Forward(line, tab, color);
            return;
        }
        Console.ForegroundColor = color ?? ConsoleColor.Red;
        var padding = new string(' ', tab * TAB_LENGTH);
        Console.Error.WriteLine($"{padding}{line}");
        Console.ResetColor();
    }
}
