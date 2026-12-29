namespace MainMemo.Api.Endpoints;

/// <summary>API do painel: camada fina sobre os mesmos serviços do MCP. Exige login, salvo em /auth.</summary>
public static class PanelApi
{
    public static void MapPanelApi(this WebApplication app)
    {
        var api = app.MapGroup("/api").RequireAuthorization();

        api.MapAuthEndpoints();
        api.MapAccountEndpoints();
        api.MapUserEndpoints();
        api.MapTeamEndpoints();

        api.MapWorkspaceEndpoints();
        api.MapStructureEndpoints();
        api.MapMemoryEndpoints();
        api.MapTrashEndpoints();
        api.MapClientEndpoints();
        api.MapJobEndpoints();
    }
}
