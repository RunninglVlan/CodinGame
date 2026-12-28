using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

// https://www.codingame.com/training/medium/hunt-the-mumpus
var game = new Game();
game.Init();
while (true) {
    game.Turn();
    Console.WriteLine(game.Action());
}

class Game {
    readonly HashSet<int> toVisit = [];
    readonly HashSet<int> visited = [];
    readonly Dictionary<(Hazard hazard, int source), List<int>> hazardCandidates = [];
    readonly Dictionary<(Hazard hazard, int candidate), int> candidateClues = [];
    readonly Dictionary<Hazard, HashSet<int>> hazards = [];
    int currentRoom;

    public void Init() {
        foreach (var hazard in Enum.GetValues<Hazard>()) {
            hazards[hazard] = [];
        }
        string[] inputs = Console.ReadLine()!.Split(' ');
        int roomCount = int.Clamp(int.Parse(inputs[0]), 8, 30);
        Room.All = [.. Enumerable.Range(0, roomCount).Select(id => new Room(id, []))];
        int.Clamp(int.Parse(inputs[1]), 0, 11); // bats
        int.Clamp(int.Parse(inputs[2]), 0, 6); // shafts
    }

    public void Turn() {
        currentRoom = int.Clamp(int.Parse(Console.ReadLine()!), 0, Room.All.Length - 1);
        List<Room> adjacentRooms = [.. Console.ReadLine()!.Split(' ').Select(int.Parse).Select(id => Room.All[id])];
        var adjacentHazards = ReadAdjacentHazards();
        var room = Room.All[currentRoom];
        if (!visited.Add(room.Id)) {
            return;
        }
        if (room.Neighbors.Count == 0) {
            adjacentRooms.ForEach(it => room.Neighbors.Add(it.Id));
            foreach (var candidates in hazardCandidates.Values) {
                candidates.Remove(room.Id);
            }
        }
        if (adjacentHazards.Count > 0) {
            AddHazardClues(room.Id, adjacentRooms, adjacentHazards);
        } else {
            foreach (int adjacentRoom in adjacentRooms.Select(it => it.Id)) {
                toVisit.Add(adjacentRoom);
            }
        }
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

    void AddHazardClues(int hazardSource, List<Room> adjacentRooms, List<Hazard> adjacentHazards) {
        foreach (var adjacentRoom in adjacentRooms.Where(it => !visited.Contains(it.Id))) {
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
            if (hazard != Hazard.Shaft) {
                hazardCandidates.Remove(key);
            }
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
            return Room.All[definiteCandidate];
        }
        var hazardClues = candidateClues
                .Where(it => it.Key.hazard == hazard)
                .ToDictionary(it => it.Key.candidate, it => it.Value);
        for (var clues = 3; clues >= 2; clues--) {
            if (!hazardClues.ContainsValue(clues)) {
                continue;
            }
            int candidate = hazardClues.First(it => it.Value == clues).Key;
            return Room.All[candidate];
        }
        return null;
    }

    public string Action() {
        int mumpusRoom = hazards[Hazard.Mumpus].FirstOrDefault(-1);
        if (mumpusRoom == -1) {
            int next = ExploreNext(currentRoom);
            return MoveTo(next);
        }
        var path = Pathfinding<int>.Shortest(currentRoom, mumpusRoom, Room.Next)!;
        return path.Count > 2 ? MoveTo(path[1]) : $"SHOOT {mumpusRoom}";

        string MoveTo(int id) => $"MOVE {id}";
    }

    int ExploreNext(int current) {
        foreach (int nextRoom in NextRoomsToVisit()) {
            var path = Pathfinding<int>.Shortest(current, nextRoom, Room.Next);
            if (path == null) {
                continue;
            }
            return path[1];
        }
        throw new UnreachableException();
    }

    IEnumerable<int> NextRoomsToVisit() {
        foreach (int nextRoom in toVisit.Where(it => !visited.Contains(it))) {
            yield return nextRoom;
        }
        int batRoom = hazards[Hazard.Bats].FirstOrDefault(it => !toVisit.Contains(it) && !visited.Contains(it), -1);
        if (batRoom != -1) {
            yield return batRoom;
        }
        var batCandidates = CandidatesWith(Hazard.Bats);
        var mumpusCandidates = CandidatesWith(Hazard.Mumpus);
        var unexplored = Room.All
                .Select(it => it.Id)
                .Where(id => !visited.Contains(id) && !hazards.Values.Any(it => it.Contains(id)))
                .OrderBy(mumpusCandidates.Contains)
                .ThenByDescending(batCandidates.Contains);
        foreach (int room in unexplored) {
            yield return room;
        }
        yield break;

        HashSet<int> CandidatesWith(Hazard hazard) {
            return [.. hazardCandidates.Where(it => it.Key.hazard == hazard).SelectMany(it => it.Value)];
        }
    }
}

record Room(int Id, HashSet<int> Neighbors) {
    public static Room[] All { get; set; } = null!;
    public static IEnumerable<int> Next(int current) => All[current].Neighbors;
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
