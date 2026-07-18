using PubSubDockerDemo.PubSub;
using PubSubDockerDemo.PubSub.Extensions;
using PubSubDockerDemo.PubSub.Push;
using Spectre.Console;

namespace PubSubDockerDemo.Api.Endpoints;

public static class DefaultPushEndpoints
{
    public static IEndpointRouteBuilder MapDefaultPushEndpoints(this IEndpointRouteBuilder builder)
    {
        var routes = builder.MapGroup("api/docker/pubsub/push").WithTags("PublicarConsumirMensagens");

        routes.MapGet("/", ApiInfo)
            .WithName("InfoPush")
            .WithDescription("Endpoint default com as informações do modo PUSH")
            .WithSummary("Endpoint default com as informações do modo PUSH");

        routes.MapPost("/pedidos/criados", ConsumerPush)
            .WithName("ReceberPedidoCriadoViaPubSubPush")
            .WithDescription("Endpoint consumidor push")
            .WithSummary("Endpoint consumidor push");

        routes.MapPost("/pedidos/publicar-push-fake", PublishPushFakeMessage)
            .WithName("PublicarPedidoCriadoPushFake")
            .WithDescription("Endpoint que publica no tópico push. Publica uma mensagem sem você precisar mandar body")
            .WithSummary("Endpoint que publica no tópico push, mensagem fake");

        return routes;
    }

    private async static Task<IResult> ApiInfo()
        => Results.Ok(new
        {
            application = "PubSubDockerDemo.Api - Push",
            status = "running",
            endpoints = new[]
                {
                    "POST /api/docker/pubsub/push/pedidos/criados",
                    "POST /api/docker/pubsub/push/pedidos/publicar-push-fake"
                }
        });

    private async static Task<IResult> ConsumerPush(PubSubPushEnvelope envelope, CancellationToken cancellationToken)
    {
        if (envelope.Message is null)
            return Results.BadRequest(new { message = "Envelope invalido. Message ausente." });

        if (string.IsNullOrWhiteSpace(envelope.Message.Data))
            return Results.BadRequest(new { message = "Envelope invalido. Message.Data ausente." });

        string json;

        try
        {
            var bytes = Convert.FromBase64String(envelope.Message.Data);
            json = System.Text.Encoding.UTF8.GetString(bytes);
        }
        catch
        {
            return Results.BadRequest(new { message = "Message.Data nao esta em Base64 valido." });
        }

        PedidoCriadoEvent? evento;

        try
        {
            evento = System.Text.Json.JsonSerializer.Deserialize<PedidoCriadoEvent>(json, new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            AnsiConsole.MarkupLine($"[cyan][[ConsumerPush]][/] Mensagem consumida:\n{evento.ToJsonStr()}");
        }
        catch
        {
            return Results.BadRequest(new { message = "Payload invalido.", json });
        }

        if (evento is null)
            return Results.BadRequest(new { message = "Payload desserializado como null.", json });

        Console.WriteLine();
        AnsiConsole.MarkupLine("Mensagem recebida via Pub/Sub Push.");
        AnsiConsole.MarkupLine($"[cyan]Subscription[/]: {envelope.Subscription}");
        AnsiConsole.MarkupLine($"[cyan]MessageId[/]: {envelope.Message.MessageId}");
        AnsiConsole.MarkupLine($"[cyan]PedidoId[/]: {evento.PedidoId}");
        AnsiConsole.MarkupLine($"[cyan]ClienteId[/]: {evento.ClienteId}");
        AnsiConsole.MarkupLine($"[cyan]Valor[/]: {evento.Valor}");
        AnsiConsole.MarkupLine($"[cyan]CriadoEm[/]: {evento.CriadoEm:O}");
        AnsiConsole.MarkupLine($"[cyan]Origem[/]: {evento.Origem}");

        await Task.CompletedTask;

        return Results.Ok(new
        {
            message = "Mensagem push processada com sucesso.",
            envelope.Message.MessageId,
            evento
        });
    }

    private async static Task<IResult> PublishPushFakeMessage(IConfiguration configuration, CancellationToken cancellationToken)
    {
        var options = configuration.GetSection("PubSub").Get<PubSubOptions>() ?? new PubSubOptions();

        await new PubSubPushSeeder(options).RunAsync(cancellationToken);

        var evento = new PedidoCriadoEvent
        {
            PedidoId = Guid.NewGuid(),
            ClienteId = Guid.NewGuid(),
            Valor = 159.90m,
            CriadoEm = DateTime.UtcNow,
            Origem = "api-minimal-push-fake"
        };

        var messageId = await new PubSubPushPublisher(options).PublishPedidoCriadoAsync(evento, cancellationToken);

        return Results.Ok(new
        {
            message = "Mensagem fake publicada no topico push com sucesso.",
            messageId,
            topicId = options.PushTopicId,
            subscriptionId = options.PushSubscriptionId,
            pushEndpoint = options.PushEndpoint,
            evento
        });
    }
}