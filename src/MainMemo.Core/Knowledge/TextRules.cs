using System.Text;

namespace MainMemo.Core.Knowledge;

/// <summary>Normalização e limites de todo texto que o usuário ou um agente grava.</summary>
public static class TextRules
{
    public const int MaxContent = 2000;
    public const int MaxName = 60;
    public const int MaxDescription = 300;

    /// <summary>RN-09: Unicode NFC, quebras de linha em LF e sem espaços nas pontas.</summary>
    public static string Normalize(string? text) =>
        (text ?? "").Normalize(NormalizationForm.FormC).ReplaceLineEndings("\n").Trim();

    /// <summary>Conta por Rune, como o Postgres.</summary>
    public static int Length(string text) => text.EnumerateRunes().Count();

    /// <summary>RN-07, RN-08 e RN-15: recusa texto vazio, grande demais ou com cara de segredo. Nunca corta.</summary>
    public static string Content(string? text, int max = MaxContent, string field = "conteúdo")
    {
        var value = Normalize(text);
        if (value.Length == 0) throw DomainException.Validation($"O {field} está vazio.");

        var length = Length(value);
        if (length > max)
        {
            throw DomainException.LimitExceeded(
                $"O {field} tem {length} caracteres e o limite é {max}. Condense, divida em partes ou crie uma continuação.");
        }

        SecretDetector.Reject(value);
        return value;
    }

    public static string? Optional(string? text, int max, string field) =>
        string.IsNullOrWhiteSpace(text) ? null : Content(text, max, field);

    /// <summary>RN-02: nomes de 1 a 60 caracteres.</summary>
    public static string Name(string? name, string field = "nome")
    {
        var value = Normalize(name);
        if (Length(value) is < 1 or > MaxName)
        {
            throw DomainException.Validation($"O {field} precisa ter de 1 a {MaxName} caracteres.");
        }

        SecretDetector.Reject(value);
        return value;
    }
}
