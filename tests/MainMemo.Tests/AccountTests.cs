using System.Net;
using System.Net.Http.Json;
using MainMemo.Core.Users;

namespace MainMemo.Tests;

public class AccountTests(App app) : IClassFixture<App>
{
    private const string NewPassword = "outra-senha-456";

    [Fact(
        DisplayName = "Convite: define a senha, confirma o e-mail, já entra e não pode ser reusado"
    )]
    public async Task Invitation()
    {
        await app.Scoped<InvitationService>(s => s.Invite("nova@example.com"));
        var link = app.Mail.LinkSentTo("nova@example.com");
        var accept = new
        {
            userId = long.Parse(link["usuario"]),
            token = link["token"],
            displayName = "Nova",
            password = App.Password,
        };

        using var http = app.Visitor();
        Assert.Equal(HttpStatusCode.BadRequest, (await http.Login("nova@example.com")).StatusCode);

        var weak = await http.PostAsJsonAsync(
            "/api/auth/accept-invitation",
            accept with
            {
                password = "curta",
            }
        );
        Assert.Equal(HttpStatusCode.BadRequest, weak.StatusCode);
        Assert.Contains("10 caracteres", await weak.Content.ReadAsStringAsync());

        await (await http.PostAsJsonAsync("/api/auth/accept-invitation", accept)).Json();
        var me = await (await http.GetAsync("/api/me")).Json();
        Assert.Equal("Nova", me.GetProperty("displayName").GetString());
        Assert.False(me.GetProperty("isAdmin").GetBoolean());

        var reused = await http.PostAsJsonAsync("/api/auth/accept-invitation", accept);
        Assert.Equal(HttpStatusCode.BadRequest, reused.StatusCode);
    }

    [Fact(
        DisplayName = "Login: mesma resposta para e-mail ou senha errados; bloqueia após 5 tentativas"
    )]
    public async Task Lockout()
    {
        await app.NewUser("trava@example.com");
        using var http = app.Visitor();

        var unknown = await (await http.Login("ninguem@example.com")).Content.ReadAsStringAsync();
        var wrong = await (
            await http.Login("trava@example.com", "errada-errada")
        ).Content.ReadAsStringAsync();
        Assert.Equal(unknown, wrong);

        for (var attempt = 0; attempt < 4; attempt++)
        {
            await http.Login("trava@example.com", "errada-errada");
        }

        var locked = await http.Login("trava@example.com");
        Assert.Equal(HttpStatusCode.BadRequest, locked.StatusCode);
        Assert.Contains("15 minutos", await locked.Content.ReadAsStringAsync());
    }

    [Fact(
        DisplayName = "Esqueci a senha: não revela quem existe; o link vale uma vez e derruba as sessões"
    )]
    public async Task PasswordReset()
    {
        await app.NewUser("esqueci@example.com");
        using var session = await app.SignedIn("esqueci@example.com");
        using var http = app.Visitor();
        var before = app.Mail.Sent.Count;

        var unknown = await http.PostAsJsonAsync(
            "/api/auth/forgot-password",
            new { email = "ninguem@example.com" }
        );
        Assert.Equal(HttpStatusCode.NoContent, unknown.StatusCode);
        Assert.Equal(before, app.Mail.Sent.Count);

        await http.PostAsJsonAsync(
            "/api/auth/forgot-password",
            new { email = "esqueci@example.com" }
        );
        var link = app.Mail.LinkSentTo("esqueci@example.com");
        var reset = new
        {
            userId = long.Parse(link["usuario"]),
            token = link["token"],
            password = NewPassword,
        };

        await (await http.PostAsJsonAsync("/api/auth/reset-password", reset)).Json();

        Assert.Equal(HttpStatusCode.Unauthorized, (await session.GetAsync("/api/me")).StatusCode);
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await http.Login("esqueci@example.com")).StatusCode
        );
        await (await http.Login("esqueci@example.com", NewPassword)).Json();

        var reused = await http.PostAsJsonAsync("/api/auth/reset-password", reset);
        Assert.Equal(HttpStatusCode.BadRequest, reused.StatusCode);
    }

    [Fact(DisplayName = "Trocar a senha mantém esta sessão e derruba as outras; sair encerra")]
    public async Task ChangePasswordAndLogout()
    {
        await app.NewUser("troca@example.com");
        using var current = await app.SignedIn("troca@example.com");
        using var other = await app.SignedIn("troca@example.com");

        var wrong = await current.PostAsJsonAsync(
            "/api/account/password",
            new { currentPassword = "errada-errada", newPassword = NewPassword }
        );
        Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);

        await (
            await current.PostAsJsonAsync(
                "/api/account/password",
                new { currentPassword = App.Password, newPassword = NewPassword }
            )
        ).Json();

        Assert.Equal(HttpStatusCode.OK, (await current.GetAsync("/api/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await other.GetAsync("/api/me")).StatusCode);

        await (await current.PostAsync("/api/auth/logout", null)).Json();
        Assert.Equal(HttpStatusCode.Unauthorized, (await current.GetAsync("/api/me")).StatusCode);
    }

    [Fact(
        DisplayName = "Troca de e-mail: só vale depois de confirmada pelo link; o antigo é avisado"
    )]
    public async Task ChangeEmail()
    {
        await app.NewUser("antigo@example.com");
        using var session = await app.SignedIn("antigo@example.com");

        await (
            await session.PostAsJsonAsync(
                "/api/account/email",
                new { newEmail = "novo@example.com", password = App.Password }
            )
        ).Json();

        Assert.Contains(app.Mail.Sent, m =>
            m.To == "antigo@example.com" && m.Body.Contains("novo@example.com")
        );
        using var http = app.Visitor();
        Assert.Equal(HttpStatusCode.BadRequest, (await http.Login("novo@example.com")).StatusCode);

        var link = app.Mail.LinkSentTo("novo@example.com");
        await (
            await http.PostAsJsonAsync(
                "/api/auth/confirm-email",
                new
                {
                    userId = long.Parse(link["usuario"]),
                    email = link["email"],
                    token = link["token"],
                }
            )
        ).Json();

        await (await http.Login("novo@example.com")).Json();
    }

    [Fact(DisplayName = "As rotas sem login têm limite de tentativas por endereço")]
    public async Task AnonymousRateLimit()
    {
        await using var limited = new App { AuthRequestsPerMinute = 3 };
        await limited.InitializeAsync();
        using var http = limited.Visitor();

        for (var attempt = 0; attempt < 3; attempt++)
        {
            await http.Login("ninguem@example.com");
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, (await http.Login(App.Email)).StatusCode);
    }
}
