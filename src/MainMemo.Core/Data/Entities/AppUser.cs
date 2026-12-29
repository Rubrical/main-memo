namespace MainMemo.Core.Data;

public class AppUser
{
    public long Id { get; set; }
    public required string Email { get; set; }
    public required string DisplayName { get; set; }
    public string TimeZone { get; set; } = "America/Sao_Paulo";
    public DateTimeOffset CreatedAt { get; set; }
}
