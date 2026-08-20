namespace ChessApp.Core.Models;

public class Move
{
    public Position Start { get; init; }
    public Position End { get; init; }
    public char? PromotionPiece { get; init; }
    public bool IsCapture { get; init; }
    public bool IsCheck { get; init; }
    public bool IsCheckmate { get; init; }
    public string SAN { get; init; } // Standard Algebraic Notation
}
