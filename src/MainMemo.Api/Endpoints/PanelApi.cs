namespace MainMemo.Api.Endpoints;

/// <summary>API do painel (seção 9): camada fina sobre os mesmos serviços do MCP.</summary>
public static class PanelApi
{
    public static void MapPanelApi(this WebApplication app)
    {
        var api = app.MapGroup("/api");

        api.MapWorkspaceEndpoints();
        api.MapStructureEndpoints();
        api.MapMemoryEndpoints();
        api.MapTrashEndpoints();
        api.MapClientEndpoints();
        api.MapJobEndpoints();
    }
}
