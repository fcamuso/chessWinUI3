using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using ChessApp.Core.Models;

namespace ChessApp.Core.Helpers;

public class PositionAnalysisResult
{
    public double ScoreInPawns { get; set; }
    public string BestMoveUci { get; set; } = string.Empty;
    public string BestMoveSan { get; set; } = string.Empty;
    public string ScoreText { get; set; } = "0.00";
    public string SummaryText { get; set; } = string.Empty;
    public bool IsMate { get; set; }
    public int MateInMoves { get; set; }
}

public static class ChessGameLogic
{
    public const string InitialFEN = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";

    public static readonly Dictionary<char, string> PieceGlyphs = new()
    {
        { 'K', "♔" }, { 'Q', "♕" }, { 'R', "♖" }, { 'B', "♗" }, { 'N', "♘" }, { 'P', "♙" },
        { 'k', "♚" }, { 'q', "♛" }, { 'r', "♜" }, { 'b', "♝" }, { 'n', "♞" }, { 'p', "♟" }
    };

    private static readonly Dictionary<char, int> PieceValues = new()
    {
        { 'p', 100 }, { 'P', 100 },
        { 'n', 320 }, { 'N', 320 },
        { 'b', 330 }, { 'B', 330 },
        { 'r', 500 }, { 'R', 500 },
        { 'q', 900 }, { 'Q', 900 },
        { 'k', 20000 }, { 'K', 20000 }
    };

    // Piece-Square Tables per il Bianco
    private static readonly int[,] PawnTable = {
        { 0,  0,  0,  0,  0,  0,  0,  0 },
        { 50, 50, 50, 50, 50, 50, 50, 50 },
        { 10, 10, 20, 30, 30, 20, 10, 10 },
        { 5,  5, 10, 25, 25, 10,  5,  5 },
        { 0,  0,  0, 20, 20,  0,  0,  0 },
        { 5, -5,-10,  0,  0,-10, -5,  5 },
        { 5, 10, 10,-20,-20, 10, 10,  5 },
        { 0,  0,  0,  0,  0,  0,  0,  0 }
    };

    private static readonly int[,] KnightTable = {
        {-50,-40,-30,-30,-30,-30,-40,-50 },
        {-40,-20,  0,  0,  0,  0,-20,-40 },
        {-30,  0, 10, 15, 15, 10,  0,-30 },
        {-30,  5, 15, 20, 20, 15,  5,-30 },
        {-30,  0, 15, 20, 20, 15,  0,-30 },
        {-30,  5, 10, 15, 15, 10,  5,-30 },
        {-40,-20,  0,  5,  5,  0,-20,-40 },
        {-50,-40,-30,-30,-30,-30,-40,-50 }
    };

    private static readonly int[,] BishopTable = {
        {-20,-10,-10,-10,-10,-10,-10,-20 },
        {-10,  0,  0,  0,  0,  0,  0,-10 },
        {-10,  0,  5, 10, 10,  5,  0,-10 },
        {-10,  5,  5, 10, 10,  5,  5,-10 },
        {-10,  0, 10, 10, 10, 10,  0,-10 },
        {-10, 10, 10, 10, 10, 10, 10,-10 },
        {-10,  5,  0,  0,  0,  0,  5,-10 },
        {-20,-10,-10,-10,-10,-10,-10,-20 }
    };

    private static readonly int[,] RookTable = {
        {  0,  0,  0,  0,  0,  0,  0,  0 },
        {  5, 10, 10, 10, 10, 10, 10,  5 },
        { -5,  0,  0,  0,  0,  0,  0, -5 },
        { -5,  0,  0,  0,  0,  0,  0, -5 },
        { -5,  0,  0,  0,  0,  0,  0, -5 },
        { -5,  0,  0,  0,  0,  0,  0, -5 },
        { -5,  0,  0,  0,  0,  0,  0, -5 },
        {  0,  0,  0,  5,  5,  0,  0,  0 }
    };

    private static readonly int[,] QueenTable = {
        {-20,-10,-10, -5, -5,-10,-10,-20 },
        {-10,  0,  0,  0,  0,  0,  0,-10 },
        {-10,  0,  5,  5,  5,  5,  0,-10 },
        { -5,  0,  5,  5,  5,  5,  0, -5 },
        {  0,  0,  5,  5,  5,  5,  0, -5 },
        {-10,  5,  5,  5,  5,  5,  0,-10 },
        {-10,  0,  5,  0,  0,  0,  0,-10 },
        {-20,-10,-10, -5, -5,-10,-10,-20 }
    };

    private static readonly int[,] KingTable = {
        {-30,-40,-40,-50,-50,-40,-40,-30 },
        {-30,-40,-40,-50,-50,-40,-40,-30 },
        {-30,-40,-40,-50,-50,-40,-40,-30 },
        {-30,-40,-40,-50,-50,-40,-40,-30 },
        {-20,-30,-30,-40,-40,-30,-30,-20 },
        {-10,-20,-20,-20,-20,-20,-20,-10 },
        { 20, 20,  0,  0,  0,  0, 20, 20 },
        { 20, 30, 10,  0,  0, 10, 30, 20 }
    };

    public static char[,] ParseFenToBoard(string fen)
    {
        var board = new char[8, 8];
        for (int r = 0; r < 8; r++)
            for (int f = 0; f < 8; f++)
                board[r, f] = ' ';

        if (string.IsNullOrWhiteSpace(fen)) return board;

        var parts = fen.Trim().Split(' ');
        var rows = parts[0].Split('/');

        if (rows.Length != 8) return board;

        for (int r = 0; r < 8; r++)
        {
            int rank = 7 - r;
            int file = 0;
            foreach (char c in rows[r])
            {
                if (char.IsDigit(c))
                {
                    file += (c - '0');
                }
                else if (file < 8)
                {
                    board[rank, file] = c;
                    file++;
                }
            }
        }

        return board;
    }

    public static string BoardToFen(char[,] board, bool isWhiteTurn = true, string castling = "KQkq")
    {
        var sb = new StringBuilder();
        for (int rank = 7; rank >= 0; rank--)
        {
            int emptyCount = 0;
            for (int file = 0; file < 8; file++)
            {
                char piece = board[rank, file];
                if (piece == ' ')
                {
                    emptyCount++;
                }
                else
                {
                    if (emptyCount > 0)
                    {
                        sb.Append(emptyCount);
                        emptyCount = 0;
                    }
                    sb.Append(piece);
                }
            }
            if (emptyCount > 0)
            {
                sb.Append(emptyCount);
            }
            if (rank > 0)
            {
                sb.Append('/');
            }
        }

        sb.Append(isWhiteTurn ? " w " : " b ");
        sb.Append(string.IsNullOrEmpty(castling) ? "-" : castling);
        sb.Append(" - 0 1");
        return sb.ToString();
    }

    public static string PositionToSquare(Position pos)
    {
        char fileChar = (char)('a' + pos.File);
        int rankNum = pos.Rank + 1;
        return $"{fileChar}{rankNum}";
    }

    public static Position SquareToPosition(string square)
    {
        if (string.IsNullOrEmpty(square) || square.Length < 2)
            return new Position { File = 0, Rank = 0 };

        int file = char.ToLower(square[0]) - 'a';
        int rank = square[1] - '1';
        return new Position { File = Math.Clamp(file, 0, 7), Rank = Math.Clamp(rank, 0, 7) };
    }

    public static string FormatUciMove(Position from, Position to, char? promo = null)
    {
        string fromSq = PositionToSquare(from);
        string toSq = PositionToSquare(to);
        string promoStr = promo.HasValue ? char.ToLower(promo.Value).ToString() : "";
        return $"{fromSq}{toSq}{promoStr}";
    }

    public static Position? FindKing(char[,] board, bool forWhite)
    {
        char targetKing = forWhite ? 'K' : 'k';
        for (int r = 0; r < 8; r++)
        {
            for (int f = 0; f < 8; f++)
            {
                if (board[r, f] == targetKing)
                    return new Position { Rank = r, File = f };
            }
        }
        return null;
    }

    public static bool IsSquareAttacked(char[,] board, Position square, bool byWhite)
    {
        int r = square.Rank;
        int f = square.File;

        // 1. Pedoni
        int pawnRank = byWhite ? r - 1 : r + 1;
        if (pawnRank >= 0 && pawnRank < 8)
        {
            char enemyPawn = byWhite ? 'P' : 'p';
            if (f - 1 >= 0 && board[pawnRank, f - 1] == enemyPawn) return true;
            if (f + 1 < 8 && board[pawnRank, f + 1] == enemyPawn) return true;
        }

        // 2. Cavalli
        char enemyKnight = byWhite ? 'N' : 'n';
        int[] knightDr = { 2, 2, 1, 1, -1, -1, -2, -2 };
        int[] knightDf = { 1, -1, 2, -2, 2, -2, 1, -1 };
        for (int i = 0; i < 8; i++)
        {
            int nr = r + knightDr[i];
            int nf = f + knightDf[i];
            if (nr >= 0 && nr < 8 && nf >= 0 && nf < 8 && board[nr, nf] == enemyKnight)
                return true;
        }

        // 3. Re
        char enemyKing = byWhite ? 'K' : 'k';
        for (int dr = -1; dr <= 1; dr++)
        {
            for (int df = -1; df <= 1; df++)
            {
                if (dr == 0 && df == 0) continue;
                int nr = r + dr;
                int nf = f + df;
                if (nr >= 0 && nr < 8 && nf >= 0 && nf < 8 && board[nr, nf] == enemyKing)
                    return true;
            }
        }

        // 4. Linee rette (Torre, Regina)
        char enemyRook = byWhite ? 'R' : 'r';
        char enemyQueen = byWhite ? 'Q' : 'q';
        (int, int)[] straightDirs = { (1, 0), (-1, 0), (0, 1), (0, -1) };
        foreach (var (dr, df) in straightDirs)
        {
            int cr = r + dr;
            int cf = f + df;
            while (cr >= 0 && cr < 8 && cf >= 0 && cf < 8)
            {
                char piece = board[cr, cf];
                if (piece != ' ')
                {
                    if (piece == enemyRook || piece == enemyQueen) return true;
                    break;
                }
                cr += dr;
                cf += df;
            }
        }

        // 5. Diagonali (Alfiere, Regina)
        char enemyBishop = byWhite ? 'B' : 'b';
        (int, int)[] diagDirs = { (1, 1), (1, -1), (-1, 1), (-1, -1) };
        foreach (var (dr, df) in diagDirs)
        {
            int cr = r + dr;
            int cf = f + df;
            while (cr >= 0 && cr < 8 && cf >= 0 && cf < 8)
            {
                char piece = board[cr, cf];
                if (piece != ' ')
                {
                    if (piece == enemyBishop || piece == enemyQueen) return true;
                    break;
                }
                cr += dr;
                cf += df;
            }
        }

        return false;
    }

    public static bool IsKingInCheck(char[,] board, bool forWhite)
    {
        var kingPos = FindKing(board, forWhite);
        if (!kingPos.HasValue) return false;
        return IsSquareAttacked(board, kingPos.Value, !forWhite);
    }

    public static List<(Position From, Position To)> GetPseudoLegalMoves(char[,] board, bool forWhite, bool canCastleK = true, bool canCastleQ = true)
    {
        var moves = new List<(Position From, Position To)>();

        for (int r = 0; r < 8; r++)
        {
            for (int f = 0; f < 8; f++)
            {
                char p = board[r, f];
                if (p == ' ') continue;
                bool isWhitePiece = char.IsUpper(p);
                if (isWhitePiece != forWhite) continue;

                var from = new Position { Rank = r, File = f };
                char pieceLower = char.ToLower(p);

                switch (pieceLower)
                {
                    case 'p':
                        int dir = forWhite ? 1 : -1;
                        int startRank = forWhite ? 1 : 6;

                        int forwardRank = r + dir;
                        if (forwardRank >= 0 && forwardRank < 8 && board[forwardRank, f] == ' ')
                        {
                            moves.Add((from, new Position { Rank = forwardRank, File = f }));

                            int doubleRank = r + (2 * dir);
                            if (r == startRank && board[doubleRank, f] == ' ')
                            {
                                moves.Add((from, new Position { Rank = doubleRank, File = f }));
                            }
                        }

                        foreach (int df in new[] { -1, 1 })
                        {
                            int targetFile = f + df;
                            if (targetFile >= 0 && targetFile < 8 && forwardRank >= 0 && forwardRank < 8)
                            {
                                char targetPiece = board[forwardRank, targetFile];
                                if (targetPiece != ' ' && char.IsUpper(targetPiece) != forWhite)
                                {
                                    moves.Add((from, new Position { Rank = forwardRank, File = targetFile }));
                                }
                            }
                        }
                        break;

                    case 'n':
                        int[] knightDr = { 2, 2, 1, 1, -1, -1, -2, -2 };
                        int[] knightDf = { 1, -1, 2, -2, 2, -2, 1, -1 };
                        for (int i = 0; i < 8; i++)
                        {
                            int nr = r + knightDr[i];
                            int nf = f + knightDf[i];
                            if (nr >= 0 && nr < 8 && nf >= 0 && nf < 8)
                            {
                                char target = board[nr, nf];
                                if (target == ' ' || char.IsUpper(target) != forWhite)
                                    moves.Add((from, new Position { Rank = nr, File = nf }));
                            }
                        }
                        break;

                    case 'b':
                        AddRayMoves(board, from, moves, forWhite, new[] { (1, 1), (1, -1), (-1, 1), (-1, -1) });
                        break;

                    case 'r':
                        AddRayMoves(board, from, moves, forWhite, new[] { (1, 0), (-1, 0), (0, 1), (0, -1) });
                        break;

                    case 'q':
                        AddRayMoves(board, from, moves, forWhite, new[] { (1, 1), (1, -1), (-1, 1), (-1, -1), (1, 0), (-1, 0), (0, 1), (0, -1) });
                        break;

                    case 'k':
                        for (int dr = -1; dr <= 1; dr++)
                        {
                            for (int df = -1; df <= 1; df++)
                            {
                                if (dr == 0 && df == 0) continue;
                                int nr = r + dr;
                                int nf = f + df;
                                if (nr >= 0 && nr < 8 && nf >= 0 && nf < 8)
                                {
                                    char target = board[nr, nf];
                                    if (target == ' ' || char.IsUpper(target) != forWhite)
                                        moves.Add((from, new Position { Rank = nr, File = nf }));
                                }
                            }
                        }

                        int homeRank = forWhite ? 0 : 7;
                        char expectedRook = forWhite ? 'R' : 'r';

                        if (r == homeRank && f == 4)
                        {
                            if (canCastleK && board[homeRank, 7] == expectedRook &&
                                board[homeRank, 5] == ' ' && board[homeRank, 6] == ' ')
                            {
                                if (!IsSquareAttacked(board, new Position { Rank = homeRank, File = 4 }, !forWhite) &&
                                    !IsSquareAttacked(board, new Position { Rank = homeRank, File = 5 }, !forWhite) &&
                                    !IsSquareAttacked(board, new Position { Rank = homeRank, File = 6 }, !forWhite))
                                {
                                    moves.Add((from, new Position { Rank = homeRank, File = 6 }));
                                }
                            }

                            if (canCastleQ && board[homeRank, 0] == expectedRook &&
                                board[homeRank, 1] == ' ' && board[homeRank, 2] == ' ' && board[homeRank, 3] == ' ')
                            {
                                if (!IsSquareAttacked(board, new Position { Rank = homeRank, File = 4 }, !forWhite) &&
                                    !IsSquareAttacked(board, new Position { Rank = homeRank, File = 3 }, !forWhite) &&
                                    !IsSquareAttacked(board, new Position { Rank = homeRank, File = 2 }, !forWhite))
                                {
                                    moves.Add((from, new Position { Rank = homeRank, File = 2 }));
                                }
                            }
                        }
                        break;
                }
            }
        }

        return moves;
    }

    private static void AddRayMoves(char[,] board, Position from, List<(Position From, Position To)> moves, bool forWhite, (int dr, int df)[] directions)
    {
        foreach (var (dr, df) in directions)
        {
            int r = from.Rank + dr;
            int f = from.File + df;
            while (r >= 0 && r < 8 && f >= 0 && f < 8)
            {
                char target = board[r, f];
                if (target == ' ')
                {
                    moves.Add((from, new Position { Rank = r, File = f }));
                }
                else
                {
                    if (char.IsUpper(target) != forWhite)
                    {
                        moves.Add((from, new Position { Rank = r, File = f }));
                    }
                    break;
                }
                r += dr;
                f += df;
            }
        }
    }

    public static List<(Position From, Position To)> GetLegalMoves(char[,] board, bool forWhite, bool canCastleK = true, bool canCastleQ = true)
    {
        var pseudo = GetPseudoLegalMoves(board, forWhite, canCastleK, canCastleQ);
        var legal = new List<(Position From, Position To)>();

        foreach (var move in pseudo)
        {
            char movingPiece = board[move.From.Rank, move.From.File];
            char targetPiece = board[move.To.Rank, move.To.File];

            char placedPiece = movingPiece;
            if (char.ToLower(movingPiece) == 'p')
            {
                if (forWhite && move.To.Rank == 7) placedPiece = 'Q';
                else if (!forWhite && move.To.Rank == 0) placedPiece = 'q';
            }

            board[move.To.Rank, move.To.File] = placedPiece;
            board[move.From.Rank, move.From.File] = ' ';

            bool isCastling = char.ToLower(movingPiece) == 'k' && Math.Abs(move.To.File - move.From.File) == 2;
            int rookFromCol = -1, rookToCol = -1;
            char rookPiece = ' ';

            if (isCastling)
            {
                if (move.To.File == 6) { rookFromCol = 7; rookToCol = 5; }
                else if (move.To.File == 2) { rookFromCol = 0; rookToCol = 3; }

                if (rookFromCol >= 0)
                {
                    rookPiece = board[move.From.Rank, rookFromCol];
                    board[move.From.Rank, rookToCol] = rookPiece;
                    board[move.From.Rank, rookFromCol] = ' ';
                }
            }

            bool kingInCheck = IsKingInCheck(board, forWhite);

            board[move.From.Rank, move.From.File] = movingPiece;
            board[move.To.Rank, move.To.File] = targetPiece;
            if (isCastling && rookFromCol >= 0)
            {
                board[move.From.Rank, rookFromCol] = rookPiece;
                board[move.From.Rank, rookToCol] = ' ';
            }

            if (!kingInCheck)
            {
                legal.Add(move);
            }
        }

        return legal;
    }

    public static int EvaluateBoard(char[,] board)
    {
        int whiteScore = 0;
        int blackScore = 0;

        for (int r = 0; r < 8; r++)
        {
            for (int f = 0; f < 8; f++)
            {
                char p = board[r, f];
                if (p == ' ') continue;

                bool isWhite = char.IsUpper(p);
                char pieceLower = char.ToLower(p);
                int baseVal = PieceValues.GetValueOrDefault(pieceLower, 0);

                int tableVal = 0;
                int rankIdx = isWhite ? (7 - r) : r;

                switch (pieceLower)
                {
                    case 'p': tableVal = PawnTable[rankIdx, f]; break;
                    case 'n': tableVal = KnightTable[rankIdx, f]; break;
                    case 'b': tableVal = BishopTable[rankIdx, f]; break;
                    case 'r': tableVal = RookTable[rankIdx, f]; break;
                    case 'q': tableVal = QueenTable[rankIdx, f]; break;
                    case 'k': tableVal = KingTable[rankIdx, f]; break;
                }

                int totalVal = baseVal + tableVal;
                if (isWhite) whiteScore += totalVal;
                else blackScore += totalVal;
            }
        }

        return whiteScore - blackScore;
    }

    private static int Minimax(char[,] board, int depth, int alpha, int beta, bool isMaximizing)
    {
        if (depth == 0)
        {
            return EvaluateBoard(board);
        }

        var legalMoves = GetLegalMoves(board, isMaximizing);
        if (legalMoves.Count == 0)
        {
            if (IsKingInCheck(board, isMaximizing))
            {
                return isMaximizing ? -100000 + (10 - depth) : 100000 - (10 - depth);
            }
            return 0;
        }

        if (isMaximizing)
        {
            int maxEval = int.MinValue;
            foreach (var m in legalMoves)
            {
                char movingPiece = board[m.From.Rank, m.From.File];
                char targetPiece = board[m.To.Rank, m.To.File];
                board[m.To.Rank, m.To.File] = movingPiece;
                board[m.From.Rank, m.From.File] = ' ';

                int eval = Minimax(board, depth - 1, alpha, beta, false);

                board[m.From.Rank, m.From.File] = movingPiece;
                board[m.To.Rank, m.To.File] = targetPiece;

                maxEval = Math.Max(maxEval, eval);
                alpha = Math.Max(alpha, eval);
                if (beta <= alpha) break;
            }
            return maxEval;
        }
        else
        {
            int minEval = int.MaxValue;
            foreach (var m in legalMoves)
            {
                char movingPiece = board[m.From.Rank, m.From.File];
                char targetPiece = board[m.To.Rank, m.To.File];
                board[m.To.Rank, m.To.File] = movingPiece;
                board[m.From.Rank, m.From.File] = ' ';

                int eval = Minimax(board, depth - 1, alpha, beta, true);

                board[m.From.Rank, m.From.File] = movingPiece;
                board[m.To.Rank, m.To.File] = targetPiece;

                minEval = Math.Min(minEval, eval);
                beta = Math.Min(beta, eval);
                if (beta <= alpha) break;
            }
            return minEval;
        }
    }

    public static string FindBestMove(string fen, bool forWhite, int depth = 3)
    {
        var board = ParseFenToBoard(fen);
        var legalMoves = GetLegalMoves(board, forWhite);

        if (legalMoves.Count == 0) return string.Empty;

        (Position From, Position To) bestMove = legalMoves[0];
        int bestScore = forWhite ? int.MinValue : int.MaxValue;

        var sortedMoves = legalMoves.OrderByDescending(m =>
        {
            char target = board[m.To.Rank, m.To.File];
            return target != ' ' ? PieceValues.GetValueOrDefault(char.ToLower(target), 0) : 0;
        }).ToList();

        foreach (var m in sortedMoves)
        {
            char movingPiece = board[m.From.Rank, m.From.File];
            char targetPiece = board[m.To.Rank, m.To.File];
            board[m.To.Rank, m.To.File] = movingPiece;
            board[m.From.Rank, m.From.File] = ' ';

            int score = Minimax(board, depth - 1, int.MinValue, int.MaxValue, !forWhite);

            board[m.From.Rank, m.From.File] = movingPiece;
            board[m.To.Rank, m.To.File] = targetPiece;

            if (forWhite)
            {
                if (score > bestScore)
                {
                    bestScore = score;
                    bestMove = m;
                }
            }
            else
            {
                if (score < bestScore)
                {
                    bestScore = score;
                    bestMove = m;
                }
            }
        }

        return FormatUciMove(bestMove.From, bestMove.To);
    }

    // Analisi posizionale approfondita per la Modalità Studio
    public static PositionAnalysisResult AnalyzePosition(string fen, int depth = 3)
    {
        var result = new PositionAnalysisResult();
        if (string.IsNullOrWhiteSpace(fen)) return result;

        var board = ParseFenToBoard(fen);
        bool forWhite = !fen.Contains(" b ");

        int rawScore = Minimax(board, depth, int.MinValue, int.MaxValue, forWhite);
        double scoreInPawns = rawScore / 100.0;
        result.ScoreInPawns = scoreInPawns;

        string bestMoveUci = FindBestMove(fen, forWhite, depth);
        result.BestMoveUci = bestMoveUci;

        if (bestMoveUci.Length >= 4)
        {
            string from = bestMoveUci.Substring(0, 2);
            string to = bestMoveUci.Substring(2, 2);
            result.BestMoveSan = $"{from.ToUpper()} ➔ {to.ToUpper()}";
        }

        if (Math.Abs(rawScore) > 90000)
        {
            result.IsMate = true;
            result.ScoreText = rawScore > 0 ? "+#M" : "-#M";
            result.SummaryText = rawScore > 0 ? "Scacco matto forzato per il Bianco!" : "Scacco matto forzato per il Nero!";
        }
        else
        {
            string sign = scoreInPawns > 0 ? "+" : "";
            result.ScoreText = $"{sign}{scoreInPawns:F2}";

            if (Math.Abs(scoreInPawns) < 0.3)
                result.SummaryText = "Posizione pari / in equilibrio.";
            else if (scoreInPawns >= 0.3 && scoreInPawns < 1.5)
                result.SummaryText = "Leggero vantaggio per il Bianco.";
            else if (scoreInPawns >= 1.5 && scoreInPawns < 4.0)
                result.SummaryText = "Chiaro vantaggio per il Bianco.";
            else if (scoreInPawns >= 4.0)
                result.SummaryText = "Vantaggio decisivo per il Bianco.";
            else if (scoreInPawns <= -0.3 && scoreInPawns > -1.5)
                result.SummaryText = "Leggero vantaggio per il Nero.";
            else if (scoreInPawns <= -1.5 && scoreInPawns > -4.0)
                result.SummaryText = "Chiaro vantaggio per il Nero.";
            else
                result.SummaryText = "Vantaggio decisivo per il Nero.";
        }

        return result;
    }
}
