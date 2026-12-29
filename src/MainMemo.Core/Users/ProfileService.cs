using MainMemo.Core.Data;
using MainMemo.Core.Jobs;
using MainMemo.Core.Knowledge;
using Microsoft.AspNetCore.Identity;

namespace MainMemo.Core.Users;

/// <summary>O que cada pessoa muda na própria conta.</summary>
public class ProfileService(
    UserManager<AppUser> users,
    UserDirectory directory,
    Links links,
    AccountEmails emails)
{
    public async Task<AppUser> Update(Actor actor, string displayName, string timeZone)
    {
        actor.RequirePanel();
        var user = await directory.Get(actor.UserId);

        user.DisplayName = TextRules.Name(displayName);
        user.TimeZone = Recurrence.Zone(timeZone).Id;
        await users.UpdateAsync(user).OrThrow();

        return user;
    }

    /// <summary>O novo endereço só passa a valer depois de confirmado pelo link enviado a ele.</summary>
    public async Task RequestEmailChange(Actor actor, string newEmail, string password)
    {
        actor.RequirePanel();
        var user = await directory.Get(actor.UserId);
        var address = EmailAddress.Require(newEmail);

        if (!await users.CheckPasswordAsync(user, password)) throw DomainException.Validation("A senha atual está errada.");
        if (await directory.FindByEmail(address) is not null)
        {
            throw DomainException.Validation("Não foi possível usar esse e-mail.");
        }

        var token = await users.GenerateChangeEmailTokenAsync(user, address);

        await emails.SendEmailConfirmation(address, links.EmailChange(user.Id, address, token));
        await emails.SendEmailChangeNotice(user.Email!, address);
    }

    public async Task<AppUser> ConfirmEmailChange(long userId, string newEmail, string token)
    {
        var user = await directory.Get(userId);
        var address = EmailAddress.Require(newEmail);

        await users.ChangeEmailAsync(user, address, token).OrThrow();
        await users.SetUserNameAsync(user, address).OrThrow();

        return user;
    }
}
