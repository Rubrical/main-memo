using System.Net;
using System.Net.Http.Json;

namespace MainMemo.Tests;

public class UserAdminTests(App app) : IClassFixture<App>
{
    [Fact(DisplayName = "Só o administrador do sistema vê e convida usuários")]
    public async Task OnlyAdmins()
    {
        await app.NewUser("comum@example.com");
        using var common = await app.SignedIn("comum@example.com");
        using var admin = await app.SignedIn();

        Assert.Equal(HttpStatusCode.Forbidden, (await common.GetAsync("/api/users")).StatusCode);
        var attempt = await common.PostAsJsonAsync(
            "/api/users",
            new { email = "x@example.com", isAdmin = false }
        );
        Assert.Equal(HttpStatusCode.Forbidden, attempt.StatusCode);

        var invited = await (
            await admin.PostAsJsonAsync(
                "/api/users",
                new { email = "convidada@example.com", isAdmin = false }
            )
        ).Json();
        Assert.True(invited.GetProperty("pending").GetBoolean());

        var repeated = await admin.PostAsJsonAsync(
            "/api/users",
            new { email = "Convidada@example.com", isAdmin = false }
        );
        Assert.Equal(HttpStatusCode.Conflict, repeated.StatusCode);
    }

    [Fact(DisplayName = "O administrador não enxerga as memórias de outra pessoa")]
    public async Task AdminHasNoAccessToOthersMemories()
    {
        await app.NewUser("privada@example.com");
        using var owner = await app.SignedIn("privada@example.com");
        using var admin = await app.SignedIn();
        var (_, _, subtopic) = await owner.Tree("Particular");
        var memory = await owner.Memory(subtopic, "segredo de ninguém");

        Assert.Equal(
            HttpStatusCode.NotFound,
            (await admin.GetAsync($"/api/memories/{memory}")).StatusCode
        );
    }

    [Fact(DisplayName = "Desativar derruba a sessão e os tokens; reativar os devolve")]
    public async Task DisableAndEnable()
    {
        var userId = await app.NewUser("desligada@example.com");
        var token = (await app.NewToken(userId)).Token;
        using var session = await app.SignedIn("desligada@example.com");
        using var admin = await app.SignedIn();

        await (await admin.PostAsync($"/api/users/{userId}/disable", null)).Json();

        Assert.Equal(HttpStatusCode.Unauthorized, (await session.GetAsync("/api/me")).StatusCode);
        await Assert.ThrowsAnyAsync<Exception>(() => app.Connect(token));
        using var visitor = app.Visitor();
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await visitor.Login("desligada@example.com")).StatusCode
        );

        await (await admin.PostAsync($"/api/users/{userId}/enable", null)).Json();
        await using var mcp = await app.Connect(token);
        await mcp.Call("workspace_list");
    }

    [Fact(DisplayName = "Não dá para se desativar nem deixar o sistema sem administrador")]
    public async Task KeepsOneAdmin()
    {
        var ownerId = await app.Owner();
        using var admin = await app.SignedIn();

        var self = await admin.PostAsync($"/api/users/{ownerId}/disable", null);
        Assert.Equal(HttpStatusCode.BadRequest, self.StatusCode);

        var demote = await admin.PutAsJsonAsync(
            $"/api/users/{ownerId}/admin",
            new { isAdmin = false }
        );
        Assert.Equal(HttpStatusCode.BadRequest, demote.StatusCode);
    }
}
