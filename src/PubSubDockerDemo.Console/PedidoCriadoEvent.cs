namespace PubSubDockerDemo.ConsoleApp;

public sealed record PedidoCriadoEvent(
    Guid PedidoId,
    Guid ClienteId,
    decimal Valor,
    DateTimeOffset CriadoEm,
    string Origem);
