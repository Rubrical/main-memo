using Microsoft.Extensions.Configuration;

namespace MainMemo.Core.Users;

/// <summary>Os endereços do painel que vão nos e-mails, a partir de PUBLIC_URL.</summary>
public class Links(IConfiguration config)
{
    public string Invitation(long userId, string token) => Build("aceitar-convite", ("usuario", userId.ToString()), ("token", token));

    public string PasswordReset(long userId, string token) =>
        Build("redefinir-senha", ("usuario", userId.ToString()), ("token", token));

    public string EmailChange(long userId, string newEmail, string token) =>
        Build("confirmar-email", ("usuario", userId.ToString()), ("email", newEmail), ("token", token));

    public string TeamInvitation(string token) => Build("convite-equipe", ("token", token));

    private string Build(string path, params (string Name, string Value)[] query)
    {
        var root = config["PUBLIC_URL"]?.TrimEnd('/')
            ?? throw new InvalidOperationException("Defina PUBLIC_URL, o endereço público do painel.");
        var parameters = query.Select(p => $"{p.Name}={Uri.EscapeDataString(p.Value)}");

        return $"{root}/{path}?{string.Join('&', parameters)}";
    }
}
