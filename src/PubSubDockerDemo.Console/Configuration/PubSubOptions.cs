namespace PubSubDockerDemo.Console.Configuration;

public sealed class PubSubOptions
{
    public string ProjectId { get; init; } = "local-project";
    public string TopicId { get; init; } = "pedido-criado-topic";
    public string SubscriptionId { get; init; } = "pedido-criado-worker-sub";
    public bool UseEmulator { get; init; } = true;
    public string EmulatorHost { get; init; } = "localhost:8085";
    public int AckDeadlineSeconds { get; init; } = 60;
}
