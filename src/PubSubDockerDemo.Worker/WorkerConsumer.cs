using System.Text.Json;
using Google.Api.Gax;
using Google.Cloud.PubSub.V1;
using PubSubDockerDemo.PubSub;
using PubSubDockerDemo.PubSub.Extensions;
using PubSubDockerDemo.Worker.Extensions;

using Spectre.Console;

namespace PubSubDockerDemo.Worker;

public sealed class WorkerConsumer
{
    private readonly PubSubOptions _options;

    public WorkerConsumer(PubSubOptions options) => _options = options;

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        _options.ApplyEnvironmentVariables();

        var subscriptionName = SubscriptionName.FromProjectSubscription(_options.ProjectId, _options.SubscriptionId);

        var subscriber = await new SubscriberClientBuilder
        {
            SubscriptionName = subscriptionName,
            EmulatorDetection = _options.UseEmulator ? EmulatorDetection.EmulatorOnly : EmulatorDetection.ProductionOnly
        }.BuildAsync(cancellationToken);

        Console.WriteLine();
        AnsiConsole.MarkupLine($"[cyan][[WorkerConsumer]][/] Worker escutando subscription: {subscriptionName}");
        AnsiConsole.MarkupLine($"[cyan][[WorkerConsumer]][/] Coloque breakpoint no metodo HandleMessageAsync ou ProcessarPedidoCriadoAsync.");
        Console.WriteLine();

        await subscriber.StartAsync(HandleMessageAsync);

        try
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            AnsiConsole.MarkupLine($"[cyan][[WorkerConsumer]][/] Cancelamento solicitado. Encerrando worker...");
        }
        finally
        {
            await subscriber.StopAsync(CancellationToken.None);
        }
    }

    private static async Task<SubscriberClient.Reply> HandleMessageAsync(PubsubMessage message, CancellationToken cancellationToken)
    {
        try
        {
            var json = System.Text.Encoding.UTF8.GetString(message.Data.ToByteArray());

            Console.WriteLine();
            AnsiConsole.MarkupLine($"[cyan][[WorkerConsumer]][/] Mensagem recebida. MessageId: {message.MessageId}");

            var evento = JsonSerializer.Deserialize<PedidoCriadoEvent>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (evento is null)
            {
                AnsiConsole.MarkupLine($"[cyan][[WorkerConsumer]][/] Mensagem invalida. Evento desserializado como null.");
                return SubscriberClient.Reply.Nack;
            }

            AnsiConsole.MarkupLine($"[cyan][[WorkerConsumer]][/] Mensagem recebida:\n{evento.ToJsonStr()}");

            await ProcessarPedidoCriadoAsync(evento, cancellationToken);

            return SubscriberClient.Reply.Ack;
        }
        catch (Exception ex)
        {
            Console.WriteLine();
            AnsiConsole.MarkupLine($"[cyan][[WorkerConsumer]][/] Erro ao processar mensagem.");
            Console.WriteLine(ex);

            return SubscriberClient.Reply.Nack;
        }
    }

    private static Task ProcessarPedidoCriadoAsync(PedidoCriadoEvent evento, CancellationToken cancellationToken)
    {
        Console.WriteLine();
        AnsiConsole.MarkupLine($"[cyan][[WorkerConsumer]][/] Processando PedidoCriadoEvent...");
        AnsiConsole.MarkupLine($"[cyan][[WorkerConsumer]][/] PedidoId: {evento.PedidoId}");
        AnsiConsole.MarkupLine($"[cyan][[WorkerConsumer]][/] ClienteId: {evento.ClienteId}");
        AnsiConsole.MarkupLine($"[cyan][[WorkerConsumer]][/] Valor: {evento.Valor}");
        AnsiConsole.MarkupLine($"[cyan][[WorkerConsumer]][/] CriadoEm: {evento.CriadoEm:O}");
        AnsiConsole.MarkupLine($"[cyan][[WorkerConsumer]][/] Origem: {evento.Origem}");

        return Task.CompletedTask;
    }
}