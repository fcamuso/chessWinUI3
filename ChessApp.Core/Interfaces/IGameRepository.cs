using System.Collections.Generic;
using System.Threading.Tasks;
using ChessApp.Core.Models;

namespace ChessApp.Core.Interfaces;

public interface IGameRepository
{
    Task<int> SaveGameAsync(GameState game);
    Task<GameState> LoadGameAsync(int gameId);
    Task<IEnumerable<GameState>> GetAllSavedGamesAsync();
    Task DeleteGameAsync(int gameId);
}
