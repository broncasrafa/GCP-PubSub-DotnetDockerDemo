using Google.Api.Gax;
using Google.Api.Gax.Grpc;
using Google.Cloud.PubSub.V1;
using Grpc.Core;
using Spectre.Console;

namespace PubSubDockerDemo.PubSub.Push;

/// <summary>
/// Classe que cria o topico e o subscription para o PubSub Push
/// 'pedido-criado-push-topic' e 'pedido-criado-push-sub'
/// </summary>
public sealed class PubSubPushSeeder
{
    private readonly PubSubOptions _options;

    public PubSubPushSeeder(PubSubOptions options) => _options = options;

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        _options.ApplyEnvironmentVariables();

        var topicName = TopicName.FromProjectTopic(_options.ProjectId, _options.PushTopicId);
        var subscriptionName = SubscriptionName.FromProjectSubscription(_options.ProjectId, _options.PushSubscriptionId);

        var publisherService = await new PublisherServiceApiClientBuilder
        {
            EmulatorDetection = _options.UseEmulator ? EmulatorDetection.EmulatorOnly : EmulatorDetection.ProductionOnly
        }.BuildAsync(cancellationToken);

        var subscriberService = await new SubscriberServiceApiClientBuilder
        {
            EmulatorDetection = _options.UseEmulator ? EmulatorDetection.EmulatorOnly : EmulatorDetection.ProductionOnly
        }.BuildAsync(cancellationToken);

        await EnsureTopicAsync(publisherService, topicName, cancellationToken);
        await EnsurePushSubscriptionAsync(subscriberService, subscriptionName, topicName, cancellationToken);
    }

    private static async Task EnsureTopicAsync(PublisherServiceApiClient publisherService, TopicName topicName, CancellationToken cancellationToken)
    {
        try
        {
            await publisherService.CreateTopicAsync(new Topic { TopicName = topicName }, CallSettings.FromCancellationToken(cancellationToken));

            AnsiConsole.MarkupLine($"[cyan][[PubSubPushSeeder]][/]Push topic criado: {topicName.TopicId}");
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.AlreadyExists)
        {
            AnsiConsole.MarkupLine($"[cyan][[PubSubPushSeeder]][/]Push topic ja existe: {topicName.TopicId}");
        }
    }

    private async Task EnsurePushSubscriptionAsync(SubscriberServiceApiClient subscriberService, SubscriptionName subscriptionName, TopicName topicName, CancellationToken cancellationToken)
    {
        try
        {
            var subscription = new Subscription
            {
                SubscriptionName = subscriptionName,
                TopicAsTopicName = topicName,
                AckDeadlineSeconds = 60,
                PushConfig = new PushConfig
                {
                    PushEndpoint = _options.PushEndpoint
                }
            };

            await subscriberService.CreateSubscriptionAsync(subscription, CallSettings.FromCancellationToken(cancellationToken));

            AnsiConsole.MarkupLine($"[cyan][[PubSubPushSeeder]][/]Push subscription criada: {subscriptionName.SubscriptionId}");
            AnsiConsole.MarkupLine($"[cyan][[PubSubPushSeeder]][/]Push endpoint: {_options.PushEndpoint}");
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.AlreadyExists)
        {
            AnsiConsole.MarkupLine($"[cyan][[PubSubPushSeeder]][/]Push subscription ja existe: {subscriptionName.SubscriptionId}");
        }
    }
}
