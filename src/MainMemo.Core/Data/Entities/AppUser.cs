using Microsoft.AspNetCore.Identity;

namespace MainMemo.Core.Data;

/// <summary>Uma pessoa. Senha, bloqueio e confirmação de e-mail vêm do ASP.NET Core Identity.</summary>
public class AppUser : IdentityUser<long>
{
    public required string DisplayName { get; set; }
    public string TimeZone { get; set; } = "America/Sao_Paulo";

    /// <summary>Administrador do sistema: convida e desativa usuários. Não dá acesso às memórias de ninguém.</summary>
    public bool IsAdmin { get; set; }

    public DateTimeOffset? DisabledAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
