using MainMemo.Core.Clients;
using MainMemo.Core.Data;
using MainMemo.Core.Users;
using Microsoft.EntityFrameworkCore;

namespace MainMemo.Api.Hosting;

public static class Startup
{
    public static async Task PrepareDatabase(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<MemoDb>().Database.MigrateAsync();
    }

    public static async Task EnsureFirstAdmin(this WebApplication app)
    {
        var email = app.Configuration["BOOTSTRAP_EMAIL"];
        if (string.IsNullOrWhiteSpace(email)) return;

        await using var scope = app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<FirstAdmin>().Ensure(email);
    }

    public static async Task LoadClientCache(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var registry = app.Services.GetRequiredService<ClientRegistry>();

        await registry.Load(scope.ServiceProvider.GetRequiredService<MemoDb>());
    }
}
