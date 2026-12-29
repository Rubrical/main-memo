using MainMemo.Core.Clients;

namespace MainMemo.Api.Endpoints;

public static class ClientEndpoints
{
    public static void MapClientEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/clients", (HttpContext context, ClientService clients) => clients.List(context.Actor()));

        api.MapPost("/clients", (ClientRequest body, HttpContext context, ClientService clients) =>
            clients.Create(context.Actor().UserId, body.Name, body.Transport, body.Permissions));

        api.MapPost("/clients/{id:long}/rotate", (long id, HttpContext context, ClientService clients) =>
            clients.Rotate(context.Actor(), id));

        api.MapPost("/clients/{id:long}/revoke", (long id, HttpContext context, ClientService clients) =>
            clients.Revoke(context.Actor(), id));

        api.MapPost("/clients/{id:long}/unblock", (long id, HttpContext context, ClientService clients) =>
            clients.Unblock(context.Actor(), id));
    }
}
