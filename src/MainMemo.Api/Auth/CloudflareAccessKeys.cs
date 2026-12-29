using Microsoft.IdentityModel.Tokens;

namespace MainMemo.Api.Auth;

/// <summary>Chaves públicas do Access, em cache por uma hora.</summary>
public class CloudflareAccessKeys(IHttpClientFactory http, IConfiguration config, TimeProvider time) : IAccessKeys
{
    private (DateTimeOffset At, IReadOnlyCollection<SecurityKey> Keys) cache;

    public async Task<IReadOnlyCollection<SecurityKey>> Get(bool refresh)
    {
        var age = time.GetUtcNow() - cache.At;
        var fresh = age < TimeSpan.FromHours(1) && (!refresh || age < TimeSpan.FromMinutes(1));
        if (cache.Keys is not null && fresh) return cache.Keys;

        var url = $"https://{config["ACCESS_TEAM_DOMAIN"]}/cdn-cgi/access/certs";
        var json = await http.CreateClient().GetStringAsync(url);

        cache = (time.GetUtcNow(), [.. new JsonWebKeySet(json).GetSigningKeys()]);
        return cache.Keys;
    }
}
