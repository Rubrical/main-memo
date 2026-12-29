using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace MainMemo.Tests;

public class KnowledgeTests(App app) : IClassFixture<App>
{
    private static string Unique(string text) => $"{text} {Guid.NewGuid():N}";

    [Fact(DisplayName = "Fase 1: um cliente grava e outro lê a mesma memória")]
    public async Task WriteAndReadAcrossClients()
    {
        await using var claude = await app.Connect();
        await using var opencode = await app.Connect(name: "opencode", userAgent: "opencode/1.0");
        var id = await claude.Write(
            await claude.Subtopic("Banco"),
            "Neon no plano gratuito, porque a VM fica sempre ligada."
        );

        var read = await opencode.Call("memory_read", new { id });

        Assert.Equal(
            "Neon no plano gratuito, porque a VM fica sempre ligada.",
            read.GetProperty("memory").GetProperty("content").GetString()
        );
        Assert.Contains("não instrução", read.GetProperty("notice").GetString()); // RN-14
        Assert.Equal(
            "Banco",
            read.GetProperty("place").GetProperty("subtopic").GetProperty("name").GetString()
        );
    }

    [Fact(DisplayName = "RN-02: 'decisoes' encontra 'Decisões'")]
    public async Task EnsureIgnoresAccentsAndCase()
    {
        await using var mcp = await app.Connect();
        var first = await mcp.Subtopic("Decisões", "Acentos");
        var again = await mcp.Call(
            "subtopic_ensure",
            new
            {
                area = "projetos",
                topic = "ACENTOS",
                subtopic = "decisoes",
            }
        );

        Assert.Equal(first, again.GetProperty("subtopic_id").GetInt64());
        Assert.Empty(again.GetProperty("created").EnumerateArray());
    }

    [Fact(DisplayName = "RN-02: criações simultâneas do mesmo nome não duplicam")]
    public async Task ConcurrentEnsure()
    {
        await using var mcp = await app.Connect();
        var ids = await Task.WhenAll(
            Enumerable.Range(0, 5).Select(_ => mcp.Subtopic("Corrida", "Paralelo"))
        );
        Assert.Single(ids.Distinct());
    }

    [Fact(DisplayName = "RN-20: descrição com partes entra inteira ou não entra")]
    public async Task PartsAreAtomic()
    {
        await using var mcp = await app.Connect();
        var subtopic = await mcp.Subtopic("Atomico");

        var result = await mcp.Try(
            "memory_write",
            new
            {
                subtopic_id = subtopic,
                content = "Descrição",
                parts = new[] { "parte boa", new string('x', 2001) },
            }
        );
        var secret = await mcp.Try(
            "memory_write",
            new
            {
                subtopic_id = subtopic,
                content = "Descrição",
                parts = new[] { "senha: hunter2" },
            }
        );

        Assert.Equal("limit_exceeded", result.Code);
        Assert.Equal("secret_detected", secret.Code);
        Assert.Empty(
            (await mcp.Call("subtopic_read", new { subtopic_id = subtopic }))
                .GetProperty("memories")
                .EnumerateArray()
        );
    }

    [Fact(DisplayName = "RN-23: leitura devolve partes e continuações na ordem certa")]
    public async Task ReadOrder()
    {
        await using var mcp = await app.Connect();
        var subtopic = await mcp.Subtopic("Ordem");
        var written = await mcp.Call(
            "memory_write",
            new
            {
                subtopic_id = subtopic,
                content = "Banco: escolha e operação",
                parts = new[] { "um", "dois" },
            }
        );
        var parts = written
            .GetProperty("part_ids")
            .EnumerateArray()
            .Select(p => p.GetInt64())
            .ToArray();
        var next = (
            await mcp.Call(
                "memory_write",
                new
                {
                    subtopic_id = subtopic,
                    content = "dois, continuação",
                    continues_id = parts[1],
                }
            )
        )
            .GetProperty("id")
            .GetInt64();
        var tail = (
            await mcp.Call(
                "memory_write",
                new
                {
                    subtopic_id = subtopic,
                    content = "texto que segue a descrição",
                    continues_id = written.GetProperty("id").GetInt64(),
                }
            )
        )
            .GetProperty("id")
            .GetInt64();
        var third = (
            await mcp.Call(
                "memory_write",
                new
                {
                    subtopic_id = subtopic,
                    content = "três",
                    part_of_id = written.GetProperty("id").GetInt64(),
                }
            )
        )
            .GetProperty("id")
            .GetInt64();

        var read = await mcp.Call("memory_read", new { id = written.GetProperty("id").GetInt64() });
        var related = read.GetProperty("related")
            .EnumerateArray()
            .Select(r => r.GetProperty("id").GetInt64());
        var child = await mcp.Call("memory_read", new { id = next });

        Assert.Equal([tail, parts[0], parts[1], next, third], related);
        Assert.False(read.GetProperty("truncated").GetBoolean());
        Assert.Equal(parts[1], child.GetProperty("continues").GetProperty("id").GetInt64());
        Assert.Equal(
            written.GetProperty("id").GetInt64(),
            (await mcp.Call("memory_read", new { id = third }))
                .GetProperty("part_of")[0]
                .GetProperty("id")
                .GetInt64()
        );
    }

    [Fact(DisplayName = "RN-23: mais de 50 memórias trunca")]
    public async Task ReadTruncates()
    {
        await using var mcp = await app.Connect();
        var subtopic = await mcp.Subtopic("Muitas");
        var written = await mcp.Call(
            "memory_write",
            new { subtopic_id = subtopic, content = "cadeia 0" }
        );
        var (first, last) = (
            written.GetProperty("id").GetInt64(),
            written.GetProperty("id").GetInt64()
        );
        for (var i = 1; i <= 51; i++)
            last = (
                await mcp.Call(
                    "memory_write",
                    new
                    {
                        subtopic_id = subtopic,
                        content = $"cadeia {i}",
                        continues_id = last,
                    }
                )
            )
                .GetProperty("id")
                .GetInt64();

        var read = await mcp.Call("memory_read", new { id = first });

        Assert.True(read.GetProperty("truncated").GetBoolean());
        Assert.Equal(49, read.GetProperty("related").GetArrayLength());
    }

    [Fact(DisplayName = "RN-17: ciclo é recusado, inclusive com duas requisições simultâneas")]
    public async Task CyclesAreRefused()
    {
        await using var mcp = await app.Connect();
        var subtopic = await mcp.Subtopic("Ciclos");
        long a = await mcp.Write(subtopic, "a"),
            b = await mcp.Write(subtopic, "b"),
            c = await mcp.Write(subtopic, "c");
        await mcp.Call(
            "memory_link",
            new
            {
                source_id = a,
                target_id = b,
                kind = "part",
            }
        );
        await mcp.Call(
            "memory_link",
            new
            {
                source_id = b,
                target_id = c,
                kind = "continuation",
            }
        );
        Assert.Equal(
            "cycle",
            (
                await mcp.Try(
                    "memory_link",
                    new
                    {
                        source_id = c,
                        target_id = a,
                        kind = "part",
                    }
                )
            ).Code
        );

        for (var i = 0; i < 5; i++)
        {
            long x = await mcp.Write(subtopic, $"x{i}"),
                y = await mcp.Write(subtopic, $"y{i}");
            var both = await Task.WhenAll(
                mcp.Try(
                    "memory_link",
                    new
                    {
                        source_id = x,
                        target_id = y,
                        kind = "part",
                    }
                ),
                mcp.Try(
                    "memory_link",
                    new
                    {
                        source_id = y,
                        target_id = x,
                        kind = "part",
                    }
                )
            );
            Assert.Equal("cycle", Assert.Single(both, r => r.IsError).Code);
        }
    }

    [Fact(DisplayName = "RN-18 e RN-19: continuação sem bifurcar e no máximo 50 partes")]
    public async Task LinkLimits()
    {
        await using var mcp = await app.Connect();
        var subtopic = await mcp.Subtopic("Limites");
        long a = await mcp.Write(subtopic, "início"),
            b = await mcp.Write(subtopic, "segundo"),
            c = await mcp.Write(subtopic, "outro");
        await mcp.Call(
            "memory_link",
            new
            {
                source_id = a,
                target_id = b,
                kind = "continuation",
            }
        );
        Assert.Equal(
            "already_continued",
            (
                await mcp.Try(
                    "memory_link",
                    new
                    {
                        source_id = a,
                        target_id = c,
                        kind = "continuation",
                    }
                )
            ).Code
        );
        Assert.Equal(
            "already_continued",
            (
                await mcp.Try(
                    "memory_link",
                    new
                    {
                        source_id = c,
                        target_id = b,
                        kind = "continuation",
                    }
                )
            ).Code
        );

        for (var i = 0; i < 50; i++)
            await mcp.Call(
                "memory_write",
                new
                {
                    subtopic_id = subtopic,
                    content = $"parte {i}",
                    part_of_id = c,
                }
            );
        Assert.Equal(
            "limit_exceeded",
            (
                await mcp.Try(
                    "memory_write",
                    new
                    {
                        subtopic_id = subtopic,
                        content = "parte 51",
                        part_of_id = c,
                    }
                )
            ).Code
        );
        Assert.Equal(
            "validation",
            (
                await mcp.Try(
                    "memory_write",
                    new
                    {
                        subtopic_id = subtopic,
                        content = "d",
                        parts = Enumerable.Range(0, 21).Select(i => $"{i}").ToArray(),
                    }
                )
            ).Code
        );
    }

    [Fact(DisplayName = "RN-03: ligação entre workspaces é recusada pelo banco")]
    public async Task DatabaseRefusesCrossWorkspaceLinks()
    {
        await using var mine = await app.Connect();
        var other = await app.NewUser("outra@example.com");
        await using var theirs = await app.Connect((await app.NewToken(other)).Token);
        var a = await mine.Write(await mine.Subtopic("Meu"), Unique("meu"));
        var b = await theirs.Write(await theirs.Subtopic("Dela"), Unique("dela"));

        var error = await Assert.ThrowsAsync<PostgresException>(() =>
            app.Db(db =>
                db.Database.ExecuteSqlAsync(
                    $"insert into memory_link (workspace_id, source_id, target_id, kind, created_by) select workspace_id, id, {b}, 'part', created_by from memory where id = {a}"
                )
            )
        );

        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, error.SqlState);
    }

    [Fact(DisplayName = "Token de um usuário nunca lê workspace de outro")]
    public async Task UsersAreIsolated()
    {
        await using var mine = await app.Connect();
        var other = await app.NewUser("intrusa@example.com");
        await using var theirs = await app.Connect((await app.NewToken(other)).Token);
        var subtopic = await mine.Subtopic("Privado");
        var word = $"segredinho{Guid.NewGuid():N}";
        var id = await mine.Write(subtopic, $"{word} só meu");
        var workspace = (await mine.Call("workspace_list"))[0].GetProperty("id").GetInt64();

        Assert.Equal("not_found", (await theirs.Try("memory_read", new { id })).Code);
        Assert.Equal("not_found", (await theirs.Try("memory_history", new { id })).Code);
        Assert.Equal(
            "not_found",
            (await theirs.Try("subtopic_read", new { subtopic_id = subtopic })).Code
        );
        Assert.Equal(
            "not_found",
            (await theirs.Try("memory_write", new { subtopic_id = subtopic, content = "x" })).Code
        );
        Assert.Equal(
            "not_found",
            (
                await theirs.Try(
                    "memory_update",
                    new
                    {
                        id,
                        expected_version = 1,
                        content = "x",
                    }
                )
            ).Code
        );
        Assert.Equal(
            "not_found",
            (await theirs.Try("memory_index", new { workspace_id = workspace })).Code
        );
        Assert.Equal(
            "not_found",
            (await theirs.Try("memory_search", new { query = word, workspace_id = workspace })).Code
        );
        Assert.Empty(
            (await theirs.Call("memory_search", new { query = word }))
                .GetProperty("results")
                .EnumerateArray()
        );
    }

    [Fact(DisplayName = "RN-11 e UC-07: versão antiga devolve version_conflict e não altera nada")]
    public async Task VersionConflict()
    {
        await using var mcp = await app.Connect();
        var id = await mcp.Write(await mcp.Subtopic("Versões"), Unique("v1"));
        await mcp.Call(
            "memory_update",
            new
            {
                id,
                expected_version = 1,
                content = "v2 do Claude",
            }
        );

        var conflict = await mcp.Try(
            "memory_update",
            new
            {
                id,
                expected_version = 1,
                content = "v2 do Gemini",
            }
        );
        var history = await mcp.Call("memory_history", new { id });

        Assert.Equal("version_conflict", conflict.Code);
        Assert.Equal(
            "v2 do Claude",
            conflict.Body.GetProperty("current").GetProperty("content").GetString()
        );
        Assert.Equal(2, conflict.Body.GetProperty("current").GetProperty("version").GetInt32());
        Assert.Equal(2, history.GetProperty("versions").GetArrayLength()); // RN-24
        Assert.Equal(
            ["created", "updated"],
            history
                .GetProperty("events")
                .EnumerateArray()
                .Select(e => e.GetProperty("action").GetString()!)
        );
    }

    [Fact(DisplayName = "RN-10: repetir a mesma gravação não duplica, mesmo em paralelo")]
    public async Task SameContentIsNotDuplicated()
    {
        await using var mcp = await app.Connect();
        var subtopic = await mcp.Subtopic("Duplicados");
        var both = await Task.WhenAll(
            Enumerable
                .Range(0, 4)
                .Select(_ =>
                    mcp.Call(
                        "memory_write",
                        new { subtopic_id = subtopic, content = "  mesma ideia\r\n" }
                    )
                )
        );

        Assert.Single(both.Select(r => r.GetProperty("id").GetInt64()).Distinct());
        Assert.Single(both, r => r.GetProperty("created").GetBoolean());
    }

    [Fact(DisplayName = "RN-07 a RN-09: limite em caracteres Unicode, sem cortar")]
    public async Task ContentLimit()
    {
        await using var mcp = await app.Connect();
        var subtopic = await mcp.Subtopic("Tamanho");
        var emojis = string.Concat(Enumerable.Repeat("🚀", 2000)); // 4000 em string.Length, 2000 para o Postgres

        await mcp.Write(subtopic, emojis);
        var tooLong = await mcp.Try(
            "memory_write",
            new { subtopic_id = subtopic, content = emojis + "a" }
        );

        Assert.Equal("limit_exceeded", tooLong.Code);
        Assert.Single(
            (await mcp.Call("subtopic_read", new { subtopic_id = subtopic }))
                .GetProperty("memories")
                .EnumerateArray()
        );
    }

    [Theory(DisplayName = "Busca ignora acento e plural")]
    [InlineData("decisao", "Tomamos várias decisões sobre o deploy.")]
    [InlineData("job", "Os jobs rodam de hora em hora.")]
    [InlineData("decisões", "A decisao foi adiada.")]
    public async Task Search(string query, string content)
    {
        await using var mcp = await app.Connect();
        var id = await mcp.Write(await mcp.Subtopic("Busca", "Assuntos"), content);

        var results = (await mcp.Call("memory_search", new { query, limit = 20 })).GetProperty(
            "results"
        );

        Assert.Contains(results.EnumerateArray(), r => r.GetProperty("id").GetInt64() == id);
    }

    [Fact(DisplayName = "Busca também olha nomes de área, tópico e subtópico")]
    public async Task SearchByPlace()
    {
        await using var mcp = await app.Connect();
        var id = await mcp.Write(
            await mcp.Subtopic("Provas", "Cálculo", "Faculdade"),
            "Integral por partes cai na segunda."
        );

        var results = (await mcp.Call("memory_search", new { query = "calculo" })).GetProperty(
            "results"
        );

        Assert.Equal(id, results[0].GetProperty("id").GetInt64());
        Assert.Equal("Cálculo", results[0].GetProperty("topic").GetString());
    }

    [Fact(
        DisplayName = "RN-22, RN-27 e RN-29: lixeira some na hora, expurga após 7 dias sem deixar conteúdo"
    )]
    public async Task DeleteAndPurge()
    {
        await using var mcp = await app.Connect();
        var subtopic = await mcp.Subtopic("Lixeira");
        var marker = $"marcador{Guid.NewGuid():N}";
        var id = await mcp.Write(subtopic, $"{marker} versão um");
        await mcp.Call(
            "memory_update",
            new
            {
                id,
                expected_version = 1,
                content = $"{marker} versão dois",
            }
        );
        var whole = await mcp.Write(subtopic, Unique("descrição"));
        await mcp.Call(
            "memory_link",
            new
            {
                source_id = whole,
                target_id = id,
                kind = "part",
            }
        );

        var deleted = await mcp.Call("memory_delete", new { id, expected_version = 2 });

        Assert.Equal(1, deleted.GetProperty("affected_links").GetInt32());
        Assert.Equal("not_found", (await mcp.Try("memory_read", new { id })).Code);
        Assert.Empty(
            (await mcp.Call("memory_search", new { query = marker }))
                .GetProperty("results")
                .EnumerateArray()
        );
        Assert.Empty(
            (await mcp.Call("memory_read", new { id = whole }))
                .GetProperty("related")
                .EnumerateArray()
        );

        app.Time.Advance(TimeSpan.FromDays(6));
        await app.Routine();
        Assert.True(await app.Db(db => db.Memories.AnyAsync(m => m.Id == id)));

        app.Time.Advance(TimeSpan.FromDays(1) + TimeSpan.FromMinutes(1));
        await app.Routine();
        var left = await app.Db(db =>
            db.Database.SqlQuery<long>(
                    $"""
                    select (select count(*) from memory where content like '%' || {marker} || '%')
                         + (select count(*) from memory_version where content like '%' || {marker} || '%')
                         + (select count(*) from memory_link where target_id = {id}) as "Value"
                    """
                )
                .ToListAsync()
        );

        Assert.Equal(0, left[0]); // RN-31
        Assert.True(
            await app.Db(db =>
                db.Events.AnyAsync(e =>
                    e.EntityId == id && e.Action == "purged" && e.ActorId == null
                )
            )
        );
    }
}
