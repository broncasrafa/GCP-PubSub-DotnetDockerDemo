using Microsoft.Extensions.Configuration;
using PubSubDockerDemo.PubSub;
using PubSubDockerDemo.Worker;
using Spectre.Console;

Console.Title = "PubSubDockerDemo.Worker";

Console.WriteLine();
Console.WriteLine("==========================================");
Console.WriteLine(" PubSubDockerDemo.Worker iniciado");
Console.WriteLine("==========================================");
Console.WriteLine();

var configuration = new ConfigurationBuilder()
    .AddJsonFile("appsettings.json", optional: true)
    .AddEnvironmentVariables()
    .Build();

var options = configuration.GetSection("PubSub").Get<PubSubOptions>() ?? new PubSubOptions();

using var cts = new CancellationTokenSource();

Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    cts.Cancel();
};

AnsiConsole.MarkupLine($"[cyan][[WorkerConsumer]][/] UseEmulator: {options.UseEmulator}");
AnsiConsole.MarkupLine($"[cyan][[WorkerConsumer]][/] ProjectId: {options.ProjectId}");
AnsiConsole.MarkupLine($"[cyan][[WorkerConsumer]][/] TopicId: {options.TopicId}");
AnsiConsole.MarkupLine($"[cyan][[WorkerConsumer]][/] SubscriptionId: {options.SubscriptionId}");
AnsiConsole.MarkupLine($"[cyan][[WorkerConsumer]][/] EmulatorHost: {options.EmulatorHost}");
Console.WriteLine();

await new PubSubSeeder(options).RunAsync(cts.Token);
await new WorkerConsumer(options).RunAsync(cts.Token);
