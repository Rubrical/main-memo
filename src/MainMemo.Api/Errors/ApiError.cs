using System.Data.Common;
using MainMemo.Core;
using Microsoft.EntityFrameworkCore.Storage;

namespace MainMemo.Api.Errors;

/// <summary>O corpo de erro do MCP e do painel.</summary>
public record ApiError(string Code, string Message, object? Current = null)
{
    public int Status => Code switch
    {
        ErrorCodes.NotFound => StatusCodes.Status404NotFound,
        ErrorCodes.Forbidden => StatusCodes.Status403Forbidden,
        ErrorCodes.VersionConflict or ErrorCodes.Cycle or ErrorCodes.AlreadyContinued or ErrorCodes.Duplicate =>
            StatusCodes.Status409Conflict,
        ErrorCodes.Unavailable => StatusCodes.Status503ServiceUnavailable,
        _ => StatusCodes.Status400BadRequest,
    };

    /// <summary>Traduz uma exception para os códigos da seção 7; null se for um erro inesperado.</summary>
    public static ApiError? From(Exception error) => error switch
    {
        DomainException domain => new(domain.Code, domain.Message, domain.Current),
        RetryLimitExceededException or DbException { IsTransient: true } =>
            new(ErrorCodes.Unavailable, "Banco fora do ar. NÃO gravou."),
        _ => null,
    };
}
