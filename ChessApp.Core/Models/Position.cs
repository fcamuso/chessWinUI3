namespace ChessApp.Core.Models;

public struct Position
{
    public int File { get; init; } // 0-7 (A-H)
    public int Rank { get; init; } // 0-7 (1-8)
}
