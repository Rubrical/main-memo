using MainMemo.Core.Auth;
using MainMemo.Core.Clients;
using MainMemo.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace MainMemo.Api.Hosting;

public static class Startup
{
    /// <summary>Aplica as migrations e garante o primeiro usuário.</summary>
    public static async Task PrepareDatabase(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<MemoDb>();

        await db.Database.MigrateAsync();

        var email = app.Configuration["BOOTSTRAP_EMAIL"];
        if (!string.IsNullOrWhiteSpace(email))
        {
            await db.EnsureUser(email, scope.ServiceProvider.GetRequiredService<TimeProvider>());
        }
    }

    public static async Task LoadClientCache(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var registry = app.Services.GetRequiredService<ClientRegistry>();

        await registry.Load(scope.ServiceProvider.GetRequiredService<MemoDb>());
    }
}
