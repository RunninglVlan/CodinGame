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

    public void Init() {
        string[] inputs = Console.ReadLine()!.Split(' ');
        int roomCount = int.Clamp(int.Parse(inputs[0]), 8, 30);
        rooms = [.. Enumerable.Range(0, roomCount).Select(_ => new Room([]))];
        bats = int.Clamp(int.Parse(inputs[1]), 0, 11);
        shafts = int.Clamp(int.Parse(inputs[2]), 0, 6);
    }

    public void Round() {
        int currentRoom = int.Clamp(int.Parse(Console.ReadLine()!), 0, rooms.Length);
        int[] adjacentRooms = [.. Console.ReadLine()!.Split(' ').Select(int.Parse)];
        var adjacentRoomState = ReadAdjacentState();
        // MOVE roomId | SHOOT roomId
        Console.WriteLine("MOVE " + adjacentRooms.First());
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
