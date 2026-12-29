using MainMemo.Core;

namespace MainMemo.Api.Errors;

public class ErrorMiddleware(RequestDelegate next)
{
    public async Task Invoke(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception error) when (IsExpected(error) && !context.Response.HasStarted)
        {
            var body = ApiError.From(error) ?? new(ErrorCodes.Validation, "Requisição inválida.");

            context.Response.StatusCode = body.Status;
            await context.Response.WriteAsJsonAsync(body);
        }
    }

    private static bool IsExpected(Exception error) => error is BadHttpRequestException || ApiError.From(error) is not null;
}
