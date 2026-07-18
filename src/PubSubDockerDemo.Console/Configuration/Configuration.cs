using Microsoft.Extensions.Configuration;

namespace PubSubDockerDemo.Console.Configuration;

public static class Configuration
{
    public static PubSubOptions Load()
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
            .AddEnvironmentVariables()
            .Build();

        var options = configuration.GetSection("PubSub").Get<PubSubOptions>() ?? new PubSubOptions();

        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("PUBSUB_EMULATOR_HOST")) && options.UseEmulator)
        {
            Environment.SetEnvironmentVariable("PUBSUB_EMULATOR_HOST", options.EmulatorHost);
        }

        return options;
    }
}
