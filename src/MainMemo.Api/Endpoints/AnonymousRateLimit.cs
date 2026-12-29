using MainMemo.Core.RateLimiting;

namespace MainMemo.Api.Endpoints;

/// <summary>Freia tentativas em série nas rotas que não exigem login.</summary>
public class AnonymousRateLimit(RateLimiter limiter, IConfiguration config) : IEndpointFilter
{
    private readonly int requestsPerMinute = config.GetValue("AUTH_REQUESTS_PER_MINUTE", 10);

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var address = context.HttpContext.Connection.RemoteIpAddress;

        if (!limiter.Allow($"auth:{address}", requestsPerMinute))
        {
            return Results.StatusCode(StatusCodes.Status429TooManyRequests);
        }

        return await next(context);
    }
}
