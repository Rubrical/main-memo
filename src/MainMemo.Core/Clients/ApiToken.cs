using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace MainMemo.Core.Clients;

public static class ApiToken
{
    public const int PrefixLength = 8;

    /// <summary>TK-02: "mm_" e 32 bytes aleatórios em base64url.</summary>
    public static string New() => "mm_" + Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));

    /// <summary>TK-03: o banco guarda só o SHA-256.</summary>
    public static byte[] Hash(string token) => SHA256.HashData(Encoding.UTF8.GetBytes(token));
}
