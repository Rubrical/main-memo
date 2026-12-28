using System.Text;
using System.Text.RegularExpressions;

namespace MainMemo.Core.Knowledge;

public static partial class TextRules
{
    public const int MaxContent = 2000;

    /// <summary>RN-09: NFC, LF e sem espaços nas pontas. Contagem por Rune, como o Postgres.</summary>
    public static string Normalize(string? text) => (text ?? "").Normalize(NormalizationForm.FormC).ReplaceLineEndings("\n").Trim();

    public static int Length(string text) => text.EnumerateRunes().Count();

    /// <summary>RN-07, RN-08 e RN-15: recusa vazio, grande demais ou com cara de segredo. Nunca corta.</summary>
    public static string Content(string? text, int max = MaxContent, string field = "conteúdo")
    {
        var value = Normalize(text);
        if (value.Length == 0) throw DomainException.Validation($"O {field} está vazio.");
        var length = Length(value);
        if (length > max) throw new DomainException("limit_exceeded", $"O {field} tem {length} caracteres e o limite é {max}. Condense, divida em partes ou crie uma continuação.");
        NoSecret(value);
        return value;
    }

    public static string? Optional(string? text, int max, string field) => string.IsNullOrWhiteSpace(text) ? null : Content(text, max, field);

    /// <summary>RN-02: nomes de 1 a 60 caracteres.</summary>
    public static string Name(string? name, string field = "nome")
    {
        var value = Normalize(name);
        if (Length(value) is < 1 or > 60) throw DomainException.Validation($"O {field} precisa ter de 1 a 60 caracteres.");
        NoSecret(value);
        return value;
    }

    public static void NoSecret(string text)
    {
        var reason = PrivateKey().IsMatch(text) ? "uma chave privada"
            : KnownToken().IsMatch(text) ? "um token de acesso"
            : KeyValue().IsMatch(text) ? "um par como 'senha: valor'"
            : null;
        if (reason is not null) throw new DomainException("secret_detected", $"Parece haver {reason} no texto. Nada foi gravado. Remova o segredo.");
    }

    [GeneratedRegex("-----BEGIN [A-Z ]*PRIVATE KEY-----")]
    private static partial Regex PrivateKey();

    [GeneratedRegex(@"\b(ghp_[A-Za-z0-9]{16,}|github_pat_\w{20,}|AKIA[0-9A-Z]{16}|sk-[A-Za-z0-9_-]{16,}|mm_[A-Za-z0-9_-]{20,})")]
    private static partial Regex KnownToken();

    [GeneratedRegex(@"\b(senha|password|passwd|secret|token|api[_-]?key)\s*[:=]\s*\S+", RegexOptions.IgnoreCase)]
    private static partial Regex KeyValue();
}
