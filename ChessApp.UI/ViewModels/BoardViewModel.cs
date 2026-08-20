using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Dispatching;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Windows.ApplicationModel.DataTransfer;
using ChessApp.Core.Helpers;
using ChessApp.Core.Interfaces;
using ChessApp.Core.Models;

namespace ChessApp_UI.ViewModels;

public partial class BoardCellViewModel : ObservableObject
{
    public Position Position { get; init; }
    public string SquareName => ChessGameLogic.PositionToSquare(Position);

    [ObservableProperty]
    public partial char PieceChar { get; set; } = ' ';

    [ObservableProperty]
    public partial string PieceGlyph { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsWhitePiece { get; set; }

    [ObservableProperty]
    public partial bool IsDarkSquare { get; set; }

    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    [ObservableProperty]
    public partial bool IsLastMove { get; set; }

    [ObservableProperty]
    public partial bool IsPossibleMove { get; set; }

    [ObservableProperty]
    public partial bool IsInCheck { get; set; }

    [ObservableProperty]
    public partial bool IsSuggested { get; set; }

    public bool HasPiece => !string.IsNullOrEmpty(PieceGlyph);
}

public class MoveHistoryItem
{
    public int Index { get; set; }
    public string Notation { get; set; } = string.Empty;
    public string SAN { get; set; } = string.Empty;
    public bool IsCapture { get; set; }
    public bool IsCheck { get; set; }
    public string FenSnapshot { get; set; } = string.Empty;
    public bool IsWhiteMove { get; set; }
    public Position Start { get; set; }
    public Position End { get; set; }
}

public class EloLevel
{
    public int Elo { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public int Depth { get; set; }
    public int ThinkTimeMs { get; set; }

    public override string ToString() => DisplayName;
}

public partial class BoardViewModel : ObservableObject
{
    private readonly IChessEngineService _engineService;
    private readonly IUnitOfWork _unitOfWork;
    private DispatcherQueueTimer? _gameTimer;

    // Diritti di arrocco
    private bool _whiteCanCastleK = true;
    private bool _whiteCanCastleQ = true;
    private bool _blackCanCastleK = true;
    private bool _blackCanCastleQ = true;

    public ObservableCollection<BoardCellViewModel> Cells { get; } = new();
    public ObservableCollection<MoveHistoryItem> MoveHistoryItems { get; } = new();
    public ObservableCollection<GameState> SavedGames { get; } = new();
    public ObservableCollection<EloLevel> EloLevels { get; } = new();

    [ObservableProperty]
    public partial GameState CurrentGame { get; set; } = new();

    [ObservableProperty]
    public partial BoardCellViewModel? SelectedCell { get; set; }

    [ObservableProperty]
    public partial bool IsWhiteTurn { get; set; } = true;

    [ObservableProperty]
    public partial string GameStatusText { get; set; } = "Tocca al Bianco (Bianco muove per primo)";

    [ObservableProperty]
    public partial string SelectedGameMode { get; set; } = "PvE"; // "PvE", "PvP", "Studio"

    [ObservableProperty]
    public partial bool IsStudioMode { get; set; }

    [ObservableProperty]
    public partial string CurrentFenInput { get; set; } = ChessGameLogic.InitialFEN;

    [ObservableProperty]
    public partial string EvaluationText { get; set; } = "Pronto per l'analisi.";

    [ObservableProperty]
    public partial bool IsLiveAnalysisActive { get; set; }

    [ObservableProperty]
    public partial bool IsEngineThinking { get; set; }

    // --- Studio & Analisi ---
    [ObservableProperty]
    public partial string StudioScoreText { get; set; } = "0.00";

    [ObservableProperty]
    public partial string StudioBestMoveText { get; set; } = "--";

    [ObservableProperty]
    public partial string StudioAnalysisSummary { get; set; } = "Posizione iniziale in equilibrio.";

    // --- Gestione Livelli ELO ---
    [ObservableProperty]
    public partial EloLevel SelectedEloLevel { get; set; }

    // --- Orologio Scacchistico DGT ---
    [ObservableProperty]
    public partial bool IsTimerEnabled { get; set; } = true;

    [ObservableProperty]
    public partial bool IsTimerPaused { get; set; }

    [ObservableProperty]
    public partial string SelectedTimePreset { get; set; } = "5 min (Blitz)";

    [ObservableProperty]
    public partial TimeSpan WhiteTimeRemaining { get; set; } = TimeSpan.FromMinutes(5);

    [ObservableProperty]
    public partial TimeSpan BlackTimeRemaining { get; set; } = TimeSpan.FromMinutes(5);

    [ObservableProperty]
    public partial string WhiteTimeString { get; set; } = "05:00";

    [ObservableProperty]
    public partial string BlackTimeString { get; set; } = "05:00";

    [ObservableProperty]
    public partial bool IsWhiteClockActive { get; set; }

    [ObservableProperty]
    public partial bool IsBlackClockActive { get; set; }

    [ObservableProperty]
    public partial int MoveCount { get; set; } = 0;

    public BoardViewModel(IChessEngineService engineService, IUnitOfWork unitOfWork)
    {
        _engineService = engineService;
        _unitOfWork = unitOfWork;

        InitializeEloLevels();
        InitializeBoardCells();
        LoadFen(ChessGameLogic.InitialFEN);
        SetupTimer();
        _ = RefreshSavedGamesAsync();
    }

    private void InitializeEloLevels()
    {
        EloLevels.Clear();
        var l1 = new EloLevel { Elo = 800, DisplayName = "ELO 800 - Dilettante / Principiante", Depth = 1, ThinkTimeMs = 300 };
        var l2 = new EloLevel { Elo = 1200, DisplayName = "ELO 1200 - Giocatore di Circolo / 3ª Naz.", Depth = 2, ThinkTimeMs = 600 };
        var l3 = new EloLevel { Elo = 1500, DisplayName = "ELO 1500 - 2ª / 1ª Categoria Nazionale", Depth = 3, ThinkTimeMs = 1000 };
        var l4 = new EloLevel { Elo = 1800, DisplayName = "ELO 1800 - Candidato Maestro (CM)", Depth = 4, ThinkTimeMs = 1600 };
        var l5 = new EloLevel { Elo = 2200, DisplayName = "ELO 2200 - Maestro Nazionale / FIDE (FM)", Depth = 5, ThinkTimeMs = 2400 };
        var l6 = new EloLevel { Elo = 2500, DisplayName = "ELO 2500 - Maestro Internazionale (IM)", Depth = 6, ThinkTimeMs = 3200 };
        var l7 = new EloLevel { Elo = 2800, DisplayName = "ELO 2800 - Grande Maestro (GM) / Max", Depth = 7, ThinkTimeMs = 4000 };

        EloLevels.Add(l1);
        EloLevels.Add(l2);
        EloLevels.Add(l3);
        EloLevels.Add(l4);
        EloLevels.Add(l5);
        EloLevels.Add(l6);
        EloLevels.Add(l7);

        SelectedEloLevel = l3; // Default ELO 1500
    }

    private void SetupTimer()
    {
        var dispatcher = DispatcherQueue.GetForCurrentThread();
        if (dispatcher != null)
        {
            _gameTimer = dispatcher.CreateTimer();
            _gameTimer.Interval = TimeSpan.FromSeconds(1);
            _gameTimer.Tick += OnTimerTick;
        }
    }

    private void OnTimerTick(object? sender, object e)
    {
        if (!IsTimerEnabled || CurrentGame.IsGameOver || IsStudioMode || IsTimerPaused) return;

        if (IsWhiteTurn)
        {
            IsWhiteClockActive = true;
            IsBlackClockActive = false;
            if (WhiteTimeRemaining.TotalSeconds > 0)
            {
                WhiteTimeRemaining = WhiteTimeRemaining.Subtract(TimeSpan.FromSeconds(1));
                WhiteTimeString = WhiteTimeRemaining.ToString(@"mm\:ss");
            }
            else
            {
                EndGameDueToTimeOut("Nero");
            }
        }
        else
        {
            IsWhiteClockActive = false;
            IsBlackClockActive = true;
            if (BlackTimeRemaining.TotalSeconds > 0)
            {
                BlackTimeRemaining = BlackTimeRemaining.Subtract(TimeSpan.FromSeconds(1));
                BlackTimeString = BlackTimeRemaining.ToString(@"mm\:ss");
            }
            else
            {
                EndGameDueToTimeOut("Bianco");
            }
        }
    }

    private void EndGameDueToTimeOut(string winner)
    {
        _gameTimer?.Stop();
        IsWhiteClockActive = false;
        IsBlackClockActive = false;
        CurrentGame.IsGameOver = true;
        GameStatusText = $"⏰ TEMPO SCADUTO! Vince il {winner} per tempo.";
    }

    private void InitializeBoardCells()
    {
        Cells.Clear();
        for (int rank = 7; rank >= 0; rank--)
        {
            for (int file = 0; file < 8; file++)
            {
                bool isDark = (rank + file) % 2 == 0;
                var cell = new BoardCellViewModel
                {
                    Position = new Position { Rank = rank, File = file },
                    IsDarkSquare = isDark,
                    PieceChar = ' ',
                    PieceGlyph = string.Empty
                };
                Cells.Add(cell);
            }
        }
    }

    public void LoadFen(string fen)
    {
        if (string.IsNullOrWhiteSpace(fen)) fen = ChessGameLogic.InitialFEN;
        CurrentGame.CurrentFEN = fen;
        CurrentFenInput = fen;

        var board = ChessGameLogic.ParseFenToBoard(fen);

        foreach (var cell in Cells)
        {
            char piece = board[cell.Position.Rank, cell.Position.File];
            cell.PieceChar = piece;
            cell.IsWhitePiece = char.IsUpper(piece);
            cell.PieceGlyph = ChessGameLogic.PieceGlyphs.TryGetValue(piece, out var glyph) ? glyph : string.Empty;
            cell.IsSelected = false;
            cell.IsLastMove = false;
            cell.IsPossibleMove = false;
            cell.IsInCheck = false;
            cell.IsSuggested = false;
        }

        var parts = fen.Split(' ');
        IsWhiteTurn = parts.Length < 2 || parts[1] == "w";

        string castling = parts.Length > 2 ? parts[2] : "KQkq";
        _whiteCanCastleK = castling.Contains('K');
        _whiteCanCastleQ = castling.Contains('Q');
        _blackCanCastleK = castling.Contains('k');
        _blackCanCastleQ = castling.Contains('q');

        UpdateClockStatus();
        UpdateCheckAndStatus();
        UpdateStudioAnalysis();
    }

    private void UpdateClockStatus()
    {
        if (IsStudioMode)
        {
            IsWhiteClockActive = false;
            IsBlackClockActive = false;
            WhiteTimeString = "STUDIO";
            BlackTimeString = "STUDIO";
            return;
        }

        if (!IsTimerEnabled)
        {
            IsWhiteClockActive = false;
            IsBlackClockActive = false;
            WhiteTimeString = "--:--";
            BlackTimeString = "--:--";
            return;
        }

        IsWhiteClockActive = IsWhiteTurn && !CurrentGame.IsGameOver && !IsTimerPaused;
        IsBlackClockActive = !IsWhiteTurn && !CurrentGame.IsGameOver && !IsTimerPaused;
    }

    private string GetCastlingString()
    {
        var sb = new System.Text.StringBuilder();
        if (_whiteCanCastleK) sb.Append('K');
        if (_whiteCanCastleQ) sb.Append('Q');
        if (_blackCanCastleK) sb.Append('k');
        if (_blackCanCastleQ) sb.Append('q');
        return sb.Length > 0 ? sb.ToString() : "-";
    }

    private void UpdateCheckAndStatus()
    {
        char[,] currentBoard = new char[8, 8];
        foreach (var c in Cells)
        {
            currentBoard[c.Position.Rank, c.Position.File] = c.PieceChar;
            c.IsInCheck = false;
        }

        bool kingInCheck = ChessGameLogic.IsKingInCheck(currentBoard, IsWhiteTurn);
        bool canK = IsWhiteTurn ? _whiteCanCastleK : _blackCanCastleK;
        bool canQ = IsWhiteTurn ? _whiteCanCastleQ : _blackCanCastleQ;
        var legalMoves = ChessGameLogic.GetLegalMoves(currentBoard, IsWhiteTurn, canK, canQ);

        if (kingInCheck)
        {
            var kingPos = ChessGameLogic.FindKing(currentBoard, IsWhiteTurn);
            if (kingPos.HasValue)
            {
                var kingCell = GetCell(kingPos.Value.Rank, kingPos.Value.File);
                if (kingCell != null) kingCell.IsInCheck = true;
            }
        }

        if (legalMoves.Count == 0 && !IsStudioMode)
        {
            CurrentGame.IsGameOver = true;
            _gameTimer?.Stop();
            IsWhiteClockActive = false;
            IsBlackClockActive = false;
            if (kingInCheck)
            {
                string winner = IsWhiteTurn ? "Nero" : "Bianco";
                GameStatusText = $"👑 SCACCO MATTO! Vince il {winner}!";
            }
            else
            {
                GameStatusText = "⚖️ PATTA PER STALLO!";
            }
            return;
        }

        string turn = IsWhiteTurn ? "Bianco" : "Nero";
        string mode = SelectedGameMode switch
        {
            "PvP" => "👥 Umano vs Umano",
            "PvE" => $"🤖 Umano vs Computer [{SelectedEloLevel?.DisplayName ?? "ELO"}]",
            "Studio" => "🔍 Modalità Studio (Analisi e Posizionamento Libero)",
            _ => "Partita"
        };

        if (IsEngineThinking)
        {
            GameStatusText = $"🤖 Il computer [{SelectedEloLevel?.Elo} ELO] sta calcolando la mossa...";
        }
        else if (kingInCheck)
        {
            GameStatusText = $"⚠️ SCACCO AL RE {turn.ToUpper()}! - Tocca al {turn}";
        }
        else
        {
            GameStatusText = $"{mode} - Tocca al {turn}";
        }
    }

    private void UpdateStudioAnalysis()
    {
        try
        {
            var analysis = ChessGameLogic.AnalyzePosition(CurrentGame.CurrentFEN, depth: 3);
            StudioScoreText = analysis.ScoreText;
            StudioBestMoveText = string.IsNullOrEmpty(analysis.BestMoveSan) ? "Nessuna mossa" : analysis.BestMoveSan;
            StudioAnalysisSummary = analysis.SummaryText;

            if (IsLiveAnalysisActive || IsStudioMode)
            {
                EvaluationText = $"Valutazione: {analysis.ScoreText} | Mossa consigliata: {analysis.BestMoveSan} | {analysis.SummaryText}";
            }
        }
        catch { }
    }

    public BoardCellViewModel? GetCell(int rank, int file)
    {
        return Cells.FirstOrDefault(c => c.Position.Rank == rank && c.Position.File == file);
    }

    [RelayCommand]
    public async Task SelectCellAsync(BoardCellViewModel? cell)
    {
        if (cell == null || IsEngineThinking) return;
        if (!IsStudioMode && CurrentGame.IsGameOver) return;

        // Se nessuna casella è selezionata
        if (SelectedCell == null)
        {
            if (cell.HasPiece)
            {
                if (IsStudioMode || (cell.IsWhitePiece == IsWhiteTurn))
                {
                    ClearHighlights();
                    SelectedCell = cell;
                    cell.IsSelected = true;
                    HighlightPossibleMoves(cell);
                }
            }
            return;
        }

        // Se clicca sulla stessa casella -> Deseleziona
        if (SelectedCell == cell)
        {
            ClearHighlights();
            SelectedCell = null;
            return;
        }

        // Se clicca su un altro pezzo dello stesso colore -> Cambia selezione
        if (cell.HasPiece && cell.IsWhitePiece == SelectedCell.IsWhitePiece && !IsStudioMode)
        {
            ClearHighlights();
            SelectedCell = cell;
            cell.IsSelected = true;
            HighlightPossibleMoves(cell);
            return;
        }

        // In modalità Studio: mossa sempre permessa
        if (IsStudioMode)
        {
            var from = SelectedCell;
            ClearHighlights();
            SelectedCell = null;
            await ExecuteMoveAsync(from, cell);
            return;
        }

        // In PvP / PvE: verifica se la mossa è LEGALE
        char[,] currentBoard = new char[8, 8];
        foreach (var c in Cells)
            currentBoard[c.Position.Rank, c.Position.File] = c.PieceChar;

        bool canK = SelectedCell.IsWhitePiece ? _whiteCanCastleK : _blackCanCastleK;
        bool canQ = SelectedCell.IsWhitePiece ? _whiteCanCastleQ : _blackCanCastleQ;
        var legalMoves = ChessGameLogic.GetLegalMoves(currentBoard, SelectedCell.IsWhitePiece, canK, canQ);

        bool isLegal = legalMoves.Any(m => 
            m.From.Rank == SelectedCell.Position.Rank && m.From.File == SelectedCell.Position.File &&
            m.To.Rank == cell.Position.Rank && m.To.File == cell.Position.File);

        if (isLegal)
        {
            var from = SelectedCell;
            ClearHighlights();
            SelectedCell = null;
            await ExecuteMoveAsync(from, cell);
        }
        else
        {
            ClearHighlights();
            SelectedCell = null;
            UpdateCheckAndStatus();
        }
    }

    [RelayCommand]
    public void DoubleClickCell(BoardCellViewModel? cell)
    {
        if (cell == null || IsEngineThinking) return;

        if (cell.HasPiece && (IsStudioMode || (cell.IsWhitePiece == IsWhiteTurn)))
        {
            ClearHighlights();
            SelectedCell = cell;
            cell.IsSelected = true;
            HighlightPossibleMoves(cell);
        }
    }

    private void HighlightPossibleMoves(BoardCellViewModel cell)
    {
        char[,] currentBoard = new char[8, 8];
        foreach (var c in Cells)
            currentBoard[c.Position.Rank, c.Position.File] = c.PieceChar;

        bool canK = cell.IsWhitePiece ? _whiteCanCastleK : _blackCanCastleK;
        bool canQ = cell.IsWhitePiece ? _whiteCanCastleQ : _blackCanCastleQ;

        var moves = IsStudioMode
            ? ChessGameLogic.GetPseudoLegalMoves(currentBoard, cell.IsWhitePiece, canK, canQ)
            : ChessGameLogic.GetLegalMoves(currentBoard, cell.IsWhitePiece, canK, canQ);

        foreach (var m in moves.Where(mv => mv.From.Rank == cell.Position.Rank && mv.From.File == cell.Position.File))
        {
            var target = GetCell(m.To.Rank, m.To.File);
            if (target != null) target.IsPossibleMove = true;
        }
    }

    private void ClearHighlights()
    {
        foreach (var c in Cells)
        {
            c.IsSelected = false;
            c.IsPossibleMove = false;
            c.IsSuggested = false;
        }
    }

    public async Task ExecuteMoveAsync(BoardCellViewModel from, BoardCellViewModel to)
    {
        if (IsTimerEnabled && _gameTimer != null && !_gameTimer.IsRunning && !CurrentGame.IsGameOver && !IsStudioMode && !IsTimerPaused)
        {
            _gameTimer.Start();
        }

        ClearHighlights();
        from.IsLastMove = true;
        to.IsLastMove = true;

        bool isCapture = to.HasPiece;
        char movedPiece = from.PieceChar;

        // Gestione ARROCCO
        bool isCastling = char.ToLower(movedPiece) == 'k' && Math.Abs(to.Position.File - from.Position.File) == 2;
        string san = "";

        if (isCastling)
        {
            int rank = from.Position.Rank;
            if (to.Position.File == 6) // Arrocco Corto (O-O)
            {
                var rookFrom = GetCell(rank, 7);
                var rookTo = GetCell(rank, 5);
                if (rookFrom != null && rookTo != null)
                {
                    rookTo.PieceChar = rookFrom.PieceChar;
                    rookTo.IsWhitePiece = rookFrom.IsWhitePiece;
                    rookTo.PieceGlyph = rookFrom.PieceGlyph;
                    rookFrom.PieceChar = ' ';
                    rookFrom.PieceGlyph = string.Empty;
                    rookFrom.IsWhitePiece = false;
                    rookTo.IsLastMove = true;
                }
                san = "O-O";
            }
            else if (to.Position.File == 2) // Arrocco Lungo (O-O-O)
            {
                var rookFrom = GetCell(rank, 0);
                var rookTo = GetCell(rank, 3);
                if (rookFrom != null && rookTo != null)
                {
                    rookTo.PieceChar = rookFrom.PieceChar;
                    rookTo.IsWhitePiece = rookFrom.IsWhitePiece;
                    rookTo.PieceGlyph = rookFrom.PieceGlyph;
                    rookFrom.PieceChar = ' ';
                    rookFrom.PieceGlyph = string.Empty;
                    rookFrom.IsWhitePiece = false;
                    rookTo.IsLastMove = true;
                }
                san = "O-O-O";
            }
        }

        // Aggiorna diritti di arrocco
        if (from.PieceChar == 'K') { _whiteCanCastleK = false; _whiteCanCastleQ = false; }
        else if (from.PieceChar == 'k') { _blackCanCastleK = false; _blackCanCastleQ = false; }
        else if (from.PieceChar == 'R' && from.Position.Rank == 0 && from.Position.File == 7) _whiteCanCastleK = false;
        else if (from.PieceChar == 'R' && from.Position.Rank == 0 && from.Position.File == 0) _whiteCanCastleQ = false;
        else if (from.PieceChar == 'r' && from.Position.Rank == 7 && from.Position.File == 7) _blackCanCastleK = false;
        else if (from.PieceChar == 'r' && from.Position.Rank == 7 && from.Position.File == 0) _blackCanCastleQ = false;

        // Gestione promozione pedone
        if (char.ToLower(movedPiece) == 'p')
        {
            if (from.IsWhitePiece && to.Position.Rank == 7)
            {
                movedPiece = 'Q';
                from.PieceGlyph = ChessGameLogic.PieceGlyphs['Q'];
            }
            else if (!from.IsWhitePiece && to.Position.Rank == 0)
            {
                movedPiece = 'q';
                from.PieceGlyph = ChessGameLogic.PieceGlyphs['q'];
            }
        }

        to.PieceChar = movedPiece;
        to.IsWhitePiece = from.IsWhitePiece;
        to.PieceGlyph = from.PieceGlyph;

        from.PieceChar = ' ';
        from.PieceGlyph = string.Empty;
        from.IsWhitePiece = false;

        SelectedCell = null;

        if (string.IsNullOrEmpty(san))
        {
            string pieceLetter = char.ToUpper(movedPiece) == 'P' || (char.ToUpper(movedPiece) == 'Q' && to.Position.Rank is 7 or 0) ? "" : char.ToUpper(movedPiece).ToString();
            string capSign = isCapture ? (string.IsNullOrEmpty(pieceLetter) ? $"{from.SquareName[0]}x" : "x") : "";
            san = $"{pieceLetter}{capSign}{to.SquareName}";
        }

        char[,] currentBoard = new char[8, 8];
        foreach (var c in Cells)
        {
            currentBoard[c.Position.Rank, c.Position.File] = c.PieceChar;
        }

        bool nextTurn = !IsWhiteTurn;
        bool checkOnOpponent = ChessGameLogic.IsKingInCheck(currentBoard, nextTurn);
        if (checkOnOpponent) san += "+";

        string newFen = ChessGameLogic.BoardToFen(currentBoard, nextTurn, GetCastlingString());

        int moveNum = (MoveHistoryItems.Count / 2) + 1;
        string notation = IsWhiteTurn ? $"{moveNum}. {san}" : $"{moveNum}... {san}";
        MoveCount = MoveHistoryItems.Count + 1;

        var historyItem = new MoveHistoryItem
        {
            Index = MoveHistoryItems.Count,
            Notation = notation,
            SAN = san,
            IsCapture = isCapture,
            IsCheck = checkOnOpponent,
            FenSnapshot = newFen,
            IsWhiteMove = IsWhiteTurn,
            Start = from.Position,
            End = to.Position
        };
        MoveHistoryItems.Add(historyItem);

        var moveModel = new Move
        {
            Start = from.Position,
            End = to.Position,
            IsCapture = isCapture,
            IsCheck = checkOnOpponent,
            SAN = san
        };
        CurrentGame.MoveHistory.Add(moveModel);

        IsWhiteTurn = nextTurn;
        CurrentGame.CurrentFEN = newFen;
        CurrentFenInput = newFen;

        UpdateClockStatus();
        UpdateCheckAndStatus();
        UpdateStudioAnalysis();

        // Se PvE e tocca al Nero (Computer)
        if (SelectedGameMode == "PvE" && !IsWhiteTurn && !CurrentGame.IsGameOver)
        {
            await PlayEngineMoveAsync();
        }
    }

    [RelayCommand]
    public async Task SuggestMoveAsync()
    {
        if (string.IsNullOrEmpty(CurrentGame.CurrentFEN) || IsEngineThinking) return;

        ClearHighlights();
        GameStatusText = "💡 Calcolo del suggerimento migliore...";

        try
        {
            int depth = SelectedEloLevel != null ? Math.Max(2, SelectedEloLevel.Depth) : 3;
            string bestMove = await _engineService.GetBestMoveAsync(CurrentGame.CurrentFEN, depth: depth, timeLimitMs: 600);
            if (!string.IsNullOrWhiteSpace(bestMove) && bestMove.Length >= 4)
            {
                string fromSq = bestMove.Substring(0, 2);
                string toSq = bestMove.Substring(2, 2);

                var fromPos = ChessGameLogic.SquareToPosition(fromSq);
                var toPos = ChessGameLogic.SquareToPosition(toSq);

                var fromCell = GetCell(fromPos.Rank, fromPos.File);
                var toCell = GetCell(toPos.Rank, toPos.File);

                if (fromCell != null && toCell != null)
                {
                    fromCell.IsSuggested = true;
                    toCell.IsSuggested = true;
                    string turn = IsWhiteTurn ? "Bianco" : "Nero";
                    GameStatusText = $"💡 Suggerimento per il {turn}: {fromCell.SquareName.ToUpper()} ➔ {toCell.SquareName.ToUpper()}";
                }
            }
        }
        catch
        {
            UpdateCheckAndStatus();
        }
    }

    [RelayCommand]
    public async Task PlayEngineMoveAsync()
    {
        if (string.IsNullOrEmpty(CurrentGame.CurrentFEN) || IsEngineThinking || CurrentGame.IsGameOver) return;

        IsEngineThinking = true;
        UpdateCheckAndStatus();

        int thinkTime = SelectedEloLevel?.ThinkTimeMs ?? 1000;
        int depth = SelectedEloLevel?.Depth ?? 3;
        int elo = SelectedEloLevel?.Elo ?? 1500;

        try
        {
            await _engineService.SetEloAsync(elo);
            string bestMove = await _engineService.GetBestMoveAsync(CurrentGame.CurrentFEN, depth: depth, timeLimitMs: thinkTime);

            if (!string.IsNullOrWhiteSpace(bestMove) && bestMove.Length >= 4)
            {
                string fromSq = bestMove.Substring(0, 2);
                string toSq = bestMove.Substring(2, 2);

                var fromPos = ChessGameLogic.SquareToPosition(fromSq);
                var toPos = ChessGameLogic.SquareToPosition(toSq);

                var fromCell = GetCell(fromPos.Rank, fromPos.File);
                var toCell = GetCell(toPos.Rank, toPos.File);

                if (fromCell != null && toCell != null)
                {
                    fromCell.IsSelected = true;
                    toCell.IsPossibleMove = true;
                    GameStatusText = $"🤖 Il computer prepara: {fromCell.SquareName.ToUpper()} ➔ {toCell.SquareName.ToUpper()}";

                    await Task.Delay(Math.Min(thinkTime, 900));

                    ClearHighlights();
                    await ExecuteMoveAsync(fromCell, toCell);
                }
            }
        }
        finally
        {
            IsEngineThinking = false;
            UpdateCheckAndStatus();
        }
    }

    [RelayCommand]
    public void GoToMove(MoveHistoryItem? item)
    {
        if (item == null || string.IsNullOrWhiteSpace(item.FenSnapshot)) return;

        LoadFen(item.FenSnapshot);
        GameStatusText = $"Visualizzazione mossa: {item.Notation}";
    }

    [RelayCommand]
    public void StepBackward()
    {
        if (MoveHistoryItems.Count <= 1)
        {
            LoadFen(ChessGameLogic.InitialFEN);
            return;
        }

        var targetItem = MoveHistoryItems[MoveHistoryItems.Count - 2];
        GoToMove(targetItem);
    }

    [RelayCommand]
    public void NewGame()
    {
        _gameTimer?.Stop();
        MoveHistoryItems.Clear();
        MoveCount = 0;
        CurrentGame = new GameState { IsGameOver = false };
        _whiteCanCastleK = true;
        _whiteCanCastleQ = true;
        _blackCanCastleK = true;
        _blackCanCastleQ = true;

        LoadFen(ChessGameLogic.InitialFEN);
        ApplyTimePreset(SelectedTimePreset);
        GameStatusText = "Nuova partita pronta! Tocca al Bianco.";
    }

    [RelayCommand]
    public void TogglePauseTimer()
    {
        if (IsStudioMode || !IsTimerEnabled) return;

        IsTimerPaused = !IsTimerPaused;
        if (IsTimerPaused)
        {
            _gameTimer?.Stop();
            IsWhiteClockActive = false;
            IsBlackClockActive = false;
            GameStatusText = "⏸️ Orologio di gioco in Pausa.";
        }
        else
        {
            _gameTimer?.Start();
            UpdateClockStatus();
            GameStatusText = "▶️ Orologio di gioco ripreso.";
        }
    }

    [RelayCommand]
    public void ResetTimer()
    {
        ApplyTimePreset(SelectedTimePreset);
    }

    [RelayCommand]
    public void ApplyTimePreset(string preset)
    {
        SelectedTimePreset = preset;
        _gameTimer?.Stop();
        IsTimerPaused = false;

        switch (preset)
        {
            case "Senza Tempo":
                IsTimerEnabled = false;
                WhiteTimeString = "--:--";
                BlackTimeString = "--:--";
                break;
            case "3 min (Blitz)":
                IsTimerEnabled = true;
                WhiteTimeRemaining = TimeSpan.FromMinutes(3);
                BlackTimeRemaining = TimeSpan.FromMinutes(3);
                WhiteTimeString = "03:00";
                BlackTimeString = "03:00";
                break;
            case "5 min (Blitz)":
                IsTimerEnabled = true;
                WhiteTimeRemaining = TimeSpan.FromMinutes(5);
                BlackTimeRemaining = TimeSpan.FromMinutes(5);
                WhiteTimeString = "05:00";
                BlackTimeString = "05:00";
                break;
            case "10 min (Rapid)":
                IsTimerEnabled = true;
                WhiteTimeRemaining = TimeSpan.FromMinutes(10);
                BlackTimeRemaining = TimeSpan.FromMinutes(10);
                WhiteTimeString = "10:00";
                BlackTimeString = "10:00";
                break;
        }

        UpdateClockStatus();
    }

    [RelayCommand]
    public void SetGameMode(string mode)
    {
        SelectedGameMode = mode;
        IsStudioMode = mode == "Studio";

        if (IsStudioMode)
        {
            _gameTimer?.Stop();
            IsTimerPaused = false;
            UpdateClockStatus();
            UpdateStudioAnalysis();
            GameStatusText = "🔍 MODALITÀ STUDIO: Puoi muovere liberamente qualsiasi pezzo bianco o nero e analizzare ogni posizione.";
        }
        else
        {
            ApplyTimePreset(SelectedTimePreset);
            UpdateCheckAndStatus();
        }
    }

    // --- Strumenti Modalità Studio ---
    [RelayCommand]
    public void ClearBoard()
    {
        MoveHistoryItems.Clear();
        foreach (var c in Cells)
        {
            c.PieceChar = ' ';
            c.PieceGlyph = string.Empty;
            c.IsWhitePiece = false;
            c.IsSelected = false;
            c.IsLastMove = false;
            c.IsPossibleMove = false;
            c.IsInCheck = false;
            c.IsSuggested = false;
        }
        CurrentGame.CurrentFEN = "8/8/8/8/8/8/8/8 w - - 0 1";
        CurrentFenInput = CurrentGame.CurrentFEN;
        GameStatusText = "Scacchiera svuotata. Inserisci una stringa FEN o carica una posizione.";
        UpdateStudioAnalysis();
    }

    [RelayCommand]
    public void FlipTurn()
    {
        IsWhiteTurn = !IsWhiteTurn;
        char[,] currentBoard = new char[8, 8];
        foreach (var c in Cells)
            currentBoard[c.Position.Rank, c.Position.File] = c.PieceChar;

        CurrentGame.CurrentFEN = ChessGameLogic.BoardToFen(currentBoard, IsWhiteTurn, GetCastlingString());
        CurrentFenInput = CurrentGame.CurrentFEN;
        UpdateCheckAndStatus();
        UpdateStudioAnalysis();
    }

    [RelayCommand]
    public void CopyFenToClipboard()
    {
        try
        {
            var dataPackage = new DataPackage();
            dataPackage.SetText(CurrentGame.CurrentFEN);
            Clipboard.SetContent(dataPackage);
            GameStatusText = "📋 Stringa FEN copiata negli appunti!";
        }
        catch { }
    }

    [RelayCommand]
    public void ApplyFen()
    {
        if (!string.IsNullOrWhiteSpace(CurrentFenInput))
        {
            MoveHistoryItems.Clear();
            LoadFen(CurrentFenInput);
            GameStatusText = "Posizione FEN caricata con successo.";
        }
    }

    [RelayCommand]
    public async Task SaveGameAsync()
    {
        try
        {
            CurrentGame.MoveHistory = MoveHistoryItems.Select(h => new Move
            {
                Start = h.Start,
                End = h.End,
                IsCapture = h.IsCapture,
                IsCheck = h.IsCheck,
                SAN = h.SAN
            }).ToList();

            CurrentGame.WhiteTimeRemaining = WhiteTimeRemaining;
            CurrentGame.BlackTimeRemaining = BlackTimeRemaining;

            await _unitOfWork.Games.SaveGameAsync(CurrentGame);
            await _unitOfWork.CommitAsync();
            await RefreshSavedGamesAsync();
            GameStatusText = $"Partita salvata con successo (ID: {CurrentGame.Id})!";
        }
        catch (Exception ex)
        {
            GameStatusText = $"Errore nel salvataggio: {ex.Message}";
        }
    }

    [RelayCommand]
    public async Task RefreshSavedGamesAsync()
    {
        try
        {
            var list = await _unitOfWork.Games.GetAllSavedGamesAsync();
            SavedGames.Clear();
            foreach (var g in list)
            {
                SavedGames.Add(g);
            }
        }
        catch { }
    }

    [RelayCommand]
    public void LoadGame(GameState? game)
    {
        if (game == null) return;

        CurrentGame = game;
        MoveHistoryItems.Clear();

        if (game.WhiteTimeRemaining.HasValue)
        {
            WhiteTimeRemaining = game.WhiteTimeRemaining.Value;
            WhiteTimeString = WhiteTimeRemaining.ToString(@"mm\:ss");
        }
        if (game.BlackTimeRemaining.HasValue)
        {
            BlackTimeRemaining = game.BlackTimeRemaining.Value;
            BlackTimeString = BlackTimeRemaining.ToString(@"mm\:ss");
        }

        LoadFen(string.IsNullOrEmpty(game.CurrentFEN) ? ChessGameLogic.InitialFEN : game.CurrentFEN);
        GameStatusText = $"Partita #{game.Id} caricata!";
    }

    [RelayCommand]
    public async Task DeleteGameAsync(GameState? game)
    {
        if (game == null) return;

        try
        {
            await _unitOfWork.Games.DeleteGameAsync(game.Id);
            await _unitOfWork.CommitAsync();
            await RefreshSavedGamesAsync();
            GameStatusText = $"Partita #{game.Id} eliminata.";
        }
        catch (Exception ex)
        {
            GameStatusText = $"Errore nell'eliminazione: {ex.Message}";
        }
    }

    [RelayCommand]
    public void ToggleLiveAnalysis()
    {
        IsLiveAnalysisActive = !IsLiveAnalysisActive;
        if (IsLiveAnalysisActive)
        {
            UpdateStudioAnalysis();
        }
        else
        {
            EvaluationText = "Analisi live disattivata.";
        }
    }
}
