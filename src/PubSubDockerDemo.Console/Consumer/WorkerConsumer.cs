using System.Text.Json;
using Google.Cloud.PubSub.V1;
using Grpc.Core;
using PubSubDockerDemo.Console.Client;
using PubSubDockerDemo.Console.Configuration;
using PubSubDockerDemo.ConsoleApp;

namespace PubSubDockerDemo.Console.Consumer;

public sealed class WorkerConsumer(PubSubOptions options)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var subscriptionName = SubscriptionName.FromProjectSubscription(options.ProjectId, options.SubscriptionId);
        var subscriber = await PubSubClientFactory.CreateSubscriberClientAsync(options, subscriptionName);

        System.Console.WriteLine();
        System.Console.WriteLine("Worker iniciado.");
        System.Console.WriteLine("Coloque breakpoint dentro do método HandleMessageAsync.");
        System.Console.WriteLine("Publique uma mensagem usando o perfil '3 - Publish Message Local' ou o script 04-publish.bat.");
        System.Console.WriteLine("Pressione ENTER para parar o worker.");
        System.Console.WriteLine();

        try
        {
            await subscriber.StartAsync((message, ct) => HandleMessageAsync(message, ct));
            System.Console.ReadLine();
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
        {
            System.Console.WriteLine("A subscription não foi encontrada no Pub/Sub Emulator.");
            System.Console.WriteLine($"Subscription esperada: {options.SubscriptionId}");
            System.Console.WriteLine("Rode o comando 'seed' ou use esta versão atualizada, em que o worker executa o seed automaticamente antes de iniciar.");
        }
        finally
        {
            await subscriber.StopAsync(CancellationToken.None);
            System.Console.WriteLine("Worker finalizado.");
        }
    }

    private Task<SubscriberClient.Reply> HandleMessageAsync(PubsubMessage message, CancellationToken cancellationToken)
    {
        try
        {
            // PONTO DE DEBUG PRINCIPAL:
            // Coloque breakpoint nesta linha para inspecionar o payload bruto.
            var json = message.Data.ToStringUtf8();

            System.Console.WriteLine("Mensagem recebida.");
            System.Console.WriteLine($"MessageId: {message.MessageId}");
            System.Console.WriteLine($"PublishTime: {message.PublishTime}");
            System.Console.WriteLine("Attributes:");

            foreach (var attribute in message.Attributes)
            {
                System.Console.WriteLine($"  {attribute.Key}: {attribute.Value}");
            }

            System.Console.WriteLine("Payload bruto:");
            System.Console.WriteLine(json);

            var evento = JsonSerializer.Deserialize<PedidoCriadoEvent>(json, JsonOptions);

            if (evento is null)
            {
                System.Console.WriteLine("Payload inválido: não foi possível desserializar PedidoCriadoEvent.");
                return Task.FromResult(SubscriberClient.Reply.Nack);
            }

            // PONTO DE DEBUG DE REGRA DE NEGÓCIO:
            // Simule aqui a chamada ao seu service/application handler real.
            ProcessarPedidoCriado(evento);

            return Task.FromResult(SubscriberClient.Reply.Ack);
        }
        catch (Exception ex)
        {
            System.Console.WriteLine("Erro ao processar mensagem.");
            System.Console.WriteLine(ex);

            // Em caso de exception, Nack faz a mensagem voltar para consumo.
            return Task.FromResult(SubscriberClient.Reply.Nack);
        }
    }

    private static void ProcessarPedidoCriado(PedidoCriadoEvent evento)
    {
        System.Console.WriteLine();
        System.Console.WriteLine("Pedido processado localmente:");
        System.Console.WriteLine($"PedidoId.: {evento.PedidoId}");
        System.Console.WriteLine($"ClienteId: {evento.ClienteId}");
        System.Console.WriteLine($"Valor....: {evento.Valor:C}");
        System.Console.WriteLine($"Origem...: {evento.Origem}");
        System.Console.WriteLine();
    }
}
