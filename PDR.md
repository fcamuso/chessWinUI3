# PRD: Applicazione Desktop Scacchi WinUI 3

## 1. Overview e Scope
* **Obiettivo:** Applicazione desktop per scacchi con gestione partite locali, interfacciamento engine UCI (Stockfish) e salvataggio storico.
* **Metodologia:** Vibe Coding Consapevole e Parcellizzato.
* **Funzionalità:**
  * Umano vs Umano (con/senza tempo, validazione mosse).
  * Umano vs Computer (integrazione UCI, selezione ELO).
  * Modalità Studio (caricamento FEN, analisi live).
  * Gestione Salvataggi (persistenza stato e storico mosse).

## 2. Architettura di Sistema e Struttura della Solution .NET
Solution sviluppata in Visual Studio 18.
* `ChessApp.sln`
  * `ChessApp.Core` (Libreria di classi: Modelli di dominio, Logica di validazione, Interfacce).
  * `ChessApp.Engine` (Wrapper UCI per interfacciamento con processi esterni es. Stockfish).
  * `ChessApp.Data.Abstractions` (Interfacce `IUnitOfWork`, `IRepository<T>`).
  * `ChessApp.Data.SQLite` (Implementazione DAL, via EF Core o Dapper).
  * `ChessApp.Data.MariaDB` (Implementazione DAL alternativa).
  * `ChessApp.UI` (Progetto Windows App SDK, WinUI 3, MVVM, Configurazione DI).

## 3. Design del Database Agnostico
* **Astrazione:** La business logic dipende esclusivamente da `ChessApp.Data.Abstractions`.
* **Configurazione:** Provider di default impostato tramite `appsettings.json`.
* **Dependency Injection (DI):** Registrazione condizionale nel container a runtime.

```csharp
// Setup condizionale nel layer UI (App.xaml.cs / host builder)
var dbProvider = configuration["DatabaseProvider"];
if (dbProvider == "SQLite")
    services.AddSQLiteDataAccess(configuration.GetConnectionString("SQLiteConnection"));
else if (dbProvider == "MariaDB")
    services.AddMariaDBDataAccess(configuration.GetConnectionString("MariaDBConnection"));
```

## 4. Modelli di Dominio
```csharp
namespace ChessApp.Core.Models;

public struct Position
{
    public int File { get; init; } // 0-7 (A-H)
    public int Rank { get; init; } // 0-7 (1-8)
}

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

public class GameState
{
    public int Id { get; set; }
    public string CurrentFEN { get; set; }
    public List<Move> MoveHistory { get; set; } = new();
    public TimeSpan? WhiteTimeRemaining { get; set; }
    public TimeSpan? BlackTimeRemaining { get; set; }
    public bool IsGameOver { get; set; }
}
```

## 5. Interfacce di Servizio (Layer UCI e Persistenza)
```csharp
namespace ChessApp.Core.Interfaces;

public interface IChessEngineService : IDisposable
{
    Task StartEngineAsync(string enginePath);
    Task SetEloAsync(int elo);
    Task<string> GetBestMoveAsync(string fen, int depth = 15, int? timeLimitMs = null);
    void StartLiveAnalysis(string fen, Action<string> onEvaluationUpdate);
    void StopLiveAnalysis();
}

public interface IGameRepository
{
    Task<int> SaveGameAsync(GameState game);
    Task<GameState> LoadGameAsync(int gameId);
    Task<IEnumerable<GameState>> GetAllSavedGamesAsync();
    Task DeleteGameAsync(int gameId);
}

public interface IUnitOfWork : IDisposable
{
    IGameRepository Games { get; }
    Task<int> CommitAsync();
}
```

## 6. Layer UI (WinUI 3 & MVVM)
Architettura delle viste e ViewModels, supportata da `CommunityToolkit.Mvvm` e `Microsoft.Extensions.DependencyInjection`.

* **`App.xaml` / `App.xaml.cs`**
  * Configurazione del container IoC. Registrazione interfacce Core, Data, Engine e UI.
* **`MainPage.xaml` / `MainViewModel.cs`**
  * Gestione navigazione (Frame principale). Selezione modalità di gioco.
  * Dipendenze: Sistema di navigazione WinUI.
* **`BoardControl.xaml` / `BoardViewModel.cs`**
  * Rendering scacchiera (Grid/Canvas XAML) e gestione input (drag & drop).
  * Dipendenze: `IChessEngineService` (mosse PC, analisi), `IUnitOfWork` (salvataggi).
* **`GameSettingsDialog.xaml` / `SettingsViewModel.cs`**
  * UI per configurare tempo (Blitz, Rapid), colore giocatore, ELO.
  * Dipendenze: Configurazione e preferenze di gioco.
* **`StudyControl.xaml` / `StudyViewModel.cs`**
  * Input/Output per stringhe FEN. Visualizzazione del testo di analisi live fornito dall'engine.
  * Dipendenze: `IChessEngineService`.

## 7. Task di Implementazione (Parcellizzazione per Antigravity)
Fornire i seguenti prompt in modo atomico e sequenziale:

1. **Setup Solution in VS 18:** "Genera la solution `ChessApp.sln` con struttura a progetti: `Core`, `Engine`, `Data.Abstractions`, `Data.SQLite`, `UI` (WinUI 3). Configura le dipendenze tra progetti."
2. **Definizione Dominio e Astrazioni:** "Nel progetto `Core`, crea le struct/classi fornite (`Position`, `Move`, `GameState`) e le interfacce (`IChessEngineService`, `IGameRepository`, `IUnitOfWork`)."
3. **Sviluppo DAL SQLite:** "Nel progetto `Data.SQLite`, implementa le interfacce repository fornite usando provider SQLite. Fornisci il metodo di estensione per la DI."
4. **Sviluppo Wrapper UCI:** "Nel progetto `Engine`, implementa `IChessEngineService`. Avvia un processo esterno (Stockfish) e gestisci i flussi I/O standard."
5. **Setup WinUI 3 e MVVM:** "In `UI`, configura l'Host generico per la DI in `App.xaml.cs`. Installa `CommunityToolkit.Mvvm` e definisci la struttura `MainPage`."
6. **Costruzione Scacchiera (UI):** "Implementa `BoardControl.xaml` e `BoardViewModel.cs`. Genera la UI della scacchiera con il binding dati allo stato della partita."
7. **Integrazione Engine e Salvataggio:** "Connetti BoardViewModel a IChessEngineService per il PvE e a IUnitOfWork per salvare periodicamente il GameState in DB."