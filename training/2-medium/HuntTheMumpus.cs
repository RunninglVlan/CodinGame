using System;

// Visual
// https://www.codingame.com/training/medium/hunt-the-mumpus
var game = new Game();
game.Init();
while (true) {
    game.Round();
}

class Game {
    const string IS_AROUND = "1";

    int rooms, bats, shafts;

    public void Init() {
        string[] inputs = Console.ReadLine()!.Split(' ');
        rooms = int.Clamp(int.Parse(inputs[0]), 8, 30);
        bats = int.Clamp(int.Parse(inputs[1]), 0, 11);
        shafts = int.Clamp(int.Parse(inputs[2]), 0, 6);
    }

    public void Round() {
        int currentRoom = int.Clamp(int.Parse(Console.ReadLine()!), 0, rooms);
        string[] adjacentRooms = Console.ReadLine()!.Split(' ');
        int roomA = int.Parse(adjacentRooms[0]);
        int roomB = int.Parse(adjacentRooms[1]);
        int roomC = int.Parse(adjacentRooms[2]);
        string[] adjacentHazards = Console.ReadLine()!.Split(' ');
        bool batsAreAround = adjacentHazards[0] == IS_AROUND;
        bool shaftIsAround = adjacentHazards[1] == IS_AROUND;
        bool mumpusIsAround = adjacentHazards[2] == IS_AROUND;
        Console.WriteLine("MOVE " + roomA); // MOVE roomId | SHOOT roomId
    }
}
