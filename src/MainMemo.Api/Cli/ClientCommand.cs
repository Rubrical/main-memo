using MainMemo.Core;
using MainMemo.Core.Auth;
using MainMemo.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace MainMemo.Api.Cli;

/// <summary>dotnet MainMemo.Api.dll client create --name "Claude Code - notebook" [--transport url] [--permissions a,b] [--email x]</summary>
public static class ClientCommand
{
    public static async Task<int> Run(IServiceProvider services, string[] args)
    {
        string? Option(string name) => Array.IndexOf(args, $"--{name}") is var i and >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        var email = Option("email") ?? services.GetRequiredService<IConfiguration>()["BOOTSTRAP_EMAIL"];
        if (args is not ["client", "create", ..] || Option("name") is not { } name || string.IsNullOrWhiteSpace(email))
        {
            Console.Error.WriteLine("Uso: client create --name NOME [--transport header|url] [--permissions memory:read,...] [--email E-MAIL]");
            return 1;
        }
        var lower = email.ToLowerInvariant();
        var userId = await services.GetRequiredService<MemoDb>().Users.Where(u => u.Email.ToLower() == lower).Select(u => u.Id).FirstOrDefaultAsync();
        if (userId == 0)
        {
            Console.Error.WriteLine($"Usuário {email} não existe.");
            return 1;
        }
        try
        {
            var created = await services.GetRequiredService<ClientService>().Create(userId, name, Option("transport") ?? "header", Option("permissions")?.Split(','));
            Console.WriteLine($"Cliente #{created.Client.Id} criado. O token aparece só agora:\n{created.Token}\nReinicie a API para ele valer já (ou espere a próxima hora cheia).");
            return 0;
        }
        catch (DomainException e)
        {
            Console.Error.WriteLine(e.Message);
            return 1;
        }
    }
}
