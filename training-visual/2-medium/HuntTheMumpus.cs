using System;
using System.Collections.Generic;
using System.Linq;

// https://www.codingame.com/training/medium/hunt-the-mumpus
var game = new Game();
game.Init();
while (true) {
    game.Round();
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

    public void Round() {
        int currentRoom = int.Clamp(int.Parse(Console.ReadLine()!), 0, rooms.Length);
        visited.Add(currentRoom);
        var room = rooms[currentRoom];
        int[] adjacentRooms = [.. Console.ReadLine()!.Split(' ').Select(int.Parse)];
        var adjacentRoomState = ReadAdjacentState();
        if (room.Neighbors.Count == 0) {
            foreach (int adjacentRoom in adjacentRooms) {
                room.Neighbors.Add(adjacentRoom);
            }
            room.State = RoomState.Safe;
        }
        if ((adjacentRoomState & RoomState.Hazard) != 0) {
            foreach (var adjacentRoom in adjacentRooms.Select(id => rooms[id])) {
                if (adjacentRoom.State == RoomState.Safe) {
                    continue;
                }
                adjacentRoom.State |= adjacentRoomState;
                Debug.Log($"{adjacentRoom.Id}, {adjacentRoom.State}");
            }
        } else {
            foreach (int adjacentRoom in adjacentRooms) {
                rooms[adjacentRoom].State = RoomState.Safe;
                toVisit.Add(adjacentRoom);
            }
        }
        // MOVE roomId | SHOOT roomId
        Console.WriteLine($"MOVE {NextRoom(room)}");
    }

    static RoomState ReadAdjacentState() {
        const string isAround = "1";
        string[] adjacentHazards = Console.ReadLine()!.Split(' ');
        var state = RoomState.Unknown;
        if (adjacentHazards[0] == isAround) {
            state |= RoomState.MaybeBets;
        }
        if (adjacentHazards[1] == isAround) {
            state |= RoomState.MaybeShaft;
        }
        if (adjacentHazards[2] == isAround) {
            state |= RoomState.MaybeMumpus;
        }
        return state;
    }

    int NextRoom(Room currentRoom) {
        int nextRoom = toVisit.FirstOrDefault(it => !visited.Contains(it), -1);
        if (nextRoom == -1) {
            foreach (var room in rooms) {
                Debug.Log($"{room.Id}, {room.State}, {(int)room.State:B}");
            }
        }
        if (currentRoom.Neighbors.Contains(nextRoom)) {
            return nextRoom;
        }
        var path = Pathfinding<int>.Shortest(currentRoom.Id, nextRoom, Next)!;
        return path[1];
    }

    IEnumerable<int> Next(int current) => rooms[current]
            .Neighbors.Select(id => rooms[id])
            .Where(it => it.State == RoomState.Safe)
            .Select(it => it.Id);
}

record Room(int Id, HashSet<int> Neighbors) {
    public RoomState State { get; set; }
}

[Flags]
enum RoomState {
    Unknown = 0b_0000,
    Safe = 0b_0001,
    MaybeBets = 0b_0010,
    MaybeShaft = 0b_0100,
    MaybeMumpus = 0b_1000,
    Hazard = MaybeBets | MaybeShaft | MaybeMumpus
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
