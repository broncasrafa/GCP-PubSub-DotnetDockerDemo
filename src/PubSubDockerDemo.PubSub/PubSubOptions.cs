namespace PubSubDockerDemo.PubSub;

public sealed class PubSubOptions
{
    public bool UseEmulator { get; init; } = true;
    public string EmulatorHost { get; init; } = "127.0.0.1:8085";
    // pull
    public string ProjectId { get; init; } = "local-project";
    public string TopicId { get; init; } = "pedido-criado-topic";
    public string SubscriptionId { get; init; } = "pedido-criado-worker-sub";
    // push
    public string PushTopicId { get; init; } = "pedido-criado-push-topic";
    public string PushSubscriptionId { get; init; } = "pedido-criado-push-sub";
    public string PushEndpoint { get; init; } = "http://host.docker.internal:5044/api/docker/pubsub/push/pedidos/criados";

    public void ApplyEnvironmentVariables()
    {
        if (!UseEmulator)
            return;

        AppContext.SetSwitch("System.Net.Http.SocketsHttpHandler.Http2UnencryptedSupport", true);

        Environment.SetEnvironmentVariable("PUBSUB_EMULATOR_HOST", EmulatorHost);
        Environment.SetEnvironmentVariable("PUBSUB_PROJECT_ID", ProjectId);
    }
}
