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
        string[] inputs = Console.ReadLine()!.Split(' ');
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

    void Visit(Room room, int[] adjacentRooms, List<Hazard> adjacentHazards) {
        if (!visited.Add(room.Id)) {
            return;
        }
        if (room.Neighbors.Count == 0) {
            foreach (int adjacentRoom in adjacentRooms) {
                room.Neighbors.Add(adjacentRoom);
            }
            room.SetSafe();
        }
        if (adjacentHazards.Count > 0) {
            foreach (var adjacentRoom in adjacentRooms.Select(id => rooms[id])) {
                if (adjacentRoom.IsSafe) {
                    continue;
                }
                foreach (var hazard in adjacentHazards) {
                    adjacentRoom.IncreaseHazard(hazard);
                }
            }
        } else {
            foreach (int adjacentRoom in adjacentRooms) {
                rooms[adjacentRoom].SetSafe();
                if (toVisit.Add(adjacentRoom)) {
                    Debug.Log($"toVisit: {adjacentRoom}");
                }
            }
        }
    }

    string NextAction(Room currentRoom) {
        if (TryNextRoom(currentRoom.Id, out int next)) {
            return $"MOVE {next}";
        }
        var mumpusRoom = rooms.OrderByDescending(it => it.Hazards?.GetValueOrDefault(Hazard.Mumpus) ?? 0).First();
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
        int nextRoomToVisit = NextToVisit();
        if (nextRoomToVisit != -1) {
            nextRoom = nextRoomToVisit;
            return true;
        }
        Debug.Log("visited rooms");
        foreach (var room in rooms) {
            Debug.Log($"{room.Id}, {(room.Hazards == null ? "null" : string.Join(", ", room.Hazards))}", 1);
            if (room.Hazards?.Count == 1 && room.Hazards.First().Value == 1) {
                toVisit.Add(room.Id);
                Debug.Log("is least hazardous", 2);
            }
        }
        nextRoom = NextToVisit();
        return nextRoom != -1;

        int NextToVisit() => toVisit.FirstOrDefault(it => !visited.Contains(it), -1);
    }

    IEnumerable<int> Next(int current) => rooms[current]
            .Neighbors.Select(id => rooms[id])
            .OrderBy(room => room.Hazards!.Sum(it => it.Value))
            .Select(it => it.Id);
}

record Room(int Id, HashSet<int> Neighbors) {
    public Dictionary<Hazard, int>? Hazards { get; private set; }
    public bool IsSafe => Hazards is { Count: 0 };

    public void SetSafe() => Hazards = [];

    public void IncreaseHazard(Hazard hazard) {
        Hazards ??= [];
        int count = Hazards.GetValueOrDefault(hazard);
        Hazards[hazard] = count + 1;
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
