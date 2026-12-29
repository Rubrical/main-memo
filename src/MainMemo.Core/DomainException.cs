namespace MainMemo.Core;

/// <summary>Erro de regra de negócio. MCP e painel o traduzem na borda.</summary>
public class DomainException(string code, string message, object? current = null) : Exception(message)
{
    public string Code { get; } = code;

    /// <summary>Estado atual do item, para quem precisa mesclar (version_conflict).</summary>
    public object? Current { get; } = current;

    public static DomainException Validation(string message) => new(ErrorCodes.Validation, message);

    public static DomainException Forbidden(string message) => new(ErrorCodes.Forbidden, message);

    public static DomainException Duplicate(string message, object? current = null) =>
        new(ErrorCodes.Duplicate, message, current);

    public static DomainException LimitExceeded(string message) => new(ErrorCodes.LimitExceeded, message);

    public static DomainException NotFound() =>
        new(ErrorCodes.NotFound, "Não existe, foi excluído ou você não tem acesso. Não insista.");

    public static DomainException VersionConflict(object current) =>
        new(ErrorCodes.VersionConflict, "A versão mudou. Mescle com o estado atual e repita com a nova versão.", current);
}
