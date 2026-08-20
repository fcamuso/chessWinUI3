using System;
using System.Collections.Generic;

namespace ChessApp.Core.Models;

public class GameState
{
    public int Id { get; set; }
    public string CurrentFEN { get; set; }
    public List<Move> MoveHistory { get; set; } = new();
    public TimeSpan? WhiteTimeRemaining { get; set; }
    public TimeSpan? BlackTimeRemaining { get; set; }
    public bool IsGameOver { get; set; }
}
