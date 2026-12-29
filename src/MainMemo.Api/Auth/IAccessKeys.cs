using Microsoft.IdentityModel.Tokens;

namespace MainMemo.Api.Auth;

public interface IAccessKeys
{
    Task<IReadOnlyCollection<SecurityKey>> Get(bool refresh);
}
