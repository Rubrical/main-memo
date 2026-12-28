namespace MainMemo.Core;

/// <summary>Erro de regra de negócio, com os códigos da seção 7. MCP e painel o traduzem na borda.</summary>
public class DomainException(string code, string message, object? current = null) : Exception(message)
{
    public string Code { get; } = code;
    public object? Current { get; } = current;

    public static DomainException Validation(string message) => new("validation", message);
    public static DomainException NotFound() => new("not_found", "Não existe, foi excluído ou você não tem acesso. Não insista.");
    public static DomainException Forbidden(string message) => new("forbidden", message);
    public static DomainException Conflict(object current) => new("version_conflict", "A versão mudou. Mescle com o estado atual e repita com a nova versão.", current);
}
