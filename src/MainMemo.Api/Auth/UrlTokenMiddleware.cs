namespace MainMemo.Api.Auth;

/// <summary>TK-16: tira o token do caminho antes de qualquer roteamento ou log.</summary>
public class UrlTokenMiddleware(RequestDelegate next)
{
    public const string Item = "url-token";

    public Task Invoke(HttpContext context)
    {
        if (context.Request.Path.StartsWithSegments("/mcp", out var rest) && rest.Value is { Length: > 1 } value)
        {
            context.Items[Item] = value.Trim('/');
            context.Request.Path = "/mcp";
        }

        return next(context);
    }
}
