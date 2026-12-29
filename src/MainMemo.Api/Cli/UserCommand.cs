using MainMemo.Core.Users;
using static MainMemo.Api.Cli.CommandLine;

namespace MainMemo.Api.Cli;

/// <summary>Para quando o e-mail não chega: convidar ou gerar o link de acesso no próprio servidor.</summary>
public static class UserCommand
{
    private const string Usage = "Uso: user invite --email E-MAIL [--admin] | user link --email E-MAIL";

    public static async Task<int> Run(IServiceProvider services, string[] args)
    {
        var email = args.Option("email");
        if (email is null) return Fail(Usage);

        return args switch
        {
            ["user", "invite", ..] => await Invite(services, email, isAdmin: args.Contains("--admin")),
            ["user", "link", ..] => await PrintLink(services, email),
            _ => Fail(Usage),
        };
    }

    private static async Task<int> Invite(IServiceProvider services, string email, bool isAdmin)
    {
        await services.GetRequiredService<InvitationService>().Invite(email, isAdmin);

        return await PrintLink(services, email);
    }

    /// <summary>Convite para quem ainda não aceitou; redefinição de senha para os demais.</summary>
    private static async Task<int> PrintLink(IServiceProvider services, string email)
    {
        var user = await services.GetRequiredService<UserDirectory>().FindByEmail(email);
        if (user is null) return Fail($"Usuário {email} não existe.");

        var link = user.EmailConfirmed
            ? await services.GetRequiredService<PasswordService>().CreateResetLink(user)
            : await services.GetRequiredService<InvitationService>().CreateLink(user);

        Console.WriteLine(link);
        return 0;
    }
}
