namespace MainMemo.Core;

/// <summary>Permissões que um token de cliente pode ter.</summary>
public static class Permissions
{
    public const string Read = "memory:read";
    public const string Write = "memory:write";
    public const string Delete = "memory:delete";
    public const string Jobs = "jobs";

    public static readonly string[] All = [Read, Write, Delete, Jobs];
}
