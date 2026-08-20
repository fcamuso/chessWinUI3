using System;
using System.Threading.Tasks;

namespace ChessApp.Core.Interfaces;

public interface IChessEngineService : IDisposable
{
    Task StartEngineAsync(string enginePath);
    Task SetEloAsync(int elo);
    Task<string> GetBestMoveAsync(string fen, int depth = 15, int? timeLimitMs = null);
    void StartLiveAnalysis(string fen, Action<string> onEvaluationUpdate);
    void StopLiveAnalysis();
}
