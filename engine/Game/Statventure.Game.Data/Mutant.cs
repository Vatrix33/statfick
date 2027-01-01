namespace Statventure.Game.Data;

public static class Mutant
{
    static int _on, _depth;
    public static int On { get => _on; set => (_on, _depth) = (value, 0); }
    public static bool Is(int number) => On == number;
    public static bool Deeper() => ++_depth < 50;
}
