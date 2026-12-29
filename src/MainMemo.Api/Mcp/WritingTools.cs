using System.ComponentModel;
using MainMemo.Core;
using MainMemo.Core.Knowledge;
using ModelContextProtocol.Server;

namespace MainMemo.Api.Mcp;

[McpServerToolType]
public class WritingTools(Actor actor, MemoryService memories, LinkService links)
{
    [McpServerTool(Name = "memory_write")]
    [Description("""
        Grava uma memória (até 2.000 caracteres, uma ideia). parts: até 20 textos, cria descrição e partes de uma vez.
        part_of_id anexa como parte; continues_id como continuação. external=true se veio de página, e-mail ou
        documento. Nunca grave segredos.
        """)]
    public Task<WriteResult> Write(
        long subtopic_id,
        string content,
        bool external = false,
        string[]? parts = null,
        long? part_of_id = null,
        long? continues_id = null) =>
        memories.Write(actor, new(subtopic_id, content, external, parts, part_of_id, continues_id));

    [McpServerTool(Name = "memory_update")]
    [Description("Substitui o conteúdo. Exige a versão lida em expected_version.")]
    public Task<UpdateResult> Update(long id, int expected_version, string content, bool? external = null) =>
        memories.Update(actor, id, expected_version, content, external);

    [McpServerTool(Name = "memory_link")]
    [Description("Liga duas memórias. kind: 'part' (alvo é parte da origem) ou 'continuation' (alvo continua a origem).")]
    public Task<LinkInfo> Link(long source_id, long target_id, string kind, int? position = null) =>
        links.Link(actor, source_id, target_id, kind, position);

    [McpServerTool(Name = "memory_unlink")]
    [Description("Desfaz a ligação entre duas memórias.")]
    public async Task<object> Unlink(long source_id, long target_id)
    {
        await links.Unlink(actor, source_id, target_id);
        return new { unlinked = true };
    }

    [McpServerTool(Name = "memory_delete", Destructive = true)]
    [Description("Move para a lixeira (expurgo em 7 dias). Exige expected_version.")]
    public Task<DeleteResult> Delete(long id, int expected_version) => memories.Delete(actor, id, expected_version);
}
