using System;
using System.Collections.Generic;
using System.Linq;

// https://www.codingame.com/training/medium/hunt-the-mumpus
var game = new Game();
game.Init();
while (true) {
    Console.WriteLine(game.RoundAction());
}

class Game {
    Room[] rooms = null!;
    int bats, shafts;
    readonly HashSet<int> toVisit = [];
    readonly HashSet<int> visited = [];

    public void Init() {
        string[] inputs = Debug.ReadLine()!.Split(' ');
        int roomCount = int.Clamp(int.Parse(inputs[0]), 8, 30);
        rooms = [.. Enumerable.Range(0, roomCount).Select(id => new Room(id, []))];
        bats = int.Clamp(int.Parse(inputs[1]), 0, 11);
        shafts = int.Clamp(int.Parse(inputs[2]), 0, 6);
    }

    public string RoundAction() {
        int currentRoom = int.Clamp(int.Parse(Console.ReadLine()!), 0, rooms.Length);
        int[] adjacentRooms = [.. Console.ReadLine()!.Split(' ').Select(int.Parse)];
        var adjacentHazards = ReadAdjacentHazards();
        var room = rooms[currentRoom];
        Visit(room, adjacentRooms, adjacentHazards);
        return NextAction(room);
    }

    static List<Hazard> ReadAdjacentHazards() {
        const string isAround = "1";
        string[] adjacentHazards = Console.ReadLine()!.Split(' ');
        List<Hazard> hazards = [];
        if (adjacentHazards[0] == isAround) {
            hazards.Add(Hazard.Bats);
        }
        if (adjacentHazards[1] == isAround) {
            hazards.Add(Hazard.Shaft);
        }
        if (adjacentHazards[2] == isAround) {
            hazards.Add(Hazard.Mumpus);
        }
        return hazards;
    }

    // todo: refactor
    void Visit(Room room, int[] adjacentRooms, List<Hazard> adjacentHazards) {
        if (!visited.Add(room.Id)) {
            return;
        }
        if (room.Neighbors.Count == 0) {
            foreach (int adjacentRoom in adjacentRooms) {
                room.Neighbors.Add(adjacentRoom);
            }
            room.IsSafe = true;
        }
        if (adjacentHazards.Count > 0) {
            foreach (var adjacentRoom in adjacentRooms.Select(id => rooms[id])) {
                if (adjacentRoom.IsSafe) {
                    continue;
                }
                foreach (var hazard in adjacentHazards) {
                    if (!adjacentRoom.HazardClues.TryGetValue(hazard, out var sources)) {
                        adjacentRoom.HazardClues[hazard] = sources = [];
                    }
                    sources.Add(room.Id);
                }
            }
            if (rooms.Count(it => it.HazardProbability > 0) == bats + shafts + 1) {
                MarkRemainingRooms();
            }
        } else {
            foreach (int adjacentRoom in adjacentRooms) {
                rooms[adjacentRoom].IsSafe = true;
                if (toVisit.Add(adjacentRoom)) {
                    Debug.Log($"toVisit: {adjacentRoom}");
                }
            }
        }
    }

    // todo: remove if it remains unused
    void MarkRemainingRooms() {
        return;
        Debug.Log("yolo rooms");
        foreach (var room in rooms) {
            Debug.Log(room, 1);
        }
        // foreach (var room in rooms.Where(it => it.Hazards!.ContainsValue(2))) {
        //     var hazard = room.Hazards!.First(it => it.Value == 2).Key;
        //     room.Hazards = [];
        //     room.Hazards[hazard] = 3;
        // }
    }

    string NextAction(Room currentRoom) {
        if (TryNextRoom(currentRoom.Id, out int next)) {
            return $"MOVE {next}";
        }
        var mumpusRoom = rooms
                .Where(it => it.HazardClues.ContainsKey(Hazard.Mumpus))
                .OrderByDescending(it => it.HazardClues[Hazard.Mumpus].Count)
                .First();
        return $"SHOOT {mumpusRoom.Id}";
    }

    bool TryNextRoom(int current, out int next) {
        if (!TryNextRoomToVisit(out int nextRoom)) {
            next = 0;
            return false;
        }
        var path = Pathfinding<int>.Shortest(current, nextRoom, Next)!;
        next = path[1];
        return true;
    }

    bool TryNextRoomToVisit(out int nextRoom) {
        int nextRoomToVisit = toVisit.FirstOrDefault(it => !visited.Contains(it), -1);
        if (nextRoomToVisit != -1) {
            nextRoom = nextRoomToVisit;
            return true;
        }
        Debug.Log("rooms");
        foreach (var room in rooms) {
            Debug.Log(room, 1);
        }
        int leastHazardousRoom = rooms
                .Where(it => !visited.Contains(it.Id) && it.HazardClues.Count > 0)
                .Where(it => !it.HazardClues.Values.Any(sources => sources.Count is 2 or 3))
                .Where(it => !it.HazardClues.ContainsKey(Hazard.Mumpus))
                .OrderBy(it => it.HazardProbability)
                .Select(it => it.Id)
                .FirstOrDefault(-1);
        nextRoom = leastHazardousRoom;
        if (leastHazardousRoom != -1) {
            toVisit.Add(leastHazardousRoom);
            Debug.Log($"toVisit: {leastHazardousRoom}");
            return true;
        }
        return false;
    }

    IEnumerable<int> Next(int current) => rooms[current]
            .Neighbors.Select(id => rooms[id])
            .OrderBy(it => it.HazardProbability)
            .Select(it => it.Id);
}

record Room(int Id, HashSet<int> Neighbors) {
    public Dictionary<Hazard, List<int>> HazardClues { get; } = [];

    public float HazardProbability => HazardClues.Count == 0
            ? 0
            : HazardClues.Max(it => (float)it.Value.Count / Enum.GetValues<Hazard>().Length / HazardClues.Count);

    public bool IsSafe { get; set; }

    public override string ToString() {
        var clues = HazardClues.Select(it => $"{it.Key}: [{string.Join(", ", it.Value)}]");
        return $"{Id}, {HazardProbability:F1}, {string.Join(", ", clues)}";
    }
}

enum Hazard {
    Bats,
    Shaft,
    Mumpus
}

static class Pathfinding<T> where T : IEquatable<T> {
    /// BFS to end
    public static List<T>? Shortest(T start, T end, Func<T, IEnumerable<T>> getNext) {
        Dictionary<T, T> parents = [];
        Queue<T> queue = [];
        HashSet<T> visited = [];
        queue.Enqueue(start);
        visited.Add(start);
        while (queue.TryDequeue(out var current)) {
            if (current.Equals(end)) {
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
