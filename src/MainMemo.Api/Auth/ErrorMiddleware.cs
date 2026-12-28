using System.Data.Common;
using MainMemo.Core;
using Microsoft.EntityFrameworkCore.Storage;

namespace MainMemo.Api.Auth;

public record ApiErrorBody(string Code, string Message, object? Current = null)
{
    /// <summary>Traduz uma exception para os códigos da seção 7; null se for erro inesperado.</summary>
    public static ApiErrorBody? From(Exception e) => e switch
    {
        DomainException d => new(d.Code, d.Message, d.Current),
        RetryLimitExceededException or DbException { IsTransient: true } => new("unavailable", "Banco fora do ar. NÃO gravou."),
        _ => null,
    };

    public int Status => Code switch
    {
        "not_found" => 404,
        "forbidden" => 403,
        "version_conflict" or "cycle" or "already_continued" or "duplicate" => 409,
        "unavailable" => 503,
        _ => 400,
    };
}

public class ErrorMiddleware(RequestDelegate next)
{
    public async Task Invoke(HttpContext context)
    {
        try { await next(context); }
        catch (Exception e) when (!context.Response.HasStarted && (ApiErrorBody.From(e) is not null || e is BadHttpRequestException))
        {
            var body = ApiErrorBody.From(e) ?? new("validation", "Requisição inválida.");
            context.Response.StatusCode = body.Status;
            await context.Response.WriteAsJsonAsync(body);
        }
    }
}
