using MainMemo.Api.Auth;
using MainMemo.Api.Endpoints;
using MainMemo.Api.Errors;
using MainMemo.Core.Data;

namespace MainMemo.Api.Hosting;

public static class Pipeline
{
    public static void UseApiPipeline(this WebApplication app)
    {
        app.UseForwardedHeaders();
        app.UseMiddleware<UrlTokenMiddleware>(); // TK-16: antes do roteamento
        app.UseSecurityHeaders();
        app.UsePanelFiles();
        app.UseRouting(); // TK-17
        app.UseMiddleware<ErrorMiddleware>();

        app.UseWhen(
            context => context.Request.Path.StartsWithSegments("/mcp"),
            mcp => mcp.UseMiddleware<McpAuthMiddleware>());
        app.UseWhen(
            context => context.Request.Path.StartsWithSegments("/api"),
            api => api.UseMiddleware<CsrfMiddleware>());

        app.UseAuthentication();
        app.UseAuthorization();

        app.MapHealthChecks();
        app.MapMcp("/mcp");
        app.MapPanelApi();
        app.MapPanelFallback();

        if (app.Environment.IsDevelopment()) app.MapOpenApi();
    }

    private static void MapHealthChecks(this WebApplication app)
    {
        app.MapGet("/health", () => Results.Ok(new { status = "ok" })); // OP-01: sem banco

        app.MapGet("/health/db", async (MemoDb db) =>
            await db.Database.CanConnectAsync() ? Results.Ok() : Results.StatusCode(503));
    }
}
