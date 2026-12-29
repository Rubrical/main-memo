using System.Security.Claims;
using MainMemo.Core;
using MainMemo.Core.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace MainMemo.Api.Auth;

/// <summary>PN-02, PN-03, PN-05 e PN-08.</summary>
public class PanelAuthMiddleware(
    RequestDelegate next,
    IConfiguration config,
    IHostEnvironment environment,
    IAccessKeys keys,
    TimeProvider time)
{
    public async Task Invoke(HttpContext context, MemoDb db)
    {
        var request = context.Request;
        var isRead = HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method);

        if (!isRead && !IsSafeWrite(request)) throw DomainException.Forbidden("Requisição recusada (CSRF).");

        var email = await Email(request) ?? throw DomainException.Forbidden("Sessão do Access ausente ou inválida.");
        var address = email.ToLowerInvariant();
        var userId = await db.Users
            .Where(user => user.Email.ToLower() == address)
            .Select(user => user.Id)
            .FirstOrDefaultAsync();

        if (userId == 0) throw DomainException.Forbidden("E-mail sem usuário cadastrado.");

        context.Items[typeof(Actor)] = Actor.Panel(userId);
        await next(context);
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

        var panel = config["PANEL_HOST"] is { Length: > 0 } host ? host : request.Host.Host;
        return uri.Host == panel || (environment.IsDevelopment() && uri.IsLoopback);
    }

    private async Task<string?> Email(HttpRequest request)
    {
        var jwt = request.Headers["Cf-Access-Jwt-Assertion"].ToString();

        // PN-08: usuário fixo só em desenvolvimento.
        if (jwt.Length == 0) return environment.IsDevelopment() ? config["BOOTSTRAP_EMAIL"] : null;

        if (config["ACCESS_TEAM_DOMAIN"] is not { Length: > 0 } domain) return null;
        if (config["ACCESS_AUD"] is not { Length: > 0 } audience) return null;

        foreach (var refresh in new[] { false, true }) // chave rotacionada: busca de novo
        {
            var parameters = Validation(domain, audience, await keys.Get(refresh));
            var result = await new JsonWebTokenHandler().ValidateTokenAsync(jwt, parameters);

            if (result.IsValid)
            {
                return result.ClaimsIdentity.FindFirst("email")?.Value
                    ?? result.ClaimsIdentity.FindFirst(ClaimTypes.Email)?.Value;
            }
        }

        return null;
    }

    private TokenValidationParameters Validation(string domain, string audience, IEnumerable<SecurityKey> signingKeys)
    {
        var now = time.GetUtcNow().UtcDateTime;

        return new()
        {
            ValidIssuer = $"https://{domain}",
            ValidAudience = audience,
            IssuerSigningKeys = signingKeys,
            RequireExpirationTime = true,
            LifetimeValidator = (from, to, _, _) =>
                (from is null || from <= now.AddMinutes(1)) && to > now.AddMinutes(-1),
        };
    }
}
