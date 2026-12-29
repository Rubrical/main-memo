using MainMemo.Api.Auth;
using MainMemo.Core.Users;
using Microsoft.AspNetCore.Authentication;

namespace MainMemo.Api.Endpoints;

/// <summary>Entrar, sair e os fluxos que chegam por link de e-mail.</summary>
public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this RouteGroupBuilder api)
    {
        var auth = api.MapGroup("/auth").AllowAnonymous().AddEndpointFilter<AnonymousRateLimit>();

        auth.MapSessionEndpoints();
        auth.MapEmailLinkEndpoints();
    }

    private static void MapSessionEndpoints(this RouteGroupBuilder auth)
    {
        auth.MapPost("/login", async (LoginRequest body, HttpContext context, SignInService signIn) =>
        {
            var user = await signIn.Authenticate(body.Email, body.Password);
            await context.SignIn(user);

            return Results.NoContent();
        });

        auth.MapPost("/logout", async (HttpContext context) =>
        {
            await context.SignOutAsync();
            return Results.NoContent();
        });
    }

    private static void MapEmailLinkEndpoints(this RouteGroupBuilder auth)
    {
        auth.MapPost("/forgot-password", async (ForgotPasswordRequest body, PasswordService passwords) =>
        {
            await passwords.RequestReset(body.Email);
            return Results.NoContent();
        });

        auth.MapPost("/reset-password", async (ResetPasswordRequest body, PasswordService passwords) =>
        {
            await passwords.Reset(body.UserId, body.Token, body.Password);
            return Results.NoContent();
        });

        auth.MapPost("/accept-invitation", async (
            AcceptInvitationRequest body,
            HttpContext context,
            InvitationService invitations) =>
        {
            var user = await invitations.Accept(body.UserId, body.Token, body.DisplayName, body.Password);
            await context.SignIn(user);

            return Results.NoContent();
        });

        auth.MapPost("/confirm-email", async (ConfirmEmailRequest body, ProfileService profiles) =>
        {
            await profiles.ConfirmEmailChange(body.UserId, body.Email, body.Token);
            return Results.NoContent();
        });
    }
}
