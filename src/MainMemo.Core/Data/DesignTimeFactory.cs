using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MainMemo.Core.Data;

/// <summary>Usada só pelo "dotnet ef" para gerar migrations.</summary>
public class DesignTimeFactory : IDesignTimeDbContextFactory<MemoDb>
{
    public MemoDb CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<MemoDb>().UseNpgsql("Host=localhost").Options);
}
