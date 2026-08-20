using ChessApp.Core.Interfaces;
using System.Threading.Tasks;

namespace ChessApp.Data.SQLite;

public class UnitOfWork : IUnitOfWork
{
    private readonly ChessDbContext _context;
    public IGameRepository Games { get; }

    public UnitOfWork(ChessDbContext context, IGameRepository games)
    {
        _context = context;
        Games = games;
    }

    public async Task<int> CommitAsync()
    {
        return await _context.SaveChangesAsync();
    }

    public void Dispose()
    {
        _context.Dispose();
    }
}
