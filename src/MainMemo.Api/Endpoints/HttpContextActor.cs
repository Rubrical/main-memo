using MainMemo.Core;

namespace MainMemo.Api.Endpoints;

public static class HttpContextActor
{
    public static Actor Actor(this HttpContext context) => (Actor)context.Items[typeof(Actor)]!;
}
