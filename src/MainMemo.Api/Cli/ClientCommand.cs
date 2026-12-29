using MainMemo.Core;
using MainMemo.Core.Clients;
using MainMemo.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace MainMemo.Api.Cli;

/// <summary>client create --name "Claude Code - notebook" [--transport url] [--permissions a,b] [--email x]</summary>
public static class ClientCommand
{
    private const string Usage =
        "Uso: client create --name NOME [--transport header|url] [--permissions memory:read,...] [--email E-MAIL]";

    public static async Task<int> Run(IServiceProvider services, string[] args)
    {
        await using var scope = services.CreateAsyncScope();
        var email = Option(args, "email") ?? services.GetRequiredService<IConfiguration>()["BOOTSTRAP_EMAIL"];
        var name = Option(args, "name");

        if (args is not ["client", "create", ..] || name is null || string.IsNullOrWhiteSpace(email))
        {
            return Fail(Usage);
        }

        var userId = await FindUser(scope.ServiceProvider.GetRequiredService<MemoDb>(), email);
        if (userId == 0) return Fail($"Usuário {email} não existe.");

        try
        {
            var created = await scope.ServiceProvider.GetRequiredService<ClientService>().Create(
                userId,
                name,
                Option(args, "transport") ?? Transport.Header,
                Option(args, "permissions")?.Split(','));

            Console.WriteLine($"""
                Cliente #{created.Client.Id} criado. O token aparece só agora:
                {created.Token}
                Reinicie a API para ele valer já (ou espere a próxima hora cheia).
                """);
            return 0;
        }
        catch (DomainException error)
        {
            return Fail(error.Message);
        }
    }

    private static string? Option(string[] args, string name)
    {
        var index = Array.IndexOf(args, $"--{name}");

        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }

    private static Task<long> FindUser(MemoDb db, string email)
    {
        var address = email.ToLowerInvariant();

        return db.Users.Where(user => user.Email.ToLower() == address).Select(user => user.Id).FirstOrDefaultAsync();
    }

    private static int Fail(string message)
    {
        Console.Error.WriteLine(message);
        return 1;
    }
}
