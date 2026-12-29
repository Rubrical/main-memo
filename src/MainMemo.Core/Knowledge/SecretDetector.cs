using System.Text.RegularExpressions;

namespace MainMemo.Core.Knowledge;

/// <summary>RN-15: reduz acidentes, mas não garante que nenhum segredo passe.</summary>
public static partial class SecretDetector
{
    public static void Reject(string text)
    {
        var found = Describe(text);
        if (found is null) return;

        throw new DomainException(
            ErrorCodes.SecretDetected,
            $"Parece haver {found} no texto. Nada foi gravado. Remova o segredo.");
    }

    private static string? Describe(string text)
    {
        if (PrivateKey().IsMatch(text)) return "uma chave privada";
        if (KnownToken().IsMatch(text)) return "um token de acesso";
        if (KeyValuePair().IsMatch(text)) return "um par como 'senha: valor'";

        return null;
    }

    [GeneratedRegex("-----BEGIN [A-Z ]*PRIVATE KEY-----")]
    private static partial Regex PrivateKey();

    [GeneratedRegex(@"\b(ghp_[A-Za-z0-9]{16,}|github_pat_\w{20,}|AKIA[0-9A-Z]{16}|sk-[A-Za-z0-9_-]{16,}|mm_[A-Za-z0-9_-]{20,})")]
    private static partial Regex KnownToken();

    [GeneratedRegex(@"\b(senha|password|passwd|secret|token|api[_-]?key)\s*[:=]\s*\S+", RegexOptions.IgnoreCase)]
    private static partial Regex KeyValuePair();
}
