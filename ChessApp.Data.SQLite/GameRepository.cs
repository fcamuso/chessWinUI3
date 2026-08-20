using ChessApp.Core.Interfaces;
using ChessApp.Core.Models;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ChessApp.Data.SQLite;

public class GameRepository : IGameRepository
{
    private readonly ChessDbContext _context;

    public GameRepository(ChessDbContext context)
    {
        _context = context;
    }

    public async Task<int> SaveGameAsync(GameState game)
    {
        if (game.Id == 0)
        {
            await _context.Games.AddAsync(game);
        }
        else
        {
            _context.Games.Update(game);
        }
        return game.Id; 
    }

    public async Task<GameState> LoadGameAsync(int gameId)
    {
        return await _context.Games.FindAsync(gameId);
    }

    public async Task<IEnumerable<GameState>> GetAllSavedGamesAsync()
    {
        return await _context.Games.ToListAsync();
    }

    public async Task DeleteGameAsync(int gameId)
    {
        var game = await _context.Games.FindAsync(gameId);
        if (game != null)
        {
            _context.Games.Remove(game);
        }
    }
}
