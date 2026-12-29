using MainMemo.Api.Auth;
using MainMemo.Core;

namespace MainMemo.Api.Endpoints;

public static class HttpContextActor
{
    /// <summary>O usuário logado no painel.</summary>
    public static Actor Actor(this HttpContext context) => Core.Actor.Panel(context.User.UserId());
}
