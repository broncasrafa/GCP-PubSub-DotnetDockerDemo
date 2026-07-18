using PubSubDockerDemo.Console.Configuration;
using PubSubDockerDemo.Console.Consumer;
using PubSubDockerDemo.Console.Publisher;
using PubSubDockerDemo.ConsoleApp;

var command = args.FirstOrDefault()?.Trim().ToLowerInvariant();

if (string.IsNullOrWhiteSpace(command))
{
    PrintUsage();
    return;
}

var options = Configuration.Load();
using var cts = new CancellationTokenSource();

Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    cts.Cancel();
};

Console.WriteLine("PubSubDockerDemo.Console");
Console.WriteLine($"Comando........: {command}");
Console.WriteLine($"UseEmulator....: {options.UseEmulator}");
Console.WriteLine($"EmulatorHost...: {Environment.GetEnvironmentVariable("PUBSUB_EMULATOR_HOST")}");
Console.WriteLine($"ProjectId......: {options.ProjectId}");
Console.WriteLine($"TopicId........: {options.TopicId}");
Console.WriteLine($"SubscriptionId.: {options.SubscriptionId}");
Console.WriteLine();

try
{
    switch (command)
    {
        case "seed":
            await new PubSubSeeder(options).RunAsync(cts.Token);
            break;

        case "publish":
            // Para facilitar o uso no Visual Studio/F5, o publish também garante que o tópico/subscription existam.
            await new PubSubSeeder(options).RunAsync(cts.Token);
            await new LocalPublisher(options).RunAsync(cts.Token);
            break;

        case "worker":
            // Para facilitar o debug, o worker garante que o tópico/subscription existam antes de iniciar o pull.
            await new PubSubSeeder(options).RunAsync(cts.Token);
            await new WorkerConsumer(options).RunAsync(cts.Token);
            break;

        default:
            Console.WriteLine($"Comando inválido: {command}");
            PrintUsage();
            break;
    }
}
catch (OperationCanceledException)
{
    Console.WriteLine("Operação cancelada.");
}
catch (Exception ex)
{
    Console.WriteLine("Erro fatal.");
    Console.WriteLine(ex);
    Console.WriteLine();
    Console.WriteLine("Diagnóstico rápido:");
    Console.WriteLine("1. Verifique se o Docker está rodando.");
    Console.WriteLine("2. Execute docker compose up -d na raiz da solução.");
    Console.WriteLine("3. Confirme se PUBSUB_EMULATOR_HOST está como localhost:8085.");
    Console.WriteLine("4. Rode primeiro o perfil '1 - Seed PubSub Local' ou use o perfil '2 - Worker Debug Local', que agora faz seed automático.");
}

static void PrintUsage()
{
    Console.WriteLine("Uso:");
    Console.WriteLine("  dotnet run --project src/PubSubDockerDemo.Console -- seed");
    Console.WriteLine("  dotnet run --project src/PubSubDockerDemo.Console -- worker");
    Console.WriteLine("  dotnet run --project src/PubSubDockerDemo.Console -- publish");
}
