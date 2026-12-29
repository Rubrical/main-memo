using System.Net;

namespace MainMemo.Tests;

public class PanelFilesTests(App app) : IClassFixture<App>
{
    [Theory(DisplayName = "As rotas do painel recebem o index.html, sempre revalidado")]
    [InlineData("/")]
    [InlineData("/entrar")]
    [InlineData("/workspaces/1/memorias/2")]
    public async Task PanelRoutes(string path)
    {
        using var http = app.CreateClient();

        var response = await http.GetAsync(path);

        Assert.Contains("painel", await response.Content.ReadAsStringAsync());
        Assert.Equal("no-cache", response.Headers.CacheControl!.ToString());
        Assert.Contains("default-src 'self'", response.Headers.GetValues("Content-Security-Policy").Single());
    }

    [Fact(DisplayName = "Os arquivos de assets podem ficar em cache")]
    public async Task Assets()
    {
        using var http = app.CreateClient();

        var response = await http.GetAsync("/assets/app.js");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(TimeSpan.FromDays(365), response.Headers.CacheControl!.MaxAge);
    }

    [Theory(DisplayName = "Fora do painel, caminho inexistente é 404 e não o index.html")]
    [InlineData("/assets/nao-existe.js")]
    [InlineData("/api/nao-existe")]
    [InlineData("/.well-known/oauth-authorization-server")]
    public async Task NotFound(string path)
    {
        using var http = app.CreateClient();

        Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync(path)).StatusCode);
    }
}
