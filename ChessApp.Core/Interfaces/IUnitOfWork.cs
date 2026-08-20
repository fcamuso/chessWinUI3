using System;
using System.Threading.Tasks;

namespace ChessApp.Core.Interfaces;

public interface IUnitOfWork : IDisposable
{
    IGameRepository Games { get; }
    Task<int> CommitAsync();
}
