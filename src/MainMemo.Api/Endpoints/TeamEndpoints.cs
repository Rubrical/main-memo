using MainMemo.Core.Teams;

namespace MainMemo.Api.Endpoints;

public static class TeamEndpoints
{
    public static void MapTeamEndpoints(this RouteGroupBuilder api)
    {
        api.MapMembershipEndpoints();
        api.MapTeamInvitationEndpoints();
    }

    private static void MapMembershipEndpoints(this RouteGroupBuilder api)
    {
        api.MapPost("/teams", async (CreateTeamRequest body, HttpContext context, TeamService teams) =>
            new { id = await teams.Create(context.Actor(), body.Name) });

        api.MapGet("/teams/{id:long}", (long id, HttpContext context, TeamService teams) =>
            teams.Details(context.Actor(), id));

        api.MapPut("/teams/{id:long}/members/{userId:long}", async (
            long id,
            long userId,
            ChangeRoleRequest body,
            HttpContext context,
            TeamService teams) =>
        {
            await teams.ChangeRole(context.Actor(), id, userId, body.Role);
            return Results.NoContent();
        });

        api.MapDelete("/teams/{id:long}/members/{userId:long}", async (
            long id,
            long userId,
            HttpContext context,
            TeamService teams) =>
        {
            await teams.Remove(context.Actor(), id, userId);
            return Results.NoContent();
        });
    }

    private static void MapTeamInvitationEndpoints(this RouteGroupBuilder api)
    {
        api.MapPost("/teams/{id:long}/invitations", async (
            long id,
            InviteMemberRequest body,
            HttpContext context,
            TeamInvitationService invitations) =>
        {
            await invitations.Invite(context.Actor(), id, body.Email, body.Role);
            return Results.NoContent();
        });

        api.MapDelete("/teams/{id:long}/invitations/{invitationId:long}", async (
            long id,
            long invitationId,
            HttpContext context,
            TeamInvitationService invitations) =>
        {
            await invitations.Revoke(context.Actor(), id, invitationId);
            return Results.NoContent();
        });

        api.MapPost("/team-invitations/accept", async (
            AcceptTeamInvitationRequest body,
            HttpContext context,
            TeamInvitationService invitations) =>
            new { workspaceId = await invitations.Accept(context.Actor(), body.Token) });
    }
}
