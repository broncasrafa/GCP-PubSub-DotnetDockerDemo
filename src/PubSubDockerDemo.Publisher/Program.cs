using Microsoft.Extensions.Configuration;
using PubSubDockerDemo.PubSub;

Console.WriteLine();
Console.WriteLine("==========================================");
Console.WriteLine(" PubSubDockerDemo.Publisher iniciado");
Console.WriteLine("==========================================");
Console.WriteLine();

var configuration = new ConfigurationBuilder()
    .AddJsonFile("appsettings.json", optional: true)
    .AddEnvironmentVariables()
    .Build();

var options = configuration.GetSection("PubSub").Get<PubSubOptions>() ?? new PubSubOptions();

using var cts = new CancellationTokenSource();

await new PubSubSeeder(options).RunAsync(cts.Token);
await new PubSubPublisher(options).PublishPedidoCriadoAsync(cts.Token);
