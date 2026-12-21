using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Text;

Test.StepEnabled = false;
#if DEBUG
// Debug.Enabled = true;
Debug.Group = 1;
Assert.Throw = true;
// Test.From = "31 Another Brick In The Wall";
Test.Until = "31 Another Brick In The Wall";
// Test.Until = "32 Validator 16";
// Test.From = "32 Validator 16";
// Test.Until = "33 Symphony No 5";
// Test.Until = "35 The Labyrinth Sprint";
Test.Run(expected => {
#endif
    // Navigate through a facility to reach the extraction point by coordinating robot actions across multiple time loops
    // https://www.codingame.com/contribute/view/1415851ba1aa5d4b0600a53ac02dd35417fd8b
    string[] inputs = Console.ReadLine()!.Split(' ');
    int width = Math.Clamp(int.Parse(inputs[0]), 3, 30);
    int height = Math.Clamp(int.Parse(inputs[1]), 3, 30);
    int maxLoops = Math.Clamp(int.Parse(inputs[2]), 1, 5);
    var facility = new Facility(width, height, maxLoops);
    facility.ReadGrid();
    var actions = facility.ReachExit();
#if DEBUG
    Assert.ActualEqualsExpected(actions, expected());
    Perf.Report("block");
});
#else
    Console.WriteLine(actions);
#endif

record GhostState(List<List<Point>> Loops, List<char> Targets) : IState<GhostState> {
    public string Steps { get; private set; } = string.Empty;
    public string Info { get; set; } = string.Empty;

    public GhostState Copy() {
        return new GhostState([.. Loops.Select(it => it.ToList())], [.. Targets]) {
            Steps = Steps
        };
    }

    public void AddTarget(char value) {
        Targets.Add(value);
        Steps += $"+{value}";
    }

    public void RemoveTarget(int index) {
        char target = Targets[index];
        Targets.RemoveAt(index);
        Steps += $"-{target}";
    }

    bool IState<GhostState>.IsBetterThan(GhostState other) {
        var actions = Actions();
        var otherActions = other.Actions();
        // Debug.Log("choosing best between this:", 1);
        // Debug.Log(this);
        // Debug.Log("and other:", 1);
        // Debug.Log(other);
        int turns = Loops.First().Count.CompareTo(other.Loops.First().Count);
        if (turns != 0) {
            return turns < 0;
        }
        int loops = Loops.Count.CompareTo(other.Loops.Count);
        if (loops != 0) {
            return loops < 0;
        }
        for (var i = 0; i < actions.Count; i++) {
            if (actions[i] == otherActions[i]) {
                continue;
            }
            return string.Compare(actions[i], otherActions[i], StringComparison.Ordinal) > 0;
        }
        return false;
    }

    List<string> Actions() => [.. Loops.Select(Actions)];

    public static string Actions(List<Point> loop) {
        var actions = loop.Skip(1).Zip(loop, (point, previous) => point - previous).Select(Screen.ToChar);
        return string.Join(' ', actions);
    }

    public virtual bool Equals(GhostState? other) {
        if (other == null) {
            return false;
        }
        return Targets.SequenceEqual(other.Targets)
                && Loops.Count == other.Loops.Count
                && Loops.Zip(other.Loops).All(it => it.First.SequenceEqual(it.Second));
    }

    public override int GetHashCode() {
        var hashCode = new HashCode();
        foreach (char target in Targets) {
            hashCode.Add(target);
        }
        hashCode.Add(Loops.Count);
        foreach (var loop in Loops) {
            hashCode.Add(loop.Count);
            foreach (var point in loop) {
                hashCode.Add(point);
            }
        }
        return hashCode.ToHashCode();
    }

    public override string ToString() {
        return string.Join(Environment.NewLine, Loops.Select(Actions));
    }
}

class Facility : IGame<GhostState> {
    static readonly Point[] DIRECTION_PRIORITY = [Screen.UP, Screen.RIGHT, Screen.LEFT, Screen.DOWN];

    readonly StateSearch<GhostState> stateSearch;

    readonly int width, height;
    readonly int maxLoops;
    readonly Dictionary<Point, char> walkableGrid = [];
    Point start, exit;

    public Facility(int width, int height, int maxLoops) {
        stateSearch = new(this, maxLoops * 2);
        this.width = width;
        this.height = height;
        this.maxLoops = maxLoops;
    }

    [SuppressMessage("ReSharper", "ConvertIfStatementToSwitchStatement")]
    public void ReadGrid() {
        for (var y = 0; y < height; y++) {
            string row = Debug.ReadLine()!;
            for (var x = 0; x < width; x++) {
                char cell = row[x];
                if (cell == Cell.WALL) {
                    continue;
                }
                var point = new Point(x, y);
                walkableGrid[point] = cell;
                if (cell == Cell.START) {
                    start = point;
                } else if (cell == Cell.EXIT) {
                    exit = point;
                }
            }
        }
    }

    public GhostState ReachExit() {
        var startState = new GhostState([], []);
        startState.AddTarget(walkableGrid[exit]);
        return stateSearch.FindBest(startState)!;
    }

    bool AddLoop(GhostState state, List<Point> loop) {
        RemoveDuplicate(state, loop);
        if (state.Loops.Count > 0 && state.Loops.Last().Count != loop.Count) {
            int maxCount = Math.Max(state.Loops.Last().Count, loop.Count);
            state.Loops.ForEach(it => PadLoop(it, maxCount));
            PadLoop(loop, maxCount);
        }
        if (!AvoidCollisions(state, loop)) {
            return false;
        }
        state.Loops.Add(loop);
        return true;
    }

    /// Removes an existing loop if the new loop contains all of its switches and more.
    /// Ignoring switches that have connected doors in a loop,
    /// as robots can't unlock and go through doors in their loop.
    [SuppressMessage("ReSharper", "InvertIf")]
    void RemoveDuplicate(GhostState state, List<Point> newLoop) {
        return;
        var switches = Switches(newLoop);
        for (int i = state.Loops.Count - 1; i >= 0; i--) {
            var existingSwitches = Switches(state.Loops[i]);
            if (switches.Count > existingSwitches.Count && existingSwitches.All(switches.Contains)) {
                Debug.Log($"removed duplicate: {GhostState.Actions(state.Loops[i])}", 2);
                state.Loops.RemoveAt(i);
                break;
            }
        }
        return;

        List<char> Switches(List<Point> loop) {
            var cells = loop
                    .Select(it => walkableGrid[it])
                    .Where(it => Cell.IsSwitch(it) || Cell.IsDoor(it))
                    .ToList();
            for (int i = cells.Count - 1; i >= 0; i--) {
                char cell = cells[i];
                if (!Cell.IsSwitch(cell)) {
                    continue;
                }
                if (cells.Any(it => Cell.IsDoor(it) && it == Cell.ToDoor(cell))) {
                    cells.RemoveAt(i);
                }
            }
            return [.. cells.Where(Cell.IsSwitch)];
        }
    }

    void PadLoop(List<Point> loop, int length) {
        while (loop.Count < length) {
            loop.Insert(0, start);
        }
    }

    /// Simple collision avoidance, checks only one collision and tries to resolve it.
    /// If it can't, it fails
    [SuppressMessage("ReSharper", "InvertIf")]
    bool AvoidCollisions(GhostState state, List<Point> loop) {
        if (HasCollision(out var collision, loop, state)) {
            for (int i = collision.i; i < loop.Count; i++) {
                if (loop[i] != state.Loops[collision.j][i]) {
                    loop.Insert(i, loop[i]);
                    state.Loops.ForEach(it => PadLoop(it, loop.Count));
                    break;
                }
            }
        }
        return !HasCollision(out _, loop, state);
    }

    [SuppressMessage("ReSharper", "InvertIf")]
    bool HasCollision(out (int i, int j) collision, List<Point> loop, GhostState state) {
        collision = default;
        for (var i = 0; i < loop.Count; i++) {
            var point = loop[i];
            if (point == start) {
                continue;
            }
            for (var j = 0; j < state.Loops.Count; j++) {
                if (state.Loops[j][i] == point) {
                    collision = (i, j);
                    Debug.Log($"found collision in ghostLoops[{j}] of state", 1);
                    Debug.Log(state);
                    Debug.Log($"with loop[{i}]: {GhostState.Actions(loop)}", 1);
                    return true;
                }
            }
        }
        return false;
    }

    IEnumerable<Point> Next(Point current, GhostState state) {
        var unlockedDoors = UnlockedDoors(state);
        return Screen.Directions4
                .Select(it => current + it)
                .Where(it => {
                    if (!walkableGrid.TryGetValue(it, out char cell)) {
                        return false;
                    }
                    return !Cell.IsDoor(cell) || unlockedDoors.Contains(cell);
                })
                .OrderBy(it => Array.IndexOf(DIRECTION_PRIORITY, it - current));
    }

    IEnumerable<GhostState> IGame<GhostState>.Next(GhostState current, int depth) {
        if (current.Loops.Count == maxLoops) {
            yield break;
        }
        var foundTarget = false;
        int startIndex = current.Targets.Count == 1 ? 0 : 1;
        for (int i = current.Targets.Count - 1; i >= startIndex; i--) {
            var found = FindTarget(current, i, depth);
            if (found == null) {
                continue;
            }
            found.Info = "found";
            yield return found;
            foundTarget = true;
            var foundAndCombined = FindTargetAndCombine(current, i, depth);
            if (foundAndCombined != null) {
                foundAndCombined.Info = "foundAndCombined";
                yield return foundAndCombined;
            }
        }
        if (foundTarget && depth > 0) {
            yield break;
        }
        var unlockedDoors = UnlockedDoors(current);
        var lockedDoors = walkableGrid.Values.Where(it => Cell.IsDoor(it) && !unlockedDoors.Contains(it)).ToHashSet();
        // todo: refactor
        // i added this condition to not look for targets that were found above
        // b was found above, do we need to go to a first?
        if (current.Targets.Count <= 0) {
            yield break;
        }
        char unreachableTarget = current.Targets.Last();
        var target = walkableGrid.First(it => it.Value == unreachableTarget).Key;
        // Console.Clear();
        // Pathfinding<Point>.log = it => {
        //     Console.ForegroundColor = ConsoleColor.Red;
        //     Console.SetCursorPosition(it.X, it.Y);
        //     Console.Write('1');
        //     Test.Step();
        // };

        HashSet<char> foundTargets = [];
        for (var _ = 0; _ < lockedDoors.Count; _++) {
            var shortest = Pathfinding<Point>.Shortest(start, target, NextCell).FirstOrDefault();
            if (shortest == null) {
                continue;
            }
            foreach (char cell in shortest.Select(it => walkableGrid[it])) {
                if (!Cell.IsDoor(cell)
                        || unlockedDoors.Contains(cell)
                        || current.Targets.Contains(Cell.ToSwitch(cell))) {
                    continue;
                }
                if (!lockedDoors.Remove(cell)) {
                    continue;
                }
                foundTargets.Add(cell);
                var pathState = current.Copy();
                pathState.AddTarget(Cell.ToSwitch(cell));
                pathState.Info = $"path to {unreachableTarget}";
                yield return pathState;
                if (lockedDoors.Count < 0) {
                    yield break;
                }
            }
        }

        IEnumerable<Point> NextCell(Point point) {
            foreach (var direction in Screen.Directions4) {
                var nextPoint = point + direction;
                if (!walkableGrid.TryGetValue(nextPoint, out char nextCell) || foundTargets.Contains(nextCell)) {
                    continue;
                }
                yield return nextPoint;
            }
        }
        
        if (false) {
            var paths = Pathfinding<Point>.Shortest(start, target, lol => Screen.Directions4
                    .Select(it => lol + it)
                    .Where(walkableGrid.ContainsKey));

            // so i find many paths to target
            // maybe i need to map these paths to only doors
            // then take 2?
            // var max = 2;
            // var all = Pathfinding<Point>.All(start, target, lol => Screen.Directions4
            //         .Select(it => lol + it)
            //         .Where(walkableGrid.ContainsKey));
            foreach (var path in paths) {
                foreach (char cell in path.Select(it => walkableGrid[it])) {
                    // so i take locked doors on the way to target
                    // and check that their switches are not yet in targets
                    if (!Cell.IsDoor(cell)
                            || unlockedDoors.Contains(cell)
                            || current.Targets.Contains(Cell.ToSwitch(cell))) {
                        continue;
                    }
                    if (!lockedDoors.Remove(cell)) {
                        continue;
                    }
                    var pathState = current.Copy();
                    // Test.Log((string.Join(", ", lockedDoors), cell));
                    // lockedDoors.Remove(cell);
                    // Test.Log(string.Join(", ", lockedDoors), 1);
                    // Test.Step();
                    pathState.AddTarget(Cell.ToSwitch(cell));
                    pathState.Info = $"path to {unreachableTarget}";
                    yield return pathState;
                    if (lockedDoors.Count < 0) {
                        yield break;
                    }
                }
            }
        }

        // foreach (var path in PathsTo(unreachableTarget, current, depth)) {
        //     var doors = path.Skip(1).SkipLast(1)
        //             .Select(it => it.Id)
        //             .Where(it => !unlockedDoors.Contains(it))
        //             .Where(it => !current.Targets.Contains(Cell.ToSwitch(it)))
        //             .ToList();
        //     foreach (var doorOrders in Permutations(doors)) {
        //         var pathState = current.Copy();
        //         foreach (char door in doorOrders) {
        //             lockedDoors.Remove(door);
        //             pathState.AddTarget(Cell.ToSwitch(door));
        //         }
        //         pathState.Info = $"path to {unreachableTarget}";
        //         yield return pathState;
        //     }
        // }
    }

    GhostState? FindTarget(GhostState state, int index, int depth) {
        char target = state.Targets[index];
        Debug.Log($"searching {target} (depth {depth})", depth);
        var loop = Pathfinding<Point>.Shortest(start, it => walkableGrid[it] == target, it => Next(it, state)).FirstOrDefault();
        if (loop == null) {
            return null;
        }
        var copy = state.Copy();
        Debug.Log($"found {target} using {GhostState.Actions(loop)} (depth {depth})", depth + 1, ConsoleColor.Blue);
        if (!AddLoop(copy, loop)) {
            return null;
        }
        copy.RemoveTarget(index);
        return copy;
    }

    GhostState? FindTargetAndCombine(GhostState state, int index, int depth) {
        if (state.Loops.Count <= 0) {
            return null;
        }
        var source = state.Loops.Last().Last();
        char target = state.Targets[index];
        var loop = Pathfinding<Point>.Shortest(source, it => walkableGrid[it] == target, it => Next(it, state)).First();
        if (loop.Any(it => walkableGrid[it] == Cell.ToDoor(walkableGrid[source]))) {
            return null;
        }
        var copy = state.Copy();
        Debug.Log($"found {target} from {walkableGrid[source]} using {GhostState.Actions(loop)} (depth {depth})",
                depth + 1, ConsoleColor.Blue);
        loop = [.. copy.Loops.Last(), .. loop.Skip(1)];
        Debug.Log($"combined: {GhostState.Actions(loop)} (depth {depth})", depth + 2, ConsoleColor.Blue);
        copy.Loops.RemoveAt(copy.Loops.Count - 1);
        if (!AddLoop(copy, loop)) {
            return null;
        }
        copy.RemoveTarget(index);
        return copy;
    }

    static IEnumerable<List<T>> Permutations<T>(List<T> items) {
        if (items.Count <= 1) {
            yield return items;
            yield break;
        }
        for (var i = 0; i < items.Count; i++) {
            var rest = items.Where((_, index) => index != i).ToList();
            foreach (var permutation in Permutations(rest)) {
                yield return [.. permutation.Prepend(items[i])];
            }
        }
    }

    HashSet<char> UnlockedDoors(GhostState state) {
        var unlockedDoors = state.Loops
                .SelectMany(it => it)
                .Select(it => walkableGrid[it])
                .Where(Cell.IsSwitch)
                .Select(Cell.ToDoor);
        return [.. unlockedDoors];
    }

    bool IGame<GhostState>.HasReachedEnd(GhostState state) {
        return state.Loops.Count > 0 && exit == state.Loops.Last().Last();
    }
}

static class Cell {
    public const char START = 'S';
    public const char EXIT = 'E';
    public const char WALL = '#';
    public const char FLOOR = '.';

    public static bool IsSwitch(char c) => char.IsLower(c);
    public static bool IsDoor(char c) => c is not (START or EXIT) && char.IsUpper(c);
    public static char ToSwitch(char c) => char.ToLower(c);
    public static char ToDoor(char c) => char.ToUpper(c);
}

readonly record struct Point(int X, int Y) {
    public static int ManhattanDistance(Point a, Point b) {
        return Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y);
    }

    public static Point operator +(Point a, Point b) => new(a.X + b.X, a.Y + b.Y);
    public static Point operator -(Point a, Point b) => new(a.X - b.X, a.Y - b.Y);

    public override string ToString() => $"{X},{Y}";
}

static class Screen {
    public static readonly Point UP = new(0, -1);
    public static readonly Point DOWN = new(0, 1);
    public static readonly Point LEFT = new(-1, 0);
    public static readonly Point RIGHT = new(1, 0);

    public static Point[] Directions4 { get; } = [RIGHT, LEFT, UP, DOWN];

    public static char ToChar(Point direction) => direction switch {
        _ when direction == UP => 'U',
        _ when direction == DOWN => 'D',
        _ when direction == LEFT => 'L',
        _ when direction == RIGHT => 'R',
        _ => 'W'
    };
}

static class Pathfinding<T> where T : IEquatable<T> {
    public static Action<T>? log;

    /// BFS to end
    public static IEnumerable<List<T>> Shortest(T start, T end, Func<T, IEnumerable<T>> getNext, int max = 1) {
        return Shortest(start, it => it.Equals(end), getNext, max);
    }

    /// BFS to endPredicate
    public static IEnumerable<List<T>> Shortest(T start, Predicate<T> endPredicate,
            Func<T, IEnumerable<T>> getNext, int max = 1) {
        Dictionary<T, T> parents = [];
        Queue<T> queue = [];
        HashSet<T> visited = [];
        queue.Enqueue(start);
        visited.Add(start);
        while (queue.TryDequeue(out var current)) {
            log?.Invoke(current);
            if (endPredicate(current)) {
                yield return Reconstruct(parents, start, current);
                if (--max <= 0) {
                    break;
                }
                visited.Remove(current);
                continue;
            }
            foreach (var next in getNext(current)) {
                if (!visited.Add(next)) {
                    continue;
                }
                queue.Enqueue(next);
                parents[next] = current;
            }
        }
    }

    static List<T> Reconstruct(Dictionary<T, T> parents, T start, T end) {
        var path = new List<T>();
        var current = end;
        while (!current.Equals(start)) {
            path.Add(current);
            current = parents[current];
        }
        path.Add(start);
        path.Reverse();
        return path;
    }

    /// DFS/Backtracking
    public static IEnumerable<List<T>> All(T start, T end, Func<T, IEnumerable<T>> getNext) {
        return All(start, end, getNext, [start], [start]);
    }

    static IEnumerable<List<T>> All(T current, T end,
            Func<T, IEnumerable<T>> getNext, List<T> path, HashSet<T> visited) {
        if (current.Equals(end)) {
            yield return [.. path];
            yield break;
        }
        foreach (var next in getNext(current)) {
            if (visited.Contains(next)) {
                continue;
            }
            foreach (var result in All(next, end, getNext, [.. path, next], [.. visited, next])) {
                yield return result;
            }
        }
    }
}

class StateSearch<T>(IGame<T> game, int depthMax) where T : IState<T>, IEquatable<T> {
    readonly HashSet<T> visited = [];

    /// DFS/Backtracking
    public T? FindBest(T start) {
        visited.Clear();
        visited.Add(start);
        return FindBest(start, 0);
    }

    T? lastBest;

    T? FindBest(T current, int depth) {
        if (game.HasReachedEnd(current)) {
            return current;
        }
        if (depth > depthMax) {
            return default;
        }
        T? best = default;
        foreach (var next in game.Next(current, depth)) {
            if (!visited.Add(next)) {
                continue;
            }
            Debug.Log($"next: {next.Steps} ({next.Info}) (depth {depth})", depth, group: 1);
            Debug.Log(next);
            // Test.Step();
            var nextBest = FindBest(next, depth + 1);
            if (nextBest == null) {
                continue;
            }
            if (best == null || nextBest.IsBetterThan(best)) {
                best = nextBest;
                Debug.Log($"best: {best.Steps} (depth {depth})", depth, group: 1, color: ConsoleColor.Blue);
                if (!best.Equals(lastBest)) {
                    Debug.Log("new best:", depth + 1, group: 1, color: ConsoleColor.Blue);
                    Debug.Log(best, group: 1, color: ConsoleColor.Blue);
                    lastBest = best;
                }
            }
        }
        return best;
    }
}

interface IGame<TState> {
    IEnumerable<TState> Next(TState current, int depth);
    bool HasReachedEnd(TState state);
}

interface IState<in T> where T : IState<T> {
    public string Steps { get; }
    public string Info { get; }
    bool IsBetterThan(T other);
}

static class Debug {
    const int TAB_LENGTH = 2;

    public static bool Enabled { get; set; }
    public static int? Group { get; set; }

    /// Reads the line from Console and also writes it to Console.Error
    public static string? ReadLine() {
        string? line = Console.ReadLine();
        Console.Error.WriteLine(line);
        return line;
    }

    public static void Log(object? line = null, int tab = 0, ConsoleColor? color = null, int group = 0) {
        if (!Enabled) {
            return;
        }
        if (Group != null && Group != group) {
            return;
        }
        Console.ForegroundColor = color ?? ConsoleColor.Red;
        var padding = new string(' ', tab * TAB_LENGTH);
        var log = $"{padding}{line}";
        Console.Error.WriteLine(log);
        Test.Log(log);
        Console.ResetColor();
    }
}

static class Test {
    const string CASE_FILE = "../Test.cases";
    const string LOG_FILE = "../Test.log";
    const int TAB_LENGTH = 2;

    public static bool StepEnabled { get; set; } = true;
    public static string? From { get; set; }
    public static string? Until { get; set; }
    public static bool LogEnabled { get; set; } = true;

    public static void Run(Action<Func<string>> action) {
        Console.OutputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        File.WriteAllText(LOG_FILE, null);
        string cases = ReadCases();
        Console.SetIn(new StringReader(cases));
        var totalTime = 0L;
        while (Console.In.Peek() != -1) {
            var stopwatch = Stopwatch.StartNew();
            string name = Console.ReadLine()!;
            LogInternal(name, console: true, color: ConsoleColor.Cyan);
            var expected = ReadUntilNewLine;
            try {
                action(expected);
            } catch (Exception e) {
                LogInternal(e, console: true, ConsoleColor.Red);
                break;
            }
            finally {
                long time = stopwatch.ElapsedMilliseconds;
                totalTime += time;
                LogInternal($"Test took {time}ms", console: true);
            }
            LogInternal(console: true);
        }
        LogInternal($"All tests took {totalTime}ms", console: true);
    }

    static string ReadCases() {
        string cases = File.ReadAllText(CASE_FILE);
        string[] lines = cases.ReplaceLineEndings(Environment.NewLine).Split(Environment.NewLine);
        if (From != null) {
            int start = Array.IndexOf(lines, From);
            if (start < 0) {
                throw new InvalidOperationException($"Line '{From}' not found");
            }
            lines = lines[start..];
        }
        if (Until != null) {
            int end = Array.IndexOf(lines, Until);
            if (end < 0) {
                throw new InvalidOperationException($"Line '{Until}' not found");
            }
            lines = lines[..end];
        }
        cases = string.Join(Environment.NewLine, lines);
        return cases;
    }

    static string ReadUntilNewLine() {
        List<string> lines = [];
        for (string line; !string.IsNullOrEmpty(line = Console.ReadLine()!);) {
            lines.Add(line);
        }
        return string.Join(Environment.NewLine, lines);
    }

    public static void Step() {
        if (!StepEnabled) {
            return;
        }
        Console.ReadKey();
    }

    [Conditional("DEBUG")]
    public static void Log(object? line = null, int tab = 0, bool console = true, ConsoleColor? color = null) {
        if (!LogEnabled) {
            return;
        }
        var padding = new string(' ', tab * TAB_LENGTH);
        LogInternal($"{padding}{line}", console, color ?? ConsoleColor.Red);
    }

    static void LogInternal(object? line = null, bool console = false, ConsoleColor? color = null) {
        File.AppendAllText(LOG_FILE, $"{line}{Environment.NewLine}");
        if (!console) {
            return;
        }
        if (color != null) {
            Console.ForegroundColor = color.Value;
        }
        Console.Error.WriteLine(line);
        Console.ResetColor();
    }
}

static class Assert {
    public static bool Throw { get; set; } = true;

    public static void ActualEqualsExpected(object actual, object expected) {
        bool equals = Equals(actual.ToString(), expected.ToString());
        Console.WriteLine(equals ? $"✅ {actual}" : $"❌ found {actual}, but expected {expected}");
        if (!equals && Throw) {
            throw new Exception();
        }
    }
}

static class Perf {
    static long ticks, calls;

    public static long Start() => Stopwatch.GetTimestamp();

    public static void Stop(long start) {
        ticks += Stopwatch.GetTimestamp() - start;
        calls++;
    }

    public static void Report(string name) {
        var total = Stopwatch.GetElapsedTime(0, ticks);
        Console.Error.WriteLine(
                $"{name}: {total.TotalMilliseconds:F1}ms total, {calls} calls, "
                + $"{total.TotalMilliseconds * 1000 / calls:F2}µs/call");
    }
}
