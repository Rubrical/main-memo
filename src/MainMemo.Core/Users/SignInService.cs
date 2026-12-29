using MainMemo.Core.Data;
using Microsoft.AspNetCore.Identity;

namespace MainMemo.Core.Users;

/// <summary>Confere e-mail e senha, com bloqueio depois de tentativas erradas.</summary>
public class SignInService(UserManager<AppUser> users, UserDirectory directory)
{
    private const string WrongCredentials = "E-mail ou senha incorretos.";

    public async Task<AppUser> Authenticate(string email, string password)
    {
        var user = await directory.FindByEmail(email ?? "");
        if (user is null || !user.EmailConfirmed || user.DisabledAt is not null)
        {
            throw DomainException.Validation(WrongCredentials);
        }

        if (await users.IsLockedOutAsync(user))
        {
            throw DomainException.Validation("Muitas tentativas. Aguarde 15 minutos ou redefina a senha.");
        }

        if (!await users.CheckPasswordAsync(user, password ?? ""))
        {
            await users.AccessFailedAsync(user).OrThrow();
            throw DomainException.Validation(WrongCredentials);
        }

        await users.ResetAccessFailedCountAsync(user).OrThrow();
        return user;
    }

    /// <summary>A sessão deixa de valer se a senha mudou ou a conta foi desativada.</summary>
    public async Task<bool> IsSessionValid(long userId, string securityStamp, bool claimsAdmin)
    {
        var user = await users.FindByIdAsync(userId.ToString());

        return user is { DisabledAt: null }
            && user.SecurityStamp == securityStamp
            && user.IsAdmin == claimsAdmin;
    }
}
