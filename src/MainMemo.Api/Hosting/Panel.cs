namespace MainMemo.Api.Hosting;

/// <summary>O Kestrel entrega o painel: os arquivos do build ficam em wwwroot.</summary>
public static class Panel
{
    private const string ContentSecurityPolicy =
        "default-src 'self'; frame-ancestors 'none'; base-uri 'none'; form-action 'self'";

    /// <summary>Caminhos que nunca viram index.html: quem erra neles precisa receber 404.</summary>
    private static readonly string[] NotPanelPaths = ["/api", "/mcp", "/assets", "/.well-known"];

    public static void UseSecurityHeaders(this WebApplication app) =>
        app.Use((context, next) =>
        {
            var headers = context.Response.Headers;
            headers["Referrer-Policy"] = "no-referrer";
            headers.XContentTypeOptions = "nosniff";
            headers.ContentSecurityPolicy = ContentSecurityPolicy;

            if (context.Request.IsHttps)
            {
                headers.StrictTransportSecurity = "max-age=31536000";
            }

            return next(context);
        });

    public static void UsePanelFiles(this WebApplication app) =>
        app.UseStaticFiles(new StaticFileOptions { OnPrepareResponse = file => Cache(file.Context) });

    /// <summary>As rotas do painel são resolvidas no navegador, então todas recebem o index.html.</summary>
    public static void MapPanelFallback(this WebApplication app) =>
        app.MapFallback(async context =>
        {
            var index = app.Environment.WebRootFileProvider.GetFileInfo("index.html");

            if (!index.Exists || !IsPanelRoute(context.Request))
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                return;
            }

            Cache(context);
            context.Response.ContentType = "text/html; charset=utf-8";
            await context.Response.SendFileAsync(index);
        });

    private static bool IsPanelRoute(HttpRequest request) =>
        HttpMethods.IsGet(request.Method)
        && !NotPanelPaths.Any(path => request.Path.StartsWithSegments(path));

    /// <summary>Em assets o nome muda a cada build; o resto é sempre revalidado.</summary>
    private static void Cache(HttpContext context) =>
        context.Response.Headers.CacheControl = context.Request.Path.StartsWithSegments("/assets")
            ? "public, max-age=31536000, immutable"
            : "no-cache";
}
