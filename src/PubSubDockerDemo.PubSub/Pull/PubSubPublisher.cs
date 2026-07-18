using System.Text.Json;

using Google.Api.Gax;
using Google.Cloud.PubSub.V1;
using Google.Protobuf;

using Spectre.Console;

namespace PubSubDockerDemo.PubSub.Pull;

public sealed class PubSubPublisher
{
    private readonly PubSubOptions _options;

    public PubSubPublisher(PubSubOptions options) => _options = options;

    public async Task<string> PublishPedidoCriadoAsync(CancellationToken cancellationToken)
    {
        var evento = new PedidoCriadoEvent
        {
            PedidoId = Guid.NewGuid(),
            ClienteId = Guid.NewGuid(),
            Valor = 159.90m,
            CriadoEm = DateTime.UtcNow,
            Origem = "publisher-console"
        };

        return await PublishPedidoCriadoAsync(evento, cancellationToken);
    }

    public async Task<string> PublishPedidoCriadoAsync(PedidoCriadoEvent evento, CancellationToken cancellationToken)
    {
        _options.ApplyEnvironmentVariables();

        var topicName = TopicName.FromProjectTopic(_options.ProjectId, _options.TopicId);

        var publisher = await new PublisherClientBuilder
        {
            TopicName = topicName,
            EmulatorDetection = _options.UseEmulator ? EmulatorDetection.EmulatorOnly : EmulatorDetection.ProductionOnly
        }.BuildAsync(cancellationToken);

        var json = JsonSerializer.Serialize(evento, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });

        var message = new PubsubMessage { Data = ByteString.CopyFromUtf8(json) };
        message.Attributes.Add("eventType", nameof(PedidoCriadoEvent));
        message.Attributes.Add("source", evento.Origem);

        var messageId = await publisher.PublishAsync(message);

        Console.WriteLine();
        AnsiConsole.MarkupLine($"[#AF8700][[PubSubPublisher]][/] Mensagem publicada com sucesso. MessageId: {messageId}");
        Console.WriteLine(json);

        await publisher.ShutdownAsync(cancellationToken);

        return messageId;
    }
}