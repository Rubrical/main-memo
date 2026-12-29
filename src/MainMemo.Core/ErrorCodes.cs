namespace MainMemo.Core;

/// <summary>Códigos de erro da seção 7, os mesmos no MCP e no painel.</summary>
public static class ErrorCodes
{
    public const string Validation = "validation";
    public const string LimitExceeded = "limit_exceeded";
    public const string VersionConflict = "version_conflict";
    public const string Cycle = "cycle";
    public const string AlreadyContinued = "already_continued";
    public const string Duplicate = "duplicate";
    public const string NotFound = "not_found";
    public const string Forbidden = "forbidden";
    public const string SecretDetected = "secret_detected";
    public const string Unavailable = "unavailable";
}
