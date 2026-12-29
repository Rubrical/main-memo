using MainMemo.Core.Data;
using Microsoft.AspNetCore.Identity;

namespace MainMemo.Core.Users;

public class PasswordService(
    UserManager<AppUser> users,
    UserDirectory directory,
    Links links,
    AccountEmails emails)
{
    /// <summary>
    /// Não informa se o e-mail existe. O envio não é aguardado, para que o tempo de resposta não denuncie.
    /// </summary>
    public async Task RequestReset(string email)
    {
        var user = await directory.FindByEmail(email ?? "");
        if (user is not { EmailConfirmed: true, DisabledAt: null }) return;

        _ = emails.SendPasswordReset(user.Email!, await CreateResetLink(user));
    }

    public async Task<string> CreateResetLink(AppUser user) =>
        links.PasswordReset(user.Id, await users.GeneratePasswordResetTokenAsync(user));

    public async Task Reset(long userId, string token, string password)
    {
        var user = await directory.Get(userId);
        await users.ResetPasswordAsync(user, token, password).OrThrow();

        await users.SetLockoutEndDateAsync(user, null).OrThrow();
        await users.ResetAccessFailedCountAsync(user).OrThrow();
    }

    public async Task<AppUser> Change(Actor actor, string currentPassword, string newPassword)
    {
        actor.RequirePanel();
        var user = await directory.Get(actor.UserId);

        await users.ChangePasswordAsync(user, currentPassword, newPassword).OrThrow();
        return user;
    }
}
