using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

// https://www.codingame.com/training/medium/hunt-the-mumpus
var game = new Game();
game.Init();
while (true) {
    Console.WriteLine(game.RoundAction());
}

class Game {
    List<Room> rooms = null!;
    int batCount, shafts;
    readonly HashSet<int> toVisit = [];
    readonly HashSet<int> visited = [];
    readonly HashSet<int> confirmed = [];
    readonly Dictionary<(Hazard hazard, int source), List<int>> hazardClues = [];
    readonly HashSet<int> bats = [];

    public void Init() {
        string[] inputs = Debug.ReadLine()!.Split(' ');
        int roomCount = int.Clamp(int.Parse(inputs[0]), 8, 30);
        rooms = [.. Enumerable.Range(0, roomCount).Select(id => new Room(id, []))];
        batCount = int.Clamp(int.Parse(inputs[1]), 0, 11);
        shafts = int.Clamp(int.Parse(inputs[2]), 0, 6);
    }

    public string RoundAction() {
        Debug.Log("confirmed");
        foreach (var confirmedRoom in confirmed.Select(id => rooms[id])) {
            Debug.Log(confirmedRoom, 1);
        }
        Debug.Log("hazardClues");
        foreach (var (hazardSource, candidates) in hazardClues) {
            Debug.Log($"{hazardSource}: {string.Join(", ", candidates)}", 1);
        }
        int currentRoom = int.Clamp(int.Parse(Console.ReadLine()!), 0, rooms.Count);
        List<Room> adjacentRooms = [.. Console.ReadLine()!.Split(' ').Select(int.Parse).Select(id => rooms[id])];
        var adjacentHazards = ReadAdjacentHazards();
        var room = rooms[currentRoom];
        Visit(room, adjacentRooms, adjacentHazards);
        var mumpusRoom = LikeliestRoomWith(Hazard.Mumpus);
        if (mumpusRoom == null && TryExplore(currentRoom, out int next)) {
            bool enteringBatRoom = confirmed.Contains(next);
            if (enteringBatRoom || bats.Contains(next)) {
                var nextRoom = rooms[next];
                nextRoom.HazardClues.Clear();
                nextRoom.IsSafe = true;
            }
            return $"MOVE {next}";
        }
        var path = Pathfinding<int>.Shortest(currentRoom, mumpusRoom!.Id, NextRoom)!;
        return path.Count > 2 ? $"MOVE {path[1]}" : $"SHOOT {mumpusRoom.Id}";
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

    void Visit(Room room, List<Room> adjacentRooms, List<Hazard> adjacentHazards) {
        if (!visited.Add(room.Id)) {
            return;
        }
        if (room.Neighbors.Count == 0) {
            adjacentRooms.ForEach(it => room.Neighbors.Add(it.Id));
            room.IsSafe = true;
            foreach (var candidates in hazardClues.Values) {
                candidates.Remove(room.Id);
            }
        }
        if (adjacentHazards.Count > 0) {
            AddHazardClues(room.Id, adjacentRooms, adjacentHazards);
        } else {
            foreach (int adjacentRoom in adjacentRooms.Select(it => it.Id)) {
                rooms[adjacentRoom].IsSafe = true;
                if (toVisit.Add(adjacentRoom)) {
                    Debug.Log($"Visit-toVisit: {adjacentRoom}");
                }
            }
        }
    }

    void AddHazardClues(int hazardSource, List<Room> adjacentRooms, List<Hazard> adjacentHazards) {
        foreach (var adjacentRoom in adjacentRooms.Where(it => !it.IsSafe)) {
            foreach (var hazard in adjacentHazards) {
                AddClue(hazard, hazardSource, adjacentRoom.Id);
                adjacentRoom.AddClue(hazard, hazardSource);
            }
        }
        TryConfirmHazards();
        // if (TryConfirmHazard(Hazard.Shaft, adjacentRooms, shafts == 1, out _)) {
        //     shafts--;
        // }
        // if (TryConfirmHazard(Hazard.Bats, adjacentRooms, true, out _)) {
        //     batCount--;
        // }
        // var unexploredRooms = rooms
        //         .Where(it => !visited.Contains(it.Id) && !confirmed.Contains(it.Id) && it.HazardClues.Count > 0)
        //         .ToList();
        // if (unexploredRooms.Count != batCount + shafts + 1) {
        //     return;
        // }
        // Debug.Log("enough rooms with hazards");
        // while (shafts >= 0) {
        //     if (!TryConfirmHazard(Hazard.Shaft, unexploredRooms, true, out var shaftRoom)) {
        //         return;
        //     }
        //     shafts--;
        //     unexploredRooms.Remove(shaftRoom);
        // }
    }

    void AddClue(Hazard hazard, int source, int candidate) {
        var key = (hazard, source);
        if (!hazardClues.TryGetValue(key, out var candidates)) {
            hazardClues[key] = candidates = [];
        }
        candidates.Add(candidate);
    }

    [SuppressMessage("ReSharper", "ForeachCanBePartlyConvertedToQueryUsingAnotherGetEnumerator")]
    void TryConfirmHazards() {
        var batRoom = LikeliestRoomWith(Hazard.Bats);
        if (batRoom == null) {
            return;
        }
        Debug.Log($"found hazard: {batRoom}");
        // todo: remove from batCount?
        bats.Add(batRoom.Id);
        HashSet<int> toVisitCandidates = [];
        foreach (var (key, candidates) in hazardClues) {
            if (key.hazard != Hazard.Bats || !candidates.Contains(batRoom.Id)) {
                continue;
            }
            foreach (int candidate in candidates.Where(it => it != batRoom.Id)) {
                toVisitCandidates.Add(candidate);
            }
            hazardClues.Remove(key);
        }
        foreach (int candidate in toVisitCandidates) {
            if (hazardClues.Values.Any(it => it.Contains(candidate))) {
                continue;
            }
            if (toVisit.Add(candidate)) {
                Debug.Log($"TryConfirmHazards-toVisit: {candidate}");
            }
        }
    }

    [SuppressMessage("ReSharper", "InvertIf")]
    bool TryConfirmHazard(Hazard hazard, List<Room> adjacentRooms, bool twoCluesCondition,
            [MaybeNullWhen(false)] out Room hazardRoom) {
        hazardRoom = LikeliestRoomWith(hazard, adjacentRooms, 3);
        if (hazardRoom != null && TryConfirm(hazard, hazardRoom)) {
            return true;
        }
        if (twoCluesCondition) {
            hazardRoom = LikeliestRoomWith(hazard, adjacentRooms, 2);
            if (hazardRoom != null && TryConfirm(hazard, hazardRoom)) {
                return true;
            }
        }
        return false;
    }

    bool TryConfirm(Hazard hazard, Room hazardRoom) {
        if (!confirmed.Add(hazardRoom.Id)) {
            return false;
        }
        Debug.Log($"Confirming {hazard} in {hazardRoom}");
        foreach (var clueSource in hazardRoom.HazardClues[hazard].Select(id => rooms[id])) {
            foreach (var room in clueSource.Neighbors.Select(id => rooms[id])) {
                if (room.Id == hazardRoom.Id) {
                    continue;
                }
                if (room.HazardClues.Count == 0 && toVisit.Add(room.Id)) {
                    Debug.Log($"TryConfirm-toVisit: {room}", 1);
                }
            }
        }
        return true;
    }

    Room? LikeliestRoomWith(Hazard hazard) {
        Dictionary<int, int> candidateClues = [];
        foreach (var (key, candidates) in hazardClues) {
            if (key.hazard != hazard) {
                continue;
            }
            if (candidates.Count == 1) {
                int definiteCandidate = candidates.First();
                return rooms[definiteCandidate];
            }
            foreach (int candidate in candidates) {
                int clues = candidateClues.GetValueOrDefault(candidate);
                candidateClues[candidate] = clues + 1;
            }
        }
        for (var clues = 3; clues >= 2; clues--) {
            if (!candidateClues.ContainsValue(clues)) {
                continue;
            }
            int candidate = candidateClues.First(it => it.Value == clues).Key;
            return rooms[candidate];
        }
        return null;
    }

    static Room? LikeliestRoomWith(Hazard hazard, List<Room> candidates) {
        for (var clues = 3; clues >= 2; clues--) {
            var room = LikeliestRoomWith(hazard, candidates, clues);
            if (room != null) {
                return room;
            }
        }
        return null;
    }

    static Room? LikeliestRoomWith(Hazard hazard, List<Room> candidates, int clues) {
        return candidates.FirstOrDefault(room => {
            if (!room.HazardClues.TryGetValue(hazard, out var sources) || sources.Count < clues) {
                return false;
            }
            return room.HazardClues.Where(it => it.Key != hazard).All(it => it.Value.Count < clues);
        });
    }

    bool TryExplore(int current, out int next) {
        next = 0;
        int[] nextRoomsToVisit = [.. NextRoomsToVisit()];
        if (nextRoomsToVisit.Length == 0) {
            return false;
        }
        foreach (int nextRoom in nextRoomsToVisit) {
            Debug.Log($"trying to find: {nextRoom}");
            var path = Pathfinding<int>.Shortest(current, nextRoom, NextRoom);
            if (path == null) {
                Debug.Log("can't reach it", 1);
                continue;
            }
            if (toVisit.Add(nextRoom)) {
                Debug.Log($"TryExplore-toVisit: {nextRoom}");
            }
            next = path[1];
            return true;
        }
        return false;
    }

    IEnumerable<int> NextRoomsToVisit() {
        foreach (int nextRoom in toVisit.Where(it => !visited.Contains(it))) {
            Debug.Log($"next toVisit: {nextRoom}");
            yield return nextRoom;
        }
        Debug.Log("unexplored rooms with clues");
        var unexploredRooms = rooms.Where(it => !visited.Contains(it.Id) && it.HazardClues.Count > 0).ToList();
        foreach (var room in unexploredRooms) {
            Debug.Log(room, 1);
        }
        var batRoom = LikeliestRoomWith(Hazard.Bats, unexploredRooms);
        if (batRoom != null) {
            Debug.Log($"found bat room: {batRoom}");
            yield return batRoom.Id;
        }
        var leastHazardousRooms = unexploredRooms
                .Where(it => !it.HazardClues.Values.Any(sources => sources.Count is 2 or 3))
                .OrderByDescending(it => it.HazardClues.ContainsKey(Hazard.Bats))
                .ThenBy(it => it.HazardClues.ContainsKey(Hazard.Mumpus))
                .ThenBy(it => it.HazardProbability)
                .Select(it => it.Id);
        foreach (int leastHazardousRoom in leastHazardousRooms) {
            yield return leastHazardousRoom;
        }
    }

    IEnumerable<int> NextRoom(int current) => rooms[current]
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

    public void AddClue(Hazard hazard, int source) {
        if (!HazardClues.TryGetValue(hazard, out var sources)) {
            HazardClues[hazard] = sources = [];
        }
        sources.Add(source);
    }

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
