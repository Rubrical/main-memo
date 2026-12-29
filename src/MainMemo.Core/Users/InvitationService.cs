using MainMemo.Core.Data;
using MainMemo.Core.Knowledge;
using Microsoft.AspNetCore.Identity;

namespace MainMemo.Core.Users;

/// <summary>Só se entra por convite. Aceitar o convite confirma o e-mail e define a senha.</summary>
public class InvitationService(
    UserManager<AppUser> users,
    UserDirectory directory,
    Links links,
    AccountEmails emails)
{
    public async Task<AppUser> Invite(string email, bool isAdmin = false)
    {
        var address = EmailAddress.Require(email);
        if (await directory.FindByEmail(address) is not null)
        {
            throw DomainException.Duplicate("Já existe uma conta com esse e-mail.");
        }

        var user = await directory.Create(address, isAdmin);
        await Send(user);

        return user;
    }

    public async Task Resend(long userId)
    {
        var user = await directory.Get(userId);
        if (user.EmailConfirmed) throw DomainException.Validation("Essa pessoa já aceitou o convite.");

        await Send(user);
    }

    public async Task<string> CreateLink(AppUser user)
    {
        var token = await users.GenerateUserTokenAsync(user, InvitationTokenProvider.ProviderName, InvitationTokenProvider.Purpose);

        return links.Invitation(user.Id, token);
    }

    public async Task<AppUser> Accept(long userId, string token, string displayName, string password)
    {
        var user = await directory.Get(userId);
        var valid = !user.EmailConfirmed && await users.VerifyUserTokenAsync(
            user, InvitationTokenProvider.ProviderName, InvitationTokenProvider.Purpose, token);

        if (!valid) throw DomainException.Validation("O convite é inválido, já foi usado ou expirou.");

        user.DisplayName = TextRules.Name(displayName);
        user.EmailConfirmed = true;

        // Definir a senha troca o "security stamp", o que invalida o link usado.
        await users.AddPasswordAsync(user, password).OrThrow();

        return user;
    }

    private async Task Send(AppUser user) => await emails.SendInvitation(user.Email!, await CreateLink(user));
}
