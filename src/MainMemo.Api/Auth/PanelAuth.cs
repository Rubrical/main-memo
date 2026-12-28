using System.Security.Claims;
using MainMemo.Core;
using MainMemo.Core.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace MainMemo.Api.Auth;

public interface IAccessKeys
{
    Task<IReadOnlyCollection<SecurityKey>> Get(bool refresh);
}

/// <summary>Chaves públicas do Access, em cache por uma hora.</summary>
public class CloudflareAccessKeys(IHttpClientFactory http, IConfiguration config, TimeProvider time) : IAccessKeys
{
    private (DateTimeOffset At, IReadOnlyCollection<SecurityKey> Keys) cache;

    public async Task<IReadOnlyCollection<SecurityKey>> Get(bool refresh)
    {
        var age = time.GetUtcNow() - cache.At;
        if (cache.Keys is not null && age < TimeSpan.FromHours(1) && (!refresh || age < TimeSpan.FromMinutes(1))) return cache.Keys;
        var json = await http.CreateClient().GetStringAsync($"https://{config["ACCESS_TEAM_DOMAIN"]}/cdn-cgi/access/certs");
        cache = (time.GetUtcNow(), [.. new JsonWebKeySet(json).GetSigningKeys()]);
        return cache.Keys;
    }
}

/// <summary>PN-02, PN-03, PN-05 e PN-08.</summary>
public class PanelAuthMiddleware(RequestDelegate next, IConfiguration config, IHostEnvironment environment, IAccessKeys keys, TimeProvider time)
{
    public async Task Invoke(HttpContext context, MemoDb db)
    {
        var request = context.Request;
        if (!HttpMethods.IsGet(request.Method) && !HttpMethods.IsHead(request.Method) && !SafeWrite(request)) throw DomainException.Forbidden("Requisição recusada (CSRF).");
        var email = await Email(request) ?? throw DomainException.Forbidden("Sessão do Access ausente ou inválida.");
        var lower = email.ToLowerInvariant();
        var userId = await db.Users.Where(u => u.Email.ToLower() == lower).Select(u => u.Id).FirstOrDefaultAsync();
        if (userId == 0) throw DomainException.Forbidden("E-mail sem usuário cadastrado.");
        context.Items[typeof(Actor)] = Actor.Panel(userId);
        await next(context);
    }

    private bool SafeWrite(HttpRequest request)
    {
        if (request.Headers.XRequestedWith != "XMLHttpRequest") return false;
        var panel = config["PANEL_HOST"] is { Length: > 0 } host ? host : request.Host.Host;
        var origin = request.Headers.Origin.ToString();
        if (origin.Length > 0 && !(Uri.TryCreate(origin, UriKind.Absolute, out var uri) && (uri.Host == panel || environment.IsDevelopment() && uri.IsLoopback))) return false;
        var hasBody = request.ContentLength > 0 || request.Headers.TransferEncoding.Count > 0;
        return !hasBody || request.HasJsonContentType();
    }

    private async Task<string?> Email(HttpRequest request)
    {
        var jwt = request.Headers["Cf-Access-Jwt-Assertion"].ToString();
        // PN-08: usuário fixo só em desenvolvimento.
        if (jwt.Length == 0) return environment.IsDevelopment() ? config["BOOTSTRAP_EMAIL"] : null;
        if (config["ACCESS_TEAM_DOMAIN"] is not { Length: > 0 } domain || config["ACCESS_AUD"] is not { Length: > 0 } audience) return null;
        foreach (var refresh in new[] { false, true }) // chave rotacionada: busca de novo
        {
            var result = await new JsonWebTokenHandler().ValidateTokenAsync(jwt, new TokenValidationParameters
            {
                ValidIssuer = $"https://{domain}", ValidAudience = audience, IssuerSigningKeys = await keys.Get(refresh), RequireExpirationTime = true,
                LifetimeValidator = (from, to, _, _) => (from is null || from <= time.GetUtcNow().UtcDateTime.AddMinutes(1)) && to > time.GetUtcNow().UtcDateTime.AddMinutes(-1),
            });
            if (result.IsValid) return result.ClaimsIdentity.FindFirst("email")?.Value ?? result.ClaimsIdentity.FindFirst(ClaimTypes.Email)?.Value;
        }
        return null;
    }
}
