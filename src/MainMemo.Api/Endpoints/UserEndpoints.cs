using MainMemo.Api.Auth;
using MainMemo.Core.Users;

namespace MainMemo.Api.Endpoints;

public static class UserEndpoints
{
    public static void MapUserEndpoints(this RouteGroupBuilder api)
    {
        var users = api.MapGroup("/users").RequireAuthorization(SessionCookie.AdminPolicy);

        users.MapGet("/", (HttpContext context, UserAdminService admin) => admin.List(context.Actor()));

        users.MapPost("/", (InviteUserRequest body, HttpContext context, UserAdminService admin) =>
            admin.Invite(context.Actor(), body.Email, body.IsAdmin));

        users.MapPost("/{id:long}/resend", async (long id, HttpContext context, UserAdminService admin) =>
        {
            await admin.ResendInvitation(context.Actor(), id);
            return Results.NoContent();
        });

        users.MapPost("/{id:long}/disable", (long id, HttpContext context, UserAdminService admin) =>
            admin.Disable(context.Actor(), id));

        users.MapPost("/{id:long}/enable", (long id, HttpContext context, UserAdminService admin) =>
            admin.Enable(context.Actor(), id));

        users.MapPut("/{id:long}/admin", (long id, SetAdminRequest body, HttpContext context, UserAdminService admin) =>
            admin.SetAdmin(context.Actor(), id, body.IsAdmin));
    }
}
