using PubSubDockerDemo.Api.Endpoints;

namespace PubSubDockerDemo.Api.Extensions;

public static class RegisterServices
{
    public static IApplicationBuilder MapEndpoints(this WebApplication app)
    {
        app.MapDefaultPullEndpoints();
        app.MapDefaultPushEndpoints();
        return app;
    }
}
