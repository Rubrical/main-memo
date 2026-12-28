using Microsoft.EntityFrameworkCore.Migrations;

namespace MainMemo.Core.Data.Migrations;

/// <summary>Executa o SQL da seção 6 da especificação (Schema.sql): funções, índices por expressão e FKs compostas.</summary>
public partial class Initial : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        using var stream = typeof(Initial).Assembly.GetManifestResourceStream("Schema.sql")!;
        migrationBuilder.Sql(new StreamReader(stream).ReadToEnd());
    }

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.Sql("drop table job, audit_event, memory_version, memory_link, memory, subtopic, topic, area, security_event, api_client, workspace_invite, workspace_member, workspace, app_user; drop function f_name_key, f_normalize;");
}
