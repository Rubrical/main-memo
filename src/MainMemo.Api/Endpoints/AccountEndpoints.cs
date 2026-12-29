using MainMemo.Api.Auth;
using MainMemo.Core.Users;

namespace MainMemo.Api.Endpoints;

public static class AccountEndpoints
{
    public static void MapAccountEndpoints(this RouteGroupBuilder api)
    {
        api.MapPut("/account/profile", async (ProfileRequest body, HttpContext context, ProfileService profiles) =>
        {
            await profiles.Update(context.Actor(), body.DisplayName, body.TimeZone);
            return Results.NoContent();
        });

        api.MapPost("/account/password", async (
            ChangePasswordRequest body,
            HttpContext context,
            PasswordService passwords) =>
        {
            var user = await passwords.Change(context.Actor(), body.CurrentPassword, body.NewPassword);
            await context.SignIn(user); // a troca derruba as outras sessões, não esta

            return Results.NoContent();
        });

        api.MapPost("/account/email", async (ChangeEmailRequest body, HttpContext context, ProfileService profiles) =>
        {
            await profiles.RequestEmailChange(context.Actor(), body.NewEmail, body.Password);
            return Results.NoContent();
        });
    }
}
