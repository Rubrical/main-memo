using System.Security.Claims;
using MainMemo.Core.Data;
using MainMemo.Core.Users;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace MainMemo.Api.Auth;

/// <summary>A sessão do painel: um cookie HttpOnly, conferido no banco a cada requisição.</summary>
public static class SessionCookie
{
    public const string AdminPolicy = "system-admin";

    private const string AdminClaim = "admin";
    private const string StampClaim = "stamp";

    public static void AddSessionCookie(this IServiceCollection services)
    {
        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(Configure);

        services.AddAuthorizationBuilder()
            .AddPolicy(AdminPolicy, policy => policy.RequireClaim(AdminClaim, bool.TrueString));
    }

    public static Task SignIn(this HttpContext context, AppUser user)
    {
        var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(AdminClaim, user.IsAdmin.ToString()),
                new Claim(StampClaim, user.SecurityStamp!),
            ],
            CookieAuthenticationDefaults.AuthenticationScheme);

        return context.SignInAsync(new ClaimsPrincipal(identity), new AuthenticationProperties { IsPersistent = true });
    }

    public static long UserId(this ClaimsPrincipal principal) =>
        long.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private static void Configure(CookieAuthenticationOptions options)
    {
        options.Cookie.Name = "mainmemo";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.ExpireTimeSpan = TimeSpan.FromDays(14);
        options.SlidingExpiration = true;

        options.Events.OnValidatePrincipal = Validate;
        options.Events.OnRedirectToLogin = context => Respond(context, StatusCodes.Status401Unauthorized);
        options.Events.OnRedirectToAccessDenied = context => Respond(context, StatusCodes.Status403Forbidden);
    }

    private static async Task Validate(CookieValidatePrincipalContext context)
    {
        var principal = context.Principal!;
        var signIn = context.HttpContext.RequestServices.GetRequiredService<SignInService>();

        var valid = await signIn.IsSessionValid(
            principal.UserId(),
            principal.FindFirstValue(StampClaim) ?? "",
            principal.HasClaim(AdminClaim, bool.TrueString));

        if (!valid) context.RejectPrincipal();
    }

    private static Task Respond(RedirectContext<CookieAuthenticationOptions> context, int status)
    {
        context.Response.StatusCode = status;
        return Task.CompletedTask;
    }
}
