using ChessApp.Core.Helpers;
using ChessApp.Core.Interfaces;
using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;

namespace ChessApp.Engine;

public class ChessEngineService : IChessEngineService
{
    private Process? _process;
    private TaskCompletionSource<string>? _bestMoveTcs;
    private TaskCompletionSource<bool>? _uciOkTcs;
    private Action<string>? _onEvaluationUpdate;
    private bool _isDisposed;
    private bool _isEngineReady;

    public async Task StartEngineAsync(string enginePath)
    {
        if (_process != null && !_process.HasExited) return;

        try
        {
            // Cerca il file eseguibile
            string resolvedPath = ResolveEnginePath(enginePath);
            if (string.IsNullOrEmpty(resolvedPath) || !File.Exists(resolvedPath))
            {
                _isEngineReady = false;
                return;
            }

            _process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = resolvedPath,
                    UseShellExecute = false,
                    RedirectStandardInput = true,
                    RedirectStandardOutput = true,
                    CreateNoWindow = true
                }
            };

            _process.OutputDataReceived += OnOutputDataReceived;
            _process.Start();
            _process.BeginOutputReadLine();

            _uciOkTcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            SendCommand("uci");

            // Attesa con timeout di 1 secondo per non bloccare
            var completedTask = await Task.WhenAny(_uciOkTcs.Task, Task.Delay(1000));
            _isEngineReady = completedTask == _uciOkTcs.Task;
        }
        catch
        {
            _isEngineReady = false;
            _process?.Dispose();
            _process = null;
        }
    }

    private string ResolveEnginePath(string enginePath)
    {
        if (File.Exists(enginePath)) return Path.GetFullPath(enginePath);
        
        string baseDir = AppDomain.CurrentDomain.BaseDirectory;
        string inBase = Path.Combine(baseDir, enginePath);
        if (File.Exists(inBase)) return inBase;

        string inAssets = Path.Combine(baseDir, "Assets", enginePath);
        if (File.Exists(inAssets)) return inAssets;

        return enginePath;
    }

    public Task SetEloAsync(int elo)
    {
        if (_isEngineReady)
        {
            SendCommand("setoption name UCI_LimitStrength value true");
            SendCommand($"setoption name UCI_Elo value {elo}");
        }
        return Task.CompletedTask;
    }

    public async Task<string> GetBestMoveAsync(string fen, int depth = 12, int? timeLimitMs = null)
    {
        int timeout = timeLimitMs ?? 800;
        bool isWhite = !fen.Contains(" b ");

        if (_process == null || _process.HasExited || !_isEngineReady)
        {
            return ChessGameLogic.FindBestMove(fen, isWhite, depth: 3);
        }

        try
        {
            _bestMoveTcs = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);

            SendCommand($"position fen {fen}");
            SendCommand($"go depth {depth} movetime {timeout}");

            var winner = await Task.WhenAny(_bestMoveTcs.Task, Task.Delay(timeout + 500));
            if (winner == _bestMoveTcs.Task && !string.IsNullOrWhiteSpace(_bestMoveTcs.Task.Result))
            {
                return _bestMoveTcs.Task.Result;
            }
        }
        catch
        {
            // In caso di errore o timeout, usa il motore avanzato integrato
        }

        return ChessGameLogic.FindBestMove(fen, isWhite, depth: 3);
    }

    public void StartLiveAnalysis(string fen, Action<string> onEvaluationUpdate)
    {
        _onEvaluationUpdate = onEvaluationUpdate;
        if (_isEngineReady)
        {
            SendCommand($"position fen {fen}");
            SendCommand("go infinite");
        }
        else
        {
            _onEvaluationUpdate?.Invoke("Valutazione: Engine Stockfish non collegato (utilizzato motore euristico rapido).");
        }
    }

    public void StopLiveAnalysis()
    {
        if (_isEngineReady)
        {
            SendCommand("stop");
        }
        _onEvaluationUpdate = null;
    }

    private void SendCommand(string command)
    {
        if (_process != null && !_process.HasExited)
        {
            try
            {
                _process.StandardInput.WriteLine(command);
            }
            catch { }
        }
    }

    private void OnOutputDataReceived(object? sender, DataReceivedEventArgs e)
    {
        var line = e.Data;
        if (string.IsNullOrWhiteSpace(line)) return;

        if (line == "uciok" && _uciOkTcs != null && !_uciOkTcs.Task.IsCompleted)
        {
            _uciOkTcs.TrySetResult(true);
        }
        else if (line.StartsWith("bestmove") && _bestMoveTcs != null && !_bestMoveTcs.Task.IsCompleted)
        {
            var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length > 1)
            {
                _bestMoveTcs.TrySetResult(parts[1]);
            }
        }
        else if (line.StartsWith("info ") && _onEvaluationUpdate != null)
        {
            _onEvaluationUpdate.Invoke(line);
        }
    }

    public void Dispose()
    {
        if (_isDisposed) return;
        _isDisposed = true;

        if (_process != null)
        {
            try
            {
                SendCommand("quit");
                if (!_process.WaitForExit(500))
                {
                    _process.Kill();
                }
            }
            catch { }
            finally
            {
                _process.Dispose();
                _process = null;
            }
        }
    }
}
