using MainMemo.Core.Data;

namespace MainMemo.Core.Users;

public record UserSummary(
    long Id,
    string Email,
    string DisplayName,
    bool IsAdmin,
    bool Pending,
    bool Disabled,
    DateTimeOffset CreatedAt)
{
    public static UserSummary From(AppUser user) => new(
        user.Id,
        user.Email!,
        user.DisplayName,
        user.IsAdmin,
        Pending: !user.EmailConfirmed,
        Disabled: user.DisabledAt is not null,
        user.CreatedAt);
}
