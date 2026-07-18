using Google.Api.Gax;
using Google.Api.Gax.Grpc;
using Google.Cloud.PubSub.V1;
using PubSubDockerDemo.Console.Configuration;

namespace PubSubDockerDemo.Console.Client;

public static class PubSubClientFactory
{
    public static EmulatorDetection GetEmulatorDetection(PubSubOptions options)
    {
        // Use EmulatorOnly em debug/local para impedir acesso acidental ao Pub/Sub real.
        return options.UseEmulator
            ? EmulatorDetection.EmulatorOnly
            : EmulatorDetection.ProductionOnly;
    }

    public static PublisherServiceApiClient CreatePublisherAdminClient(PubSubOptions options)
    {
        return new PublisherServiceApiClientBuilder
        {
            EmulatorDetection = GetEmulatorDetection(options)
        }.Build();
    }

    public static SubscriberServiceApiClient CreateSubscriberAdminClient(PubSubOptions options)
    {
        return new SubscriberServiceApiClientBuilder
        {
            EmulatorDetection = GetEmulatorDetection(options)
        }.Build();
    }

    public static Task<PublisherClient> CreatePublisherClientAsync(PubSubOptions options, TopicName topicName)
    {
        return new PublisherClientBuilder
        {
            TopicName = topicName,
            EmulatorDetection = GetEmulatorDetection(options)
        }.BuildAsync();
    }

    public static Task<SubscriberClient> CreateSubscriberClientAsync(PubSubOptions options, SubscriptionName subscriptionName)
    {
        return new SubscriberClientBuilder
        {
            SubscriptionName = subscriptionName,
            EmulatorDetection = GetEmulatorDetection(options)
        }.BuildAsync();
    }
}
