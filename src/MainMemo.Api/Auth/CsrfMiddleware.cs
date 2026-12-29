using MainMemo.Core;

namespace MainMemo.Api.Auth;

/// <summary>PN-05: escrita só com o cabeçalho do painel, da própria origem e em JSON.</summary>
public class CsrfMiddleware(RequestDelegate next, IConfiguration config, IHostEnvironment environment)
{
    public Task Invoke(HttpContext context)
    {
        var method = context.Request.Method;
        var isRead = HttpMethods.IsGet(method) || HttpMethods.IsHead(method);

        if (!isRead && !IsSafeWrite(context.Request)) throw DomainException.Forbidden("Requisição recusada (CSRF).");

        return next(context);
    }

    private bool IsSafeWrite(HttpRequest request)
    {
        if (request.Headers.XRequestedWith != "XMLHttpRequest") return false;
        if (!IsOwnOrigin(request)) return false;

        var hasBody = request.ContentLength > 0 || request.Headers.TransferEncoding.Count > 0;
        return !hasBody || request.HasJsonContentType();
    }

    private bool IsOwnOrigin(HttpRequest request)
    {
        var origin = request.Headers.Origin.ToString();
        if (origin.Length == 0) return true;
        if (!Uri.TryCreate(origin, UriKind.Absolute, out var uri)) return false;
        if (environment.IsDevelopment() && uri.IsLoopback) return true;

        var publicHost = Uri.TryCreate(config["PUBLIC_URL"], UriKind.Absolute, out var url) ? url.Host : request.Host.Host;
        return uri.Host == publicHost;
    }
}
