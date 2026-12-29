using Microsoft.AspNetCore.Identity;

namespace MainMemo.Core.Users;

public static class IdentityResultExtensions
{
    /// <summary>O Identity devolve um resultado; o projeto trabalha com exceptions.</summary>
    public static async Task OrThrow(this Task<IdentityResult> operation)
    {
        var result = await operation;
        if (result.Succeeded) return;

        throw DomainException.Validation(string.Join(" ", result.Errors.Select(error => error.Description).Distinct()));
    }
}
