using System;

// https://www.codingame.com/contribute/view/15970282b39580bf1e768ed27fcd6e58f05a1f
string[] inputs = Console.ReadLine()!.Split(' ');
int buoys = int.Clamp(int.Parse(inputs[0]), 2, 8);
int laps = int.Clamp(int.Parse(inputs[1]), 1, 3);
for (var _ = 0; _ < buoys; _++) {
    inputs = Console.ReadLine()!.Split(' ');
    int x = int.Clamp(int.Parse(inputs[0]), 0, 16000);
    int y = int.Clamp(int.Parse(inputs[1]), 0, 9000);
}
int racers = int.Clamp(int.Parse(Console.ReadLine()!), 1, 6);
for (var _ = 0; _ < racers; _++) {
    inputs = Console.ReadLine()!.Split(' ');
    string name = inputs[0];
    int x = int.Clamp(int.Parse(inputs[1]), 0, 16000);
    int y = int.Clamp(int.Parse(inputs[2]), 0, 9000);
    int heading = int.Clamp(int.Parse(inputs[3]), 0, 359);
    int thrust = int.Clamp(int.Parse(inputs[4]), 1, 100);
    int turnRate = int.Clamp(int.Parse(inputs[5]), 1, 90);
}
for (var _ = 0; _ < racers; _++) {
    // the name of a racer and its finishing turn, from first to last
    Console.WriteLine("Comet 41");
}
