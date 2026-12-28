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
    readonly HashSet<int> toVisit = [];
    readonly HashSet<int> visited = [];
    readonly Dictionary<(Hazard hazard, int source), List<int>> hazardCandidates = [];
    readonly Dictionary<(Hazard hazard, int candidate), int> candidateClues = [];
    readonly Dictionary<Hazard, HashSet<int>> hazards = [];

    public Game() {
        foreach (var hazard in Enum.GetValues<Hazard>()) {
            hazards[hazard] = [];
        }
    }

    public void Init() {
        string[] inputs = Console.ReadLine()!.Split(' ');
        int roomCount = int.Clamp(int.Parse(inputs[0]), 8, 30);
        rooms = [.. Enumerable.Range(0, roomCount).Select(id => new Room(id, []))];
        int.Clamp(int.Parse(inputs[1]), 0, 11); // bats
        int.Clamp(int.Parse(inputs[2]), 0, 6); // shafts
    }

    public string RoundAction() {
        int currentRoom = int.Clamp(int.Parse(Console.ReadLine()!), 0, rooms.Count);
        List<Room> adjacentRooms = [.. Console.ReadLine()!.Split(' ').Select(int.Parse).Select(id => rooms[id])];
        var adjacentHazards = ReadAdjacentHazards();
        var room = rooms[currentRoom];
        Visit(room, adjacentRooms, adjacentHazards);
        int mumpusRoom = hazards[Hazard.Mumpus].FirstOrDefault(-1);
        if (mumpusRoom == -1 && TryExplore(currentRoom, out int next)) {
            if (hazards[Hazard.Bats].Contains(next)) {
                rooms[next].IsSafe = true;
            }
            return $"MOVE {next}";
        }
        var path = Pathfinding<int>.Shortest(currentRoom, mumpusRoom, NextRoom)!;
        return path.Count > 2 ? $"MOVE {path[1]}" : $"SHOOT {mumpusRoom}";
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
            foreach (var candidates in hazardCandidates.Values) {
                candidates.Remove(room.Id);
            }
        }
        if (adjacentHazards.Count > 0) {
            AddHazardClues(room.Id, adjacentRooms, adjacentHazards);
        } else {
            foreach (int adjacentRoom in adjacentRooms.Select(it => it.Id)) {
                rooms[adjacentRoom].IsSafe = true;
                toVisit.Add(adjacentRoom);
            }
        }
    }

    void AddHazardClues(int hazardSource, List<Room> adjacentRooms, List<Hazard> adjacentHazards) {
        foreach (var adjacentRoom in adjacentRooms.Where(it => !it.IsSafe)) {
            foreach (var key in adjacentHazards.Select(it => (it, hazardSource))) {
                if (!hazardCandidates.TryGetValue(key, out var candidates)) {
                    hazardCandidates[key] = candidates = [];
                }
                candidates.Add(adjacentRoom.Id);
            }
        }
        candidateClues.Clear();
        foreach (var (sourceKey, candidates) in hazardCandidates) {
            foreach (int candidate in candidates) {
                var candidateKey = (sourceKey.hazard, candidate);
                int clues = candidateClues.GetValueOrDefault(candidateKey);
                candidateClues[candidateKey] = clues + 1;
            }
        }
        foreach (var hazard in hazards.Keys) {
            TryConfirmHazard(hazard);
        }
    }

    [SuppressMessage("ReSharper", "ForeachCanBePartlyConvertedToQueryUsingAnotherGetEnumerator")]
    void TryConfirmHazard(Hazard hazard) {
        var hazardRoom = LikeliestRoomWith(hazard);
        if (hazardRoom == null || !hazards[hazard].Add(hazardRoom.Id)) {
            return;
        }
        HashSet<int> toVisitCandidates = [];
        foreach (var (key, candidates) in hazardCandidates) {
            if (key.hazard != hazard || !candidates.Contains(hazardRoom.Id)) {
                continue;
            }
            foreach (int candidate in candidates.Where(it => it != hazardRoom.Id)) {
                toVisitCandidates.Add(candidate);
            }
            if (hazard == Hazard.Shaft) {
                continue;
            }
            hazardCandidates.Remove(key);
        }
        foreach (int candidate in toVisitCandidates) {
            if (hazardCandidates.Values.Any(it => it.Contains(candidate))) {
                continue;
            }
            toVisit.Add(candidate);
        }
    }

    Room? LikeliestRoomWith(Hazard hazard) {
        foreach (var (key, candidates) in hazardCandidates) {
            if (key.hazard != hazard || candidates.Count != 1) {
                continue;
            }
            int definiteCandidate = candidates.First();
            if (hazards[hazard].Contains(definiteCandidate)) {
                continue;
            }
            return rooms[definiteCandidate];
        }
        var hazardClues = candidateClues
                .Where(it => it.Key.hazard == hazard)
                .ToDictionary(it => it.Key.candidate, it => it.Value);
        for (var clues = 3; clues >= 2; clues--) {
            if (!hazardClues.ContainsValue(clues)) {
                continue;
            }
            int candidate = hazardClues.First(it => it.Value == clues).Key;
            return rooms[candidate];
        }
        return null;
    }

    bool TryExplore(int current, out int next) {
        next = 0;
        int[] nextRoomsToVisit = [.. NextRoomsToVisit()];
        if (nextRoomsToVisit.Length == 0) {
            return false;
        }
        foreach (int nextRoom in nextRoomsToVisit) {
            var path = Pathfinding<int>.Shortest(current, nextRoom, NextRoom);
            if (path == null) {
                continue;
            }
            next = path[1];
            return true;
        }
        return false;
    }

    IEnumerable<int> NextRoomsToVisit() {
        foreach (int nextRoom in toVisit.Where(it => !visited.Contains(it))) {
            yield return nextRoom;
        }
        int batRoom = hazards[Hazard.Bats].FirstOrDefault(it => !toVisit.Contains(it) && !visited.Contains(it), -1);
        if (batRoom != -1) {
            yield return batRoom;
        }
        var batCandidates = CandidatesFor(Hazard.Bats);
        var mumpusCandidates = CandidatesFor(Hazard.Mumpus);
        var unexplored = rooms
                .Select(it => it.Id)
                .Where(id => !visited.Contains(id) && !hazards.Values.Any(it => it.Contains(id)))
                .OrderBy(mumpusCandidates.Contains)
                .ThenByDescending(batCandidates.Contains);
        foreach (int room in unexplored) {
            yield return room;
        }
        yield break;

        HashSet<int> CandidatesFor(Hazard hazard) {
            return [.. hazardCandidates.Where(it => it.Key.hazard == hazard).SelectMany(it => it.Value)];
        }
    }

    IEnumerable<int> NextRoom(int current) => rooms[current].Neighbors;
}

record Room(int Id, HashSet<int> Neighbors) {
    public bool IsSafe { get; set; }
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
