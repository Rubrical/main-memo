using MainMemo.Core.Clients;
using MainMemo.Core.Users;
using static MainMemo.Api.Cli.CommandLine;

namespace MainMemo.Api.Cli;

/// <summary>client create --name "Claude Code - notebook" [--transport url] [--permissions a,b] [--email x]</summary>
public static class ClientCommand
{
    private const string Usage =
        "Uso: client create --name NOME [--transport header|url] [--permissions memory:read,...] [--email E-MAIL]";

    public static async Task<int> Run(IServiceProvider services, string[] args)
    {
        var email = args.Option("email") ?? services.GetRequiredService<IConfiguration>()["BOOTSTRAP_EMAIL"];
        var name = args.Option("name");

        if (args is not ["client", "create", ..] || name is null || string.IsNullOrWhiteSpace(email))
        {
            return Fail(Usage);
        }

        var user = await services.GetRequiredService<UserDirectory>().FindByEmail(email);
        if (user is null) return Fail($"Usuário {email} não existe.");

        var created = await services.GetRequiredService<ClientService>().Create(
            user.Id,
            name,
            args.Option("transport") ?? Transport.Header,
            args.Option("permissions")?.Split(','));

        Console.WriteLine($"""
            Cliente #{created.Client.Id} criado. O token aparece só agora:
            {created.Token}
            Reinicie a API para ele valer já (ou espere a próxima hora cheia).
            """);
        return 0;
    }
}
