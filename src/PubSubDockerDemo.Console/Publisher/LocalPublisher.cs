using System.Text.Json;
using Google.Cloud.PubSub.V1;
using Google.Protobuf;
using PubSubDockerDemo.Console.Client;
using PubSubDockerDemo.Console.Configuration;
using PubSubDockerDemo.ConsoleApp;

namespace PubSubDockerDemo.Console.Publisher;

public sealed class LocalPublisher(PubSubOptions options)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var topicName = TopicName.FromProjectTopic(options.ProjectId, options.TopicId);
        var publisher = await PubSubClientFactory.CreatePublisherClientAsync(options, topicName);

        try
        {
            var payload = new PedidoCriadoEvent(
                PedidoId: Guid.NewGuid(),
                ClienteId: Guid.NewGuid(),
                Valor: 199.90m,
                CriadoEm: DateTimeOffset.UtcNow,
                Origem: "publisher-local-debug");

            var json = JsonSerializer.Serialize(payload, JsonOptions);

            var pubsubMessage = new PubsubMessage
            {
                Data = ByteString.CopyFromUtf8(json)
            };

            pubsubMessage.Attributes.Add("event_type", nameof(PedidoCriadoEvent));
            pubsubMessage.Attributes.Add("correlation_id", Guid.NewGuid().ToString("N"));
            pubsubMessage.Attributes.Add("published_by", "PubSubDockerDemo.Console");

            var messageId = await publisher.PublishAsync(pubsubMessage);

            System.Console.WriteLine("Mensagem publicada no Pub/Sub Emulator.");
            System.Console.WriteLine($"MessageId: {messageId}");
            System.Console.WriteLine();
            System.Console.WriteLine(json);
        }
        finally
        {
            await publisher.ShutdownAsync(TimeSpan.FromSeconds(10));
        }
    }
}
