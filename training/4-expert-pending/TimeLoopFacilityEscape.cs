using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Text;

#if DEBUG
Test.StepEnabled = false;
Debug.Enabled = false;
Debug.GroupMask = LogGroups.SEARCH;
Debug.Forward = (line, tab, color) => Test.Log(line, tab, color: color);
Test.From = "33 Symphony No 5";
Test.Until = "34 Validator 17";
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
    facility.BuildConnections();
    var actions = facility.ReachExit();
#if DEBUG
    Assert.ActualEqualsExpected(actions, expected());
    foreach (string report in Perf.Report()) {
        Test.Log(report);
    }
});
#else
    Console.WriteLine(actions);
#endif

record GhostState(List<List<Point>> Loops, List<char> Targets) : IState<GhostState> {
    public string Steps { get; private set; } = string.Empty;
    public string Info { get; set; } = string.Empty;
    public int Turns => Loops.Count == 0 ? 0 : Loops.First().Count;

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
        Perf.Start("IsBetterThan");
        var actions = Actions();
        var otherActions = other.Actions();
        Debug.Log($"is this: ({Steps})", 1, group: LogGroups.GHOST_STATE);
        Debug.Log(this, group: LogGroups.GHOST_STATE);
        Debug.Log($"better than other: ({other.Steps})", 1, group: LogGroups.GHOST_STATE);
        Debug.Log(other, group: LogGroups.GHOST_STATE);
        bool result = Result();
        Debug.Log($"result: {result}", 1, group: LogGroups.GHOST_STATE);
        return result;

        bool Result() {
            int turns = Turns.CompareTo(other.Turns);
            if (turns != 0) {
                Perf.Stop("IsBetterThan");
                return turns < 0;
            }
            int loops = Loops.Count.CompareTo(other.Loops.Count);
            if (loops != 0) {
                Perf.Stop("IsBetterThan");
                return loops < 0;
            }
            for (var i = 0; i < actions.Count; i++) {
                if (actions[i] == otherActions[i]) {
                    continue;
                }
                Perf.Stop("IsBetterThan");
                return string.Compare(actions[i], otherActions[i], StringComparison.Ordinal) > 0;
            }
            Perf.Stop("IsBetterThan");
            return false;
        }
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

    /// Walkable grid
    readonly Dictionary<Point, char> grid = [];

    readonly Dictionary<char, Node> graph = [];
    Point start, exit;
    readonly Dictionary<(string, char), List<Point>?> pathsFromStart = [];
    readonly Dictionary<(Point, string, char), List<Point>?> pathsFromSource = [];
    readonly Dictionary<char, List<List<Node>>> pathsToTargets = [];

    public Facility(int width, int height, int maxLoops) {
        stateSearch = new(this, maxLoops * 2 + 1);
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
                grid[point] = cell;
                if (cell == Cell.START) {
                    start = point;
                } else if (cell == Cell.EXIT) {
                    exit = point;
                }
            }
        }
    }

    public void BuildConnections() {
        foreach ((var point, char cell) in grid) {
            if (cell is not Cell.FLOOR) {
                graph.Add(cell, new Node(cell, point));
            }
        }
        foreach ((char idI, var nodeI) in graph) {
            foreach ((char idJ, var nodeJ) in graph) {
                if (idI == idJ) {
                    continue;
                }
                var path = Pathfinding<Point>.Shortest(nodeI.Point, nodeJ.Point, current => Screen.Directions4
                        .Select(it => current + it)
                        .Where(it => it == nodeJ.Point || grid.TryGetValue(it, out char cell) && !Cell.IsDoor(cell)));
                if (path == null) {
                    continue;
                }
                nodeI.Connections.Add(nodeJ.Id);
                nodeJ.Connections.Add(nodeI.Id);
            }
        }
    }

    public GhostState ReachExit() {
        var startState = new GhostState([], []);
        startState.AddTarget(grid[exit]);
        return stateSearch.FindBest(startState)!;
    }

    bool AddLoop(GhostState state, List<Point> loop) {
        RemoveDuplicate(state, loop);
        if (state.Turns != loop.Count) {
            int maxCount = Math.Max(state.Turns, loop.Count);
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
                    .Select(it => grid[it])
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

    IEnumerable<Point> Next(Point current, HashSet<char> unlockedDoors) {
        return Screen.Directions4
                .Select(it => current + it)
                .Where(it => {
                    if (!grid.TryGetValue(it, out char cell)) {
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
        for (int i = current.Targets.Count - 1; i >= 0; i--) {
            Perf.Start("FindTarget");
            var found = FindTarget(current, i, depth);
            Perf.Stop("FindTarget");
            if (found == null) {
                continue;
            }
            found.Info = "found";
            yield return found;
            foundTarget = true;
            Perf.Start("FindTargetAndCombine");
            var foundAndCombined = FindTargetAndCombine(current, i, depth);
            Perf.Stop("FindTargetAndCombine");
            if (foundAndCombined != null) {
                foundAndCombined.Info = "foundAndCombined";
                yield return foundAndCombined;
            }
        }
        if (foundTarget && depth > 0) {
            yield break;
        }
        var unlockedDoors = UnlockedDoors(current.Loops);
        char unreachableTarget = current.Targets.Last();
        foreach (var path in PathsTo(unreachableTarget, current, depth)) {
            var doors = path.Skip(1).SkipLast(1)
                    .Select(it => it.Id)
                    .Where(it => !unlockedDoors.Contains(it))
                    .Where(it => !current.Targets.Contains(Cell.ToSwitch(it)))
                    .ToList();
            foreach (var doorOrders in Permutations(doors)) {
                var pathState = current.Copy();
                foreach (char door in doorOrders) {
                    pathState.AddTarget(Cell.ToSwitch(door));
                }
                pathState.Info = $"path to {unreachableTarget}";
                yield return pathState;
            }
        }
    }

    GhostState? FindTarget(GhostState state, int index, int depth) {
        char target = state.Targets[index];
        Debug.Log($"searching {target} (depth {depth})", depth);
        Perf.Start("FindTarget.Path");
        var unlockedDoors = UnlockedDoors(state.Loops);
        var cacheKey = (string.Concat(unlockedDoors), target);
        if (!pathsFromStart.TryGetValue(cacheKey, out var loop)) {
            Perf.Start("FindTarget.Shortest");
            // loop = Pathfinding<Point>.Shortest(start, it => grid[it] == target, it => Next(it, unlockedDoors));
            var end = grid.First(it => it.Value == target).Key;
            loop = CostPathfinding<Point>.Shortest(start, end, (it, _) => Next(it, unlockedDoors).Select(next => (next, 1)), Point.ManhattanDistance)?.Item1;
            Perf.Stop("FindTarget.Shortest");
            pathsFromStart[cacheKey] = loop;
        }
        Perf.Stop("FindTarget.Path");
        if (loop == null) {
            return null;
        }
        loop = [.. loop];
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
        Perf.Start("FindTargetAndCombine.Path");
        var unlockedDoors = UnlockedDoors(state.Loops.SkipLast(1));
        var cacheKey = (source, string.Concat(unlockedDoors), target);
        if (!pathsFromSource.TryGetValue(cacheKey, out var loop)) {
            Perf.Start("FindTargetAndCombine.Shortest");
            // loop = Pathfinding<Point>.Shortest(source, it => grid[it] == target, it => Next(it, unlockedDoors))!;
            var end = grid.First(it => it.Value == target).Key;
            loop = CostPathfinding<Point>.Shortest(source, end, (it, _) => Next(it, unlockedDoors).Select(next => (next, 1)), Point.ManhattanDistance)?.Item1;
            Perf.Stop("FindTargetAndCombine.Shortest");
            pathsFromSource[cacheKey] = loop;
        }
        Perf.Stop("FindTargetAndCombine.Path");
        if (loop == null || loop.Any(it => grid[it] == Cell.ToDoor(grid[source]))) {
            return null;
        }
        var copy = state.Copy();
        Debug.Log($"found {target} from {grid[source]} using {GhostState.Actions(loop)} (depth {depth})",
                depth + 1, ConsoleColor.Blue);
        loop = [.. copy.Loops.Last(), .. loop.Skip(1)];
        Debug.Log($"combined: {GhostState.Actions(loop)} (depth {depth})", depth + 2, ConsoleColor.Blue);
        copy.Loops.RemoveAt(copy.Loops.Count - 1);
        if (!AddLoop(copy, loop)) {
            return null;
        }
        if (copy.Loops.Count > 1) {
            RemoveOutdatedPadding(copy);
        }
        copy.RemoveTarget(index);
        return copy;
    }

    void RemoveOutdatedPadding(GhostState state) {
        var lastLoop = state.Loops.Last();
        while (true) {
            var first = lastLoop[1];
            if (first != start) {
                return;
            }
            if (state.Loops.Any(it => it[1] != start)) {
                return;
            }
            foreach (var loop in state.Loops) {
                loop.RemoveAt(1);
            }
        }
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

    HashSet<char> UnlockedDoors(IEnumerable<List<Point>> loops) {
        var unlockedDoors = loops
                .SelectMany(it => it)
                .Select(it => grid[it])
                .Where(Cell.IsSwitch)
                .Select(Cell.ToDoor);
        return [.. unlockedDoors];
    }

    List<List<Node>> PathsTo(char target, GhostState state, int depth) {
        if (pathsToTargets.TryGetValue(target, out var paths)) {
            return paths;
        }
        Debug.Log($"can't find {target}, paths that lead there (depth {depth}):", depth + 1, group: LogGroups.PATHS_TO);
        Perf.Start("PathsTo.Shortest");
        var shortest = Pathfinding<Node>.Shortest(graph[Cell.START], graph[target], NextNode)!;
        Perf.Stop("PathsTo.Shortest");
        Perf.Start("PathsTo.All");
        var pathsToTarget = Pathfinding<Node>.All(graph[Cell.START], graph[target], NextNode, shortest.Count + 1)
                .ToList();
        Perf.Stop("PathsTo.All");
        Perf.Start("PathsTo.Processing");
        List<List<Node>> allPaths = [.. pathsToTarget.OrderBy(it => it.Count)];
        pathsToTarget = [.. allPaths];
        for (var i = 0; i < pathsToTarget.Count; i++) {
            var shorter = pathsToTarget[i].ToHashSet();
            for (int j = pathsToTarget.Count - 1; j > i; j--) {
                if (pathsToTarget[j].ToHashSet().IsSupersetOf(shorter)) {
                    pathsToTarget.RemoveAt(j);
                }
            }
        }
        // add one more path that makes #21 and #31 pass
        // todo: refactor
        if (pathsToTarget.Count > 0) {
            int length = pathsToTarget.First().Count;
            var unlockedDoors = UnlockedDoors(state.Loops);
            Pathfinding<Point>.Next next = it => Next(it, unlockedDoors);
            // #21 validator barely passes, choose both shortest paths instead?
            var nextShortest = allPaths.Where(it => it.Count == length + 1)
                    .OrderBy(it => Pathfinding<Point>.Shortest(it[^2].Point, it[^1].Point, next)!.Count);
            foreach (var list in nextShortest) {
                pathsToTarget.Add(list);
                break;
            }
        }
        Perf.Stop("PathsTo.Processing");
        foreach (var path in pathsToTarget.Select(path => path.Select(it => grid[it.Point]))) {
            Debug.Log(string.Join('-', path), depth + 2, group: LogGroups.PATHS_TO);
        }
        return pathsToTargets[target] = pathsToTarget;

        IEnumerable<Node> NextNode(Node current) => current.Connections
                .Select(id => graph[id])
                .Where(node => Cell.IsDoor(node.Id) && node.Id != Cell.ToDoor(target) || node == graph[target]);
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
    public static char ToSwitch(char c) => char.ToLowerInvariant(c);
    public static char ToDoor(char c) => char.ToUpperInvariant(c);
}

record Node(char Id, Point Point) {
    public HashSet<char> Connections { get; } = [];

    public virtual bool Equals(Node? other) => Id == other?.Id;
    public override int GetHashCode() => Id;
}

readonly record struct Point(int X, int Y) {
    public static int ManhattanDistance(Point a, Point b) {
        return int.Abs(a.X - b.X) + int.Abs(a.Y - b.Y);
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

static class CostPathfinding<T> where T : IEquatable<T> {
    public delegate IEnumerable<(T, int cost)> Next(T current, T end);
    public delegate int Heuristic(T current, T end);

    /// A*
    public static (List<T>, int cost)? Shortest(T start, T end, Next getNext, Heuristic heuristic) {
        Dictionary<T, Node> nodes = [];
        PriorityQueue<Node, (int, int)> queue = new();
        var startNode = new Node(start) {
            gCost = 0,
            hCost = heuristic(start, end)
        };
        nodes.Add(start, startNode);
        queue.Enqueue(startNode, startNode.Priority);
        while (queue.TryDequeue(out var current, out _)) {
            // ignore stale nodes
            if (current.isClosed) {
                continue;
            }
            current.isOpen = false;
            current.isClosed = true;
            if (current.value.Equals(end)) {
                return (Reconstruct(startNode, current), current.gCost);
            }
            foreach ((var nextValue, int cost) in getNext(current.value, end)) {
                if (!nodes.TryGetValue(nextValue, out var next)) {
                    nodes.Add(nextValue, next = new Node(nextValue));
                }
                if (next.isClosed) {
                    continue;
                }
                int gCost = current.gCost + cost;
                if (gCost >= next.gCost && next.isOpen) {
                    continue;
                }
                next.gCost = gCost;
                next.hCost = heuristic(nextValue, end);
                next.parent = current;
                queue.Enqueue(next, next.Priority);
                next.isOpen = true;
            }
        }
        return null;
    }

    static List<T> Reconstruct(Node start, Node end) {
        var path = new List<T>();
        var node = end;
        while (!node!.Equals(start)) {
            path.Add(node.value);
            node = node.parent;
        }
        path.Add(start.value);
        path.Reverse();
        return path;
    }

    class Node(T value) {
        public readonly T value = value;

        /// Cost from the start
        public int gCost = int.MaxValue;

        /// Cost to the end
        public int hCost;

        public Node? parent;
        public bool isOpen;
        public bool isClosed;
        int FCost => gCost + hCost;
        public (int, int) Priority => (FCost, hCost);
    }
}

static class Pathfinding<T> where T : IEquatable<T> {
    public delegate IEnumerable<T> Next(T current);

    /// BFS to end
    public static List<T>? Shortest(T start, T end, Next getNext) {
        return Shortest(start, it => it.Equals(end), getNext);
    }

    /// BFS to endPredicate
    public static List<T>? Shortest(T start, Predicate<T> endPredicate, Next getNext) {
        Dictionary<T, T> parents = [];
        Queue<T> queue = [];
        HashSet<T> visited = [];
        queue.Enqueue(start);
        visited.Add(start);
        while (queue.TryDequeue(out var current)) {
            if (endPredicate(current)) {
                return Reconstruct(parents, start, current);
            }
            foreach (var next in getNext(current)) {
                if (!visited.Add(next)) {
                    continue;
                }
                queue.Enqueue(next);
                parents[next] = current;
            }
        }
        return null;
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

    /// DFS
    public static IEnumerable<List<T>> All(T start, T end, Next getNext, int maxLength = int.MaxValue) {
        return All(start, end, getNext, [start], [start], maxLength);
    }

    static IEnumerable<List<T>> All(T current, T end, Next getNext, List<T> path, HashSet<T> visited, int maxLength) {
        if (current.Equals(end)) {
            yield return path;
            yield break;
        }
        if (path.Count == maxLength) {
            yield break;
        }
        foreach (var next in getNext(current)) {
            if (visited.Contains(next)) {
                continue;
            }
            foreach (var result in All(next, end, getNext, [.. path, next], [.. visited, next], maxLength)) {
                yield return result;
            }
        }
    }
}

class StateSearch<T>(IGame<T> game, int depthMax) where T : IState<T>, IEquatable<T> {
    readonly HashSet<T> visited = [];

    /// DFS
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
            Perf.Start("visited");
            if (!visited.Add(next)) {
                Perf.Stop("visited");
                continue;
            }
            Perf.Stop("visited");
            Debug.Log($"next: {next.Steps} ({next.Info}) (depth {depth})", depth, group: LogGroups.SEARCH);
            Debug.Log(next, group: LogGroups.SEARCH);
            Test.Step();
            var nextBest = FindBest(next, depth + 1);
            if (nextBest == null) {
                continue;
            }
            if (best == null || nextBest.IsBetterThan(best)) {
                best = nextBest;
                Debug.Log($"best: {best.Steps} (depth {depth})", depth, group: LogGroups.SEARCH,
                        color: ConsoleColor.Blue);
                if (!best.Equals(lastBest)) {
                    Debug.Log("new best:", depth + 1, group: LogGroups.SEARCH, color: ConsoleColor.Blue);
                    Debug.Log(best, group: LogGroups.SEARCH, color: ConsoleColor.Blue);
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

static class LogGroups {
    public const uint GHOST_STATE = 1u << 0;
    public const uint PATHS_TO = 1u << 1;
    public const uint SEARCH = 1u << 2;
}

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
    static readonly Dictionary<string, (long start, long ticks, long calls)> blocks = [];

    public static void Start(string block) {
        var value = blocks.GetValueOrDefault(block);
        value.start = Stopwatch.GetTimestamp();
        blocks[block] = value;
    }

    public static void Stop(string block) {
        var value = blocks.GetValueOrDefault(block);
        value.ticks += Stopwatch.GetTimestamp() - value.start;
        value.calls++;
        blocks[block] = value;
    }

    public static IEnumerable<string> Report() {
        foreach ((string block, (long _, long ticks, long calls)) in blocks) {
            var total = Stopwatch.GetElapsedTime(0, ticks);
            yield return $"{block}: {total.TotalMilliseconds:F1}ms total, {calls} calls, "
                    + $"{total.TotalMilliseconds * 1000 / calls:F2}µs/call";
        }
        blocks.Clear();
    }
}
