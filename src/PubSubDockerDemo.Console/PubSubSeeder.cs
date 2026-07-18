using Google.Api.Gax.Grpc;
using Google.Cloud.PubSub.V1;
using Grpc.Core;
using PubSubDockerDemo.Console.Client;
using PubSubDockerDemo.Console.Configuration;

namespace PubSubDockerDemo.ConsoleApp;

public sealed class PubSubSeeder(PubSubOptions options)
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var topicName = TopicName.FromProjectTopic(options.ProjectId, options.TopicId);
        var subscriptionName = SubscriptionName.FromProjectSubscription(options.ProjectId, options.SubscriptionId);

        var publisherAdmin = PubSubClientFactory.CreatePublisherAdminClient(options);
        var subscriberAdmin = PubSubClientFactory.CreateSubscriberAdminClient(options);

        await EnsureTopicAsync(publisherAdmin, topicName, cancellationToken);
        await EnsureSubscriptionAsync(subscriberAdmin, subscriptionName, topicName, cancellationToken);

        System.Console.WriteLine();
        System.Console.WriteLine("Seed concluído.");
        System.Console.WriteLine($"ProjectId.....: {options.ProjectId}");
        System.Console.WriteLine($"TopicId.......: {options.TopicId}");
        System.Console.WriteLine($"SubscriptionId: {options.SubscriptionId}");
        System.Console.WriteLine($"EmulatorHost..: {Environment.GetEnvironmentVariable("PUBSUB_EMULATOR_HOST")}");
    }

    private static async Task EnsureTopicAsync(
        PublisherServiceApiClient publisherAdmin,
        TopicName topicName,
        CancellationToken cancellationToken)
    {
        try
        {
            await publisherAdmin.GetTopicAsync(topicName, cancellationToken: cancellationToken);
            System.Console.WriteLine($"Tópico já existe: {topicName.TopicId}");
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
        {
            await publisherAdmin.CreateTopicAsync(topicName, cancellationToken: cancellationToken);
            System.Console.WriteLine($"Tópico criado: {topicName.TopicId}");
        }
    }

    private async Task EnsureSubscriptionAsync(
        SubscriberServiceApiClient subscriberAdmin,
        SubscriptionName subscriptionName,
        TopicName topicName,
        CancellationToken cancellationToken)
    {
        try
        {
            await subscriberAdmin.GetSubscriptionAsync(subscriptionName, cancellationToken: cancellationToken);
            System.Console.WriteLine($"Subscription já existe: {subscriptionName.SubscriptionId}");
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
        {
            await subscriberAdmin.CreateSubscriptionAsync(
                subscriptionName,
                topicName,
                pushConfig: null,
                ackDeadlineSeconds: options.AckDeadlineSeconds,
                cancellationToken: cancellationToken);

            System.Console.WriteLine($"Subscription criada: {subscriptionName.SubscriptionId}");
        }
    }
}
