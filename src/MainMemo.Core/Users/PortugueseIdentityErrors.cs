using Microsoft.AspNetCore.Identity;

namespace MainMemo.Core.Users;

/// <summary>Mensagens do Identity que o usuário pode ver.</summary>
public class PortugueseIdentityErrors : IdentityErrorDescriber
{
    public override IdentityError PasswordTooShort(int length) =>
        Error(nameof(PasswordTooShort), $"A senha precisa de pelo menos {length} caracteres.");

    public override IdentityError PasswordRequiresUniqueChars(int uniqueChars) =>
        Error(nameof(PasswordRequiresUniqueChars), $"A senha precisa de pelo menos {uniqueChars} caracteres diferentes.");

    public override IdentityError InvalidToken() =>
        Error(nameof(InvalidToken), "O link é inválido, já foi usado ou expirou. Peça um novo.");

    public override IdentityError PasswordMismatch() => Error(nameof(PasswordMismatch), "A senha atual está errada.");

    public override IdentityError DuplicateEmail(string email) =>
        Error(nameof(DuplicateEmail), "Não foi possível usar esse e-mail.");

    public override IdentityError DuplicateUserName(string userName) =>
        Error(nameof(DuplicateUserName), "Não foi possível usar esse e-mail.");

    private static IdentityError Error(string code, string description) => new() { Code = code, Description = description };
}
