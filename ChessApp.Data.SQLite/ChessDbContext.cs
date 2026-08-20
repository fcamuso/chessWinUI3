using ChessApp.Core.Models;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using System.Collections.Generic;

namespace ChessApp.Data.SQLite;

public class ChessDbContext : DbContext
{
    public DbSet<GameState> Games { get; set; }

    public ChessDbContext(DbContextOptions<ChessDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<GameState>(entity =>
        {
            entity.HasKey(e => e.Id);
            
            entity.Property(e => e.MoveHistory)
                  .HasConversion(
                      v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
                      v => JsonSerializer.Deserialize<List<Move>>(v, (JsonSerializerOptions?)null) ?? new List<Move>());
        });
    }
}
