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
        rooms = [.. Enumerable.Range(0, roomCount).Select(_ => new Room([]))];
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
        if (adjacentRoomState == RoomState.Hazard) {
            foreach (int adjacentRoom in adjacentRooms) {
                rooms[adjacentRoom].State |= adjacentRoomState;
            }
        } else {
            foreach (int adjacentRoom in adjacentRooms) {
                rooms[adjacentRoom].State = RoomState.Safe;
                toVisit.Add(adjacentRoom);
            }
        }
        // MOVE roomId | SHOOT roomId
        Console.WriteLine($"MOVE {NextRoom()}");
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

    int NextRoom() {
        return toVisit.First(it => !visited.Contains(it));
    }
}

record Room(List<int> Neighbors) {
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
