using System.Net;
using System.Net.Http.Json;

namespace MainMemo.Tests;

public class TeamTests(App app) : IClassFixture<App>
{
    private async Task<(long Team, HttpClient Admin)> NewTeam(string name)
    {
        var admin = await app.SignedIn();
        var team = await (await admin.PostAsJsonAsync("/api/teams", new { name })).Id();

        return (team, admin);
    }

    private static Task<HttpResponseMessage> Invite(
        HttpClient admin,
        long team,
        string email,
        string role = "member"
    ) => admin.PostAsJsonAsync($"/api/teams/{team}/invitations", new { email, role });

    private async Task<HttpResponseMessage> Accept(HttpClient person, string email) =>
        await person.PostAsJsonAsync(
            "/api/team-invitations/accept",
            new { token = app.Mail.LinkSentTo(email)["token"] }
        );

    private async Task<(long Id, HttpClient Http)> Join(long team, HttpClient admin, string email)
    {
        var id = await app.NewUser(email);
        var http = await app.SignedIn(email);

        await (await Invite(admin, team, email)).Json();
        await (await Accept(http, email)).Json();

        return (id, http);
    }

    [Fact(DisplayName = "RN-33: convite vale uma vez, só para o e-mail convidado e por 7 dias")]
    public async Task Invitations()
    {
        var (team, admin) = await NewTeam("Convites");
        await app.NewUser("certa@example.com");
        await app.NewUser("errada@example.com");
        using var right = await app.SignedIn("certa@example.com");
        using var wrong = await app.SignedIn("errada@example.com");

        await (await Invite(admin, team, "certa@example.com")).Json();

        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await Accept(wrong, "certa@example.com")).StatusCode
        );
        await (await Accept(right, "certa@example.com")).Json();
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await Accept(right, "certa@example.com")).StatusCode
        );

        await (await Invite(admin, team, "errada@example.com")).Json();
        app.Time.Advance(TimeSpan.FromDays(8));
        using var later = await app.SignedIn("errada@example.com");
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await Accept(later, "errada@example.com")).StatusCode
        );
    }

    [Fact(
        DisplayName = "RN-34 e fase 5: membro lê e escreve; excluir e administrar é do autor ou admin"
    )]
    public async Task Roles()
    {
        var (team, admin) = await NewTeam("Papéis");
        var (_, member) = await Join(team, admin, "membro@example.com");
        var (_, _, subtopic) = await admin.Tree("Compartilhado", team);

        var fromAdmin = await admin.Memory(subtopic, "escrito pelo admin");
        var fromMember = await member.Memory(subtopic, "escrito pelo membro");
        await (await member.GetAsync($"/api/memories/{fromAdmin}")).Json();

        var others = await member.DeleteAsync($"/api/memories/{fromAdmin}?expectedVersion=1");
        Assert.Equal(HttpStatusCode.Forbidden, others.StatusCode);
        await (await member.DeleteAsync($"/api/memories/{fromMember}?expectedVersion=1")).Json();

        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await member.GetAsync($"/api/workspaces/{team}/trash")).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await Invite(member, team, "outra@example.com")).StatusCode
        );
    }

    [Fact(DisplayName = "Quem não é da equipe recebe not_found")]
    public async Task Outsiders()
    {
        var (team, admin) = await NewTeam("Fechada");
        var (_, _, subtopic) = await admin.Tree("Interno", team);
        var memory = await admin.Memory(subtopic, "assunto interno");
        await app.NewUser("fora@example.com");
        using var outsider = await app.SignedIn("fora@example.com");

        Assert.Equal(
            HttpStatusCode.NotFound,
            (await outsider.GetAsync($"/api/teams/{team}")).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await outsider.GetAsync($"/api/memories/{memory}")).StatusCode
        );
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await outsider.GetAsync($"/api/workspaces/{team}/index")).StatusCode
        );
    }

    [Fact(
        DisplayName = "RN-35 e RN-36: não fica sem admin; quem sai perde o acesso e o que gravou permanece"
    )]
    public async Task LeavingAndRemoval()
    {
        var (team, admin) = await NewTeam("Saídas");
        var ownerId = await app.Owner();
        var (memberId, member) = await Join(team, admin, "saindo@example.com");
        var (_, _, subtopic) = await member.Tree("Legado", team);
        var memory = await member.Memory(subtopic, "fica para a equipe");

        var alone = await admin.DeleteAsync($"/api/teams/{team}/members/{ownerId}");
        Assert.Equal(HttpStatusCode.BadRequest, alone.StatusCode);

        await (await member.DeleteAsync($"/api/teams/{team}/members/{memberId}")).Json();

        Assert.Equal(
            HttpStatusCode.NotFound,
            (await member.GetAsync($"/api/memories/{memory}")).StatusCode
        );
        await (await admin.GetAsync($"/api/memories/{memory}")).Json();
    }

    [Fact(
        DisplayName = "Fase 5: o agente de um membro enxerga a equipe pelo MCP, e perde o acesso ao sair"
    )]
    public async Task AgentAccess()
    {
        var (team, admin) = await NewTeam("Agentes");
        var (memberId, _) = await Join(team, admin, "agente@example.com");
        await using var mcp = await app.Connect((await app.NewToken(memberId)).Token);

        var ids = await mcp.Call(
            "subtopic_ensure",
            new
            {
                area = "Time",
                topic = "Decisões",
                subtopic = "Geral",
                workspace_id = team,
            }
        );
        var subtopic = ids.GetProperty("subtopic_id").GetInt64();
        var memory = await mcp.Write(subtopic, "decisão da equipe");

        await (await admin.DeleteAsync($"/api/teams/{team}/members/{memberId}")).Json();

        var read = await mcp.Try("memory_read", new { id = memory });
        Assert.Equal("not_found", read.Code);
    }
}
