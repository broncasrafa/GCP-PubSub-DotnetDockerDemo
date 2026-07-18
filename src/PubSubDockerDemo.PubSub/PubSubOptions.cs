namespace PubSubDockerDemo.PubSub;

public sealed class PubSubOptions
{
    public bool UseEmulator { get; init; } = true;
    public string ProjectId { get; init; } = "local-project";
    public string TopicId { get; init; } = "pedido-criado-topic";
    public string SubscriptionId { get; init; } = "pedido-criado-worker-sub";
    public string EmulatorHost { get; init; } = "127.0.0.1:8085";

    public void ApplyEnvironmentVariables()
    {
        if (!UseEmulator)
            return;

        AppContext.SetSwitch("System.Net.Http.SocketsHttpHandler.Http2UnencryptedSupport", true);

        Environment.SetEnvironmentVariable("PUBSUB_EMULATOR_HOST", EmulatorHost);
        Environment.SetEnvironmentVariable("PUBSUB_PROJECT_ID", ProjectId);
    }
}
