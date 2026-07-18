# PubSubDockerDemo

Projeto de demonstração para simular o **Google Cloud Pub/Sub** localmente usando **Docker Compose**, **Pub/Sub Emulator**, **Minimal API** e **Worker Console em .NET 10**.

O objetivo é permitir o desenvolvimento e debug local de consumidores Pub/Sub sem depender de credenciais GCP, tópicos reais, subscriptions reais ou permissões locais na cloud.

---

## Estrutura com Minimal API

### Objetivo

Este projeto reproduz localmente o fluxo:

```text
API publica mensagem no tópico
        |
        v
Pub/Sub Emulator
        |
        v
Worker consome a mensagem
        |
        v
Breakpoint no Visual Studio
```

Esse modelo é útil para investigar problemas em workers que consomem mensagens do Pub/Sub em ambientes onde não é simples debugar diretamente contra a GCP.

---

## Estrutura do projeto

```text
PubSubDockerDemo
├── src
│   ├── PubSubDockerDemo.Api
│   ├── PubSubDockerDemo.Publisher
│   ├── PubSubDockerDemo.Worker
│   └── PubSubDockerDemo.PubSub
├── docker-compose.yml
└── README.md
```

---

## Projetos

### `PubSubDockerDemo.Api`

Minimal API responsável por publicar mensagens no tópico local.

Endpoints principais:

```http
GET /
POST /pedidos/publicar
POST /pedidos/publicar-fake
```

A API roda em container via Docker Compose.

---

### `PubSubDockerDemo.Worker`

Console Application responsável por consumir mensagens da subscription local.

Esse é o projeto que deve ser executado pelo Visual Studio em modo debug.

Coloque breakpoint em:

```csharp
WorkerConsumer.HandleMessageAsync(...)
```

ou:

```csharp
WorkerConsumer.ProcessarPedidoCriadoAsync(...)
```

---

### `PubSubDockerDemo.Publisher`

Console Application opcional para publicar mensagens diretamente no tópico local sem passar pela API.

Ele é útil para testar o worker isoladamente.

---

### `PubSubDockerDemo.PubSub`

Biblioteca compartilhada com a infraestrutura Pub/Sub.

Contém:

```text
PedidoCriadoEvent
PubSubOptions
PubSubSeeder
PubSubPublisher
```

Responsabilidades:

```text
- configurar variáveis do Pub/Sub Emulator
- criar topic local
- criar subscription local
- publicar mensagens
- centralizar configuração de emulator/produção
```

---

## Tecnologias

```text
.NET 10
Minimal APIs
Docker Compose
Google Cloud Pub/Sub Emulator
Google.Cloud.PubSub.V1
Swashbuckle / Swagger
```

---

## Fluxo local

```text
Swagger/Postman
        |
        v
PubSubDockerDemo.Api
        |
        v
pedido-criado-topic
        |
        v
pedido-criado-worker-sub
        |
        v
PubSubDockerDemo.Worker
        |
        v
Breakpoint
```

---

## Configuração padrão local

```text
ProjectId: local-project
TopicId: pedido-criado-topic
SubscriptionId: pedido-criado-worker-sub
EmulatorHost: 127.0.0.1:8085
```

Exemplo de configuração:

```json
{
  "PubSub": {
    "UseEmulator": true,
    "ProjectId": "local-project",
    "TopicId": "pedido-criado-topic",
    "SubscriptionId": "pedido-criado-worker-sub",
    "EmulatorHost": "127.0.0.1:8085"
  }
}
```

---

## Docker Compose

O `docker-compose.yml` sobe:

```text
pubsub-emulator
api
```

Exemplo:

```yaml
services:
  pubsub-emulator:
    image: gcr.io/google.com/cloudsdktool/google-cloud-cli:emulators
    container_name: pubsub-docker-demo-emulator
    command: >
      gcloud beta emulators pubsub start
      --project=local-project
      --host-port=0.0.0.0:8085
    ports:
      - "8085:8085"

  api:
    build:
      context: .
      dockerfile: src/PubSubDockerDemo.Api/Dockerfile
    container_name: pubsub-docker-demo-api
    depends_on:
      - pubsub-emulator
    ports:
      - "5044:8080"
    environment:
      ASPNETCORE_ENVIRONMENT: Development
      DOTNET_ENVIRONMENT: Development
      ASPNETCORE_URLS: http://+:8080

      PUBSUB_EMULATOR_HOST: pubsub-emulator:8085
      PUBSUB_PROJECT_ID: local-project

      PubSub__UseEmulator: "true"
      PubSub__ProjectId: local-project
      PubSub__TopicId: pedido-criado-topic
      PubSub__SubscriptionId: pedido-criado-worker-sub
      PubSub__EmulatorHost: pubsub-emulator:8085
```

---

## Observação sobre hosts

A API roda dentro do Docker, então ela acessa o Pub/Sub Emulator pelo nome do serviço:

```text
pubsub-emulator:8085
```

O Worker roda localmente no Visual Studio, então ele acessa o Pub/Sub Emulator pela porta publicada na máquina:

```text
127.0.0.1:8085
```

Resumo:

```text
API no Docker      -> pubsub-emulator:8085
Worker local       -> 127.0.0.1:8085
Swagger/Postman    -> http://localhost:5044/swagger
```

---

## Como executar

### 1. Subir o Docker Compose

Na raiz do projeto:

```cmd
docker compose up -d --build
```

Isso sobe:

```text
pubsub-docker-demo-emulator
pubsub-docker-demo-api
```

---

### 2. Rodar o Worker pelo Visual Studio

Abra a solution no Visual Studio.

Defina como Startup Project:

```text
PubSubDockerDemo.Worker
```

Use o profile:

```text
Worker Debug Local
```

Esse profile deve conter:

```json
{
  "profiles": {
    "Worker Debug Local": {
      "commandName": "Project",
      "environmentVariables": {
        "DOTNET_ENVIRONMENT": "Development",
        "PUBSUB_EMULATOR_HOST": "127.0.0.1:8085",
        "PUBSUB_PROJECT_ID": "local-project",
        "PubSub__UseEmulator": "true",
        "PubSub__ProjectId": "local-project",
        "PubSub__TopicId": "pedido-criado-topic",
        "PubSub__SubscriptionId": "pedido-criado-worker-sub",
        "PubSub__EmulatorHost": "127.0.0.1:8085"
      }
    }
  }
}
```

Pressione `F5`.

---

### 3. Abrir o Swagger

Com a API rodando no Docker, acesse:

```text
http://localhost:5044/swagger
```

---

### 4. Publicar uma mensagem fake

No Swagger, execute:

```http
POST /pedidos/publicar-fake
```

A mensagem será publicada no tópico local e consumida pelo Worker.

---

### 5. Validar o Worker

O Worker deve receber a mensagem e exibir logs semelhantes a:

```text
Mensagem recebida. MessageId: 1
Processando PedidoCriadoEvent...
PedidoId: ...
ClienteId: ...
Valor: 159.90
Origem: api-minimal-fake
```

Se houver breakpoint no método de consumo, a execução deve parar no Visual Studio.

---

## Endpoints da API

### Health/root

```http
GET /
```

Resposta esperada:

```json
{
  "application": "PubSubDockerDemo.Api",
  "status": "running",
  "endpoints": [
    "POST /pedidos/publicar",
    "POST /pedidos/publicar-fake"
  ]
}
```

---

### Publicar mensagem customizada

```http
POST /pedidos/publicar
```

Body:

```json
{
  "pedidoId": "11111111-1111-1111-1111-111111111111",
  "clienteId": "22222222-2222-2222-2222-222222222222",
  "valor": 250.75,
  "origem": "swagger-api"
}
```

Resposta esperada:

```json
{
  "message": "Mensagem publicada no topico com sucesso.",
  "messageId": "1",
  "topicId": "pedido-criado-topic",
  "subscriptionId": "pedido-criado-worker-sub",
  "evento": {
    "pedidoId": "11111111-1111-1111-1111-111111111111",
    "clienteId": "22222222-2222-2222-2222-222222222222",
    "valor": 250.75,
    "criadoEm": "2026-01-01T00:00:00Z",
    "origem": "swagger-api"
  }
}
```

---

### Publicar mensagem fake

```http
POST /pedidos/publicar-fake
```

Esse endpoint gera automaticamente:

```text
PedidoId
ClienteId
Valor
CriadoEm
Origem
```

---

## Publicar sem API

Também é possível publicar pelo projeto console:

```text
PubSubDockerDemo.Publisher
```

Esse fluxo é útil para testar somente o Worker:

```text
Publisher Console
        |
        v
pedido-criado-topic
        |
        v
pedido-criado-worker-sub
        |
        v
Worker
```

---

## Seeder local

A classe `PubSubSeeder` cria automaticamente no emulator:

```text
Topic: pedido-criado-topic
Subscription: pedido-criado-worker-sub
```

Esse seed é executado antes da publicação e antes do consumo.

Isso evita o erro:

```text
Subscription does not exist
```

---

## Segurança local

Quando `UseEmulator = true`, os clients Pub/Sub usam:

```csharp
EmulatorDetection.EmulatorOnly
```

Isso significa:

```text
- se o emulator estiver rodando, conecta no emulator;
- se o emulator não estiver rodando, falha;
- não tenta conectar na GCP real acidentalmente.
```

Em ambiente real, o comportamento esperado é usar:

```csharp
EmulatorDetection.ProductionOnly
```

---

## Terraform

Em projetos reais, é comum que a infraestrutura Pub/Sub seja criada via Terraform.

Isso não entra em conflito com este projeto.

A divisão recomendada é:

```text
Ambiente real / GCP:
    Terraform cria:
        - topic
        - subscription
        - IAM
        - service accounts
        - dead letter topic
        - retry policy
        - permissões

Ambiente local / debug:
    PubSubSeeder cria:
        - topic local no emulator
        - subscription local no emulator
```

Ou seja:

```text
Terraform = fonte oficial da infraestrutura real
PubSubSeeder = bootstrap local para debug
```

---

## Como adaptar para um projeto real com Terraform

Suponha que no Terraform exista:

```text
topic: faturamento-pedido-criado
subscription: faturamento-pedido-criado-worker-sub
```

No ambiente local, use os mesmos nomes no `appsettings.Development.json`:

```json
{
  "PubSub": {
    "UseEmulator": true,
    "ProjectId": "local-project",
    "TopicId": "faturamento-pedido-criado",
    "SubscriptionId": "faturamento-pedido-criado-worker-sub",
    "EmulatorHost": "127.0.0.1:8085"
  }
}
```

Dessa forma, o código do Worker continua o mesmo. O que muda é somente o destino:

```text
Development:
    Pub/Sub Emulator local

Production/Homolog:
    Pub/Sub real da GCP
```

---

## Cuidados com Terraform e emulator

O emulator é excelente para:

```text
- debug local
- validação de payload
- teste do fluxo API -> tópico -> worker
- consumo pull
- ack/nack
- desserialização
- regra de negócio do consumer
```

Mas ele não substitui o Terraform nem o ambiente real para validar:

```text
- IAM
- permissões
- service accounts
- autenticação real
- retry policy real
- dead letter real
- observabilidade GCP
- latência/throughput reais
```

Portanto:

```text
Use o emulator para desenvolvimento e debug.
Use Terraform + ambiente real para validar infraestrutura.
```

---

## Boas práticas para uso em projetos reais

### Não rodar seeder em produção

Proteja o seed local:

```csharp
if (options.UseEmulator)
{
    await new PubSubSeeder(options).RunAsync(cancellationToken);
}
```

Ou, em APIs/Workers com environment disponível:

```csharp
if (environment.IsDevelopment() && options.UseEmulator)
{
    await new PubSubSeeder(options).RunAsync(cancellationToken);
}
```

---

### Não usar `EmulatorOrProduction`

Evite:

```csharp
EmulatorDetection.EmulatorOrProduction
```

Prefira:

```csharp
options.UseEmulator
    ? EmulatorDetection.EmulatorOnly
    : EmulatorDetection.ProductionOnly
```

Isso reduz o risco de bater em recursos reais da GCP por erro de configuração.

---

### Manter nomes alinhados com Terraform

Use localmente nomes iguais ou equivalentes aos reais:

```text
TopicId
SubscriptionId
ProjectId
```

Isso facilita reproduzir problemas sem alterar o código.

---

## Comandos úteis

### Subir containers

```cmd
docker compose up -d --build
```

### Ver containers

```cmd
docker ps
```

### Ver logs da API

```cmd
docker logs -f pubsub-docker-demo-api
```

### Ver logs do Pub/Sub Emulator

```cmd
docker logs -f pubsub-docker-demo-emulator
```

### Parar containers

```cmd
docker compose down
```

### Rebuild apenas da API

```cmd
docker compose up -d --build api
```

### Ver se a porta 8085 está ocupada

```cmd
netstat -ano | findstr :8085
```

---

## Problemas comuns

### `Subscription does not exist`

Causa provável:

```text
A subscription ainda não foi criada no emulator.
```

Solução:

```text
O PubSubSeeder deve ser executado antes do Worker consumir.
```

---

### Worker não recebe mensagem

Verifique:

```text
1. docker compose está rodando?
2. pubsub-docker-demo-emulator está ativo?
3. pubsub-docker-demo-api está ativa?
4. Worker está rodando localmente?
5. Worker aponta para 127.0.0.1:8085?
6. API aponta para pubsub-emulator:8085?
7. TopicId e SubscriptionId são iguais entre API e Worker?
```

---

### API não abre no Swagger

Verifique se a API está exposta em:

```text
http://localhost:5044/swagger
```

Como ela roda em container, o endpoint é HTTP.

---

### Porta 8085 em uso

Verifique:

```cmd
netstat -ano | findstr :8085
```

Se houver outro container antigo usando a porta, pare-o.

---

## Resultado esperado

Após executar:

```cmd
docker compose up -d --build
```

E iniciar o Worker no Visual Studio, o fluxo esperado é:

```text
1. Abrir http://localhost:5044/swagger
2. Executar POST /pedidos/publicar-fake
3. API publica mensagem no tópico local
4. Worker consome mensagem
5. Breakpoint é atingido
```

---

## Conclusão

Este projeto permite simular o Google Cloud Pub/Sub localmente com Docker, mantendo a API em container e o Worker rodando em debug no Visual Studio.

Ele é útil para:

```text
- desenvolver consumidores Pub/Sub
- debugar workers localmente
- validar contratos de mensagem
- testar fluxo API -> tópico -> worker
- reduzir dependência de credenciais e ambientes GCP durante análise local
```

Em projetos reais com Terraform, o Terraform permanece responsável pela infraestrutura oficial em GCP, enquanto o `PubSubSeeder` serve apenas para preparar o ambiente local no Pub/Sub Emulator.

---

## Estrutura para o Console APP

```text
PubSubDockerDemo
├── docker-compose.yml
├── PubSubDockerDemo.sln
├── scripts
│   ├── 01-start-emulator.ps1 / .cmd
│   ├── 02-seed.ps1 / .cmd
│   ├── 03-worker.ps1 / .cmd
│   ├── 04-publish.ps1 / .cmd
│   └── stop-emulator.ps1 / .cmd
└── src
    └── PubSubDockerDemo.Console
        ├── Program.cs
        ├── PubSubSeeder.cs
        ├── LocalPublisher.cs
        ├── WorkerConsumer.cs
        ├── PubSubClientFactory.cs
        ├── PubSubOptions.cs
        ├── PedidoCriadoEvent.cs
        ├── appsettings.json
        └── Properties/launchSettings.json
```

## Pré-requisitos

- Docker Desktop ou Rancher Desktop com Docker CLI funcionando.
- .NET SDK 8 instalado.
- Visual Studio 2022.

Não precisa de credencial da GCP.

## Como rodar pelo PowerShell

Na raiz do projeto:

```powershell
.\scripts\01-start-emulator.ps1
.\scripts\02-seed.ps1
.\scripts\03-worker.ps1
```

Em outro terminal:

```powershell
.\scripts\04-publish.ps1
```

## Como rodar pelo CMD

Na raiz do projeto:

```cmd
scripts\01-start-emulator.cmd
scripts\02-seed.cmd
scripts\03-worker.cmd
```

Em outro terminal:

```cmd
scripts\04-publish.cmd
```

## Como rodar pelo Visual Studio 2022

1. Abra `PubSubDockerDemo.sln`.
2. Defina o projeto `PubSubDockerDemo.Console` como startup project.
3. Suba o emulator com Docker:

```powershell
docker compose up -d
```

4. Execute o perfil `1 - Seed PubSub Local`.
5. Execute o perfil `2 - Worker Debug Local`.
6. Coloque breakpoint no arquivo `WorkerConsumer.cs`, método `HandleMessageAsync`.
7. Em outra janela do Visual Studio, terminal ou CMD, publique uma mensagem com:

```powershell
dotnet run --project .\src\PubSubDockerDemo.Console\PubSubDockerDemo.Console.csproj -- publish
```

## Configuração local

Arquivo `appsettings.json`:

```json
{
  "PubSub": {
    "ProjectId": "local-project",
    "TopicId": "pedido-criado-topic",
    "SubscriptionId": "pedido-criado-worker-sub",
    "UseEmulator": true,
    "EmulatorHost": "localhost:8085",
    "AckDeadlineSeconds": 60
  }
}
```

## Comandos disponíveis

```bash
dotnet run --project src/PubSubDockerDemo.Console -- seed
dotnet run --project src/PubSubDockerDemo.Console -- worker
dotnet run --project src/PubSubDockerDemo.Console -- publish
```

### seed

Cria no Pub/Sub Emulator:

- tópico `pedido-criado-topic`
- subscription `pedido-criado-worker-sub`

### worker

Inicia o consumidor local.

Ele escuta a subscription configurada e processa mensagens no método:

```csharp
HandleMessageAsync(PubsubMessage message, CancellationToken cancellationToken)
```

Esse é o principal ponto para colocar breakpoint.

### publish

Publica uma mensagem fake do tipo `PedidoCriadoEvent` no tópico local.

## Segurança contra produção

O projeto usa `EmulatorDetection.EmulatorOnly` quando `UseEmulator = true`.

Isso é proposital: se o emulator não estiver disponível, a aplicação quebra em vez de tentar conectar no Pub/Sub real.

## Parar ambiente

```powershell
.\scripts\stop-emulator.ps1
```

ou:

```cmd
scripts\stop-emulator.cmd
```
