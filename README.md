# PubSubDockerDemo

Projeto de demonstração para simular o **Google Cloud Pub/Sub** localmente usando **Docker Compose**, **Pub/Sub Emulator**, **Minimal API** e **Worker Console em .NET 10**.

O objetivo é permitir o desenvolvimento e debug local de consumidores Pub/Sub sem depender de credenciais GCP, tópicos reais, subscriptions reais ou permissões locais na cloud.

---

---

# Modos de execução: Pull e Push

Este projeto suporta dois modelos de consumo do Pub/Sub:

```text
Pull:
    O Worker busca mensagens na subscription.

Push:
    O Pub/Sub chama um endpoint HTTP da API.
```

---

## Diferença entre Pull e Push
### Pull
No modelo pull, o consumidor é o projeto:
```text 
No modelo pull, o consumidor é o projeto:
```
O Worker usa `SubscriberClient` para buscar mensagens na subscription.
Fluxo:
```text
API
  -> publica no tópico pull
      -> Pub/Sub Emulator
          -> Worker busca a mensagem
              -> breakpoint no Worker
```
Exemplo:
```text
Topic:
    pedido-criado-topic

Subscription:
    pedido-criado-worker-sub

Consumer:
    PubSubDockerDemo.Worker
```

---
### Push
No modelo push, o consumidor é um endpoint HTTP da API.

O Pub/Sub entrega a mensagem fazendo um `POST` no endpoint configurado na push subscription.

Fluxo:
```text
API
  -> publica no tópico push
      -> Pub/Sub Emulator
          -> Push Subscription
              -> POST /pubsub-push/pedidos/criados
                  -> breakpoint na API
```
Exemplo
```text
Topic:
    pedido-criado-push-topic

Push Subscription:
    pedido-criado-push-sub

Push Endpoint:
    /pubsub-push/pedidos/criados

Consumer:
    PubSubDockerDemo.Api
```

---

## Endpoints para Pull
Os endpoints do modo pull publicam no tópico usado pelo Worker.

### Publicar mensagem customizada no tópico pull
```http
POST /pedidos/publicar
```
Body:
```json
{
  "pedidoId": "11111111-1111-1111-1111-111111111111",
  "clienteId": "22222222-2222-2222-2222-222222222222",
  "valor": 250.75,
  "origem": "swagger-api-pull"
}
```
### Publicar mensagem fake no tópico pull
```http
POST /pedidos/publicar-fake
```
Esse endpoint publica no tópico:
```text
pedido-criado-topic
```
A mensagem será consumida pela subscription:
```text
pedido-criado-worker-sub
```

E processada pelo projeto:
```text
PubSubDockerDemo.Worker
```
---

## Endpoints para Push
Os endpoints do modo push usam um tópico separado, exclusivo para push.

### Publicar mensagem fake no tópico push
```http
POST /pedidos/publicar-push-fake
```
Esse endpoint publica no tópico:
```text
pedido-criado-push-topic
```
A mensagem será entregue pela push subscription:
```text
pedido-criado-push-sub
```
Para o endpoint consumidor:
```http
POST /pubsub-push/pedidos/criados
```
---

### Endpoint consumidor push
```http
POST /pubsub-push/pedidos/criados
```
Esse endpoint não é chamado manualmente no fluxo normal.

Ele é chamado automaticamente pelo Pub/Sub Emulator quando uma mensagem é publicada no tópico push.

O endpoint recebe um envelope do Pub/Sub, onde o payload real fica em Base64 dentro de:
```json
{
  "message": {
    "data": "..."
  }
}
```
A API precisa:
```text
1. Receber o envelope.
2. Ler message.data.
3. Converter Base64 para JSON.
4. Desserializar para PedidoCriadoEvent.
5. Processar a mensagem.
6. Retornar HTTP 2xx em caso de sucesso.
```
No modelo push, o ACK é definido pela resposta HTTP:
```text
HTTP 2xx:
    Pub/Sub entende como sucesso.

HTTP 4xx/5xx ou timeout:
    Pub/Sub entende como falha e pode tentar entregar novamente.
```
---

## Como rodar o modo Pull
Use este modo quando quiser debugar o projeto:
```text
PubSubDockerDemo.Worker
```

### 1. Subir API e Pub/Sub Emulator no Docker

Na raiz do projeto:
```cmd
docker compose up -d --build
```
Isso sobe:
```text
pubsub-docker-demo-emulator
pubsub-docker-demo-api
```
A API ficará disponível em:
```text
http://localhost:5044/swagger
```
---

### 2. Rodar o Worker pelo Visual Studio

No Visual Studio, defina como Startup Project:
```text
PubSubDockerDemo.Worker
```
Use o profile:
```text
Worker Debug Local
```
O Worker deve apontar para:
```text
127.0.0.1:8085
```
Exemplo de variáveis:
```json
{
  "DOTNET_ENVIRONMENT": "Development",
  "PUBSUB_EMULATOR_HOST": "127.0.0.1:8085",
  "PUBSUB_PROJECT_ID": "local-project",
  "PubSub__UseEmulator": "true",
  "PubSub__ProjectId": "local-project",
  "PubSub__TopicId": "pedido-criado-topic",
  "PubSub__SubscriptionId": "pedido-criado-worker-sub",
  "PubSub__EmulatorHost": "127.0.0.1:8085"
}
```
---

### 3. Colocar breakpoint no Worker
Arquivo:
```text
src/PubSubDockerDemo.Worker/WorkerConsumer.cs
```

Métodos recomendados:
```csharp
HandleMessageAsync(...)
ou
ProcessarPedidoCriadoAsync(...)
```
---

### 4. Publicar mensagem pelo Swagger
Acesse:
```text
http://localhost:5044/swagger
```
Execute:
```http
POST /pedidos/publicar-fake
```
Fluxo esperado:
```text
Swagger
  -> API no Docker
      -> pedido-criado-topic
          -> pedido-criado-worker-sub
              -> Worker local em debug
```
O breakpoint deve cair no Worker.

---

## Como rodar o modo Push
Use este modo quando quiser debugar o endpoint consumidor da API:
```http
POST /api/docker/pubsub/push/pedidos/criados
```
No modo push, o Worker não participa do fluxo.

---

### 1. Subir somente o Pub/Sub Emulator no Docker
Na raiz do projeto:
```cmd
docker compose up -d pubsub-emulator
```
Isso sobe apenas o emulator:
```text
pubsub-docker-demo-emulator
```
---

### 2. Rodar a API pelo Visual Studio

No Visual Studio, defina como Startup Project:
```text
PubSubDockerDemo.Api
```
Use o profile da API.

A API deve rodar localmente em:
```text
http://localhost:5044
```
ou:
```text
https://localhost:7044
```
Para o fluxo push local, prefira HTTP:
```text
http://localhost:5044
```
---

### 3. Configurar o Push Endpoint

Como o Pub/Sub Emulator está dentro do Docker e a API está rodando no host pelo Visual Studio, a push subscription deve apontar para:
```text
http://host.docker.internal:5044/api/docker/pubsub/push/pedidos/criados
```
Exemplo de configuração local:
```json
{
  "PubSub": {
    "UseEmulator": true,
    "ProjectId": "local-project",

    "TopicId": "pedido-criado-topic",
    "SubscriptionId": "pedido-criado-worker-sub",

    "PushTopicId": "pedido-criado-push-topic",
    "PushSubscriptionId": "pedido-criado-push-sub",
    "PushEndpoint": "http://host.docker.internal:5044/api/docker/pubsub/push/pedidos/criados",

    "EmulatorHost": "127.0.0.1:8085"
  }
}
```
---

### 4. Colocar breakpoint na API

Arquivo:
```text
src/PubSubDockerDemo.Api/Program.cs
```
Endpoint:
```csharp
app.MapPost("/pedidos/criados", ...)
```
Coloque o breakpoint dentro desse endpoint.

---

### 5. Publicar mensagem no tópico push

Acesse o Swagger da API local:
```text
http://localhost:5044/swagger
```
Execute:
```http
POST /pedidos/publicar-push-fake
```
Fluxo esperado:
```text
Swagger
  -> API local publica no tópico push
      -> pedido-criado-push-topic
          -> pedido-criado-push-sub
              -> Pub/Sub Emulator faz POST na API
                  -> /pubsub-push/pedidos/criados
                      -> breakpoint na API
```

---

## Resumo dos modos

### Pull
```text
docker compose up -d --build
Visual Studio -> Startup Project: PubSubDockerDemo.Worker
Swagger -> POST /pedidos/publicar-fake
Breakpoint -> WorkerConsumer
```
Uso principal:
```text
Debug de Worker consumidor.
```

---

### Push
```text
docker compose up -d pubsub-emulator
Visual Studio -> Startup Project: PubSubDockerDemo.Api
Swagger -> POST /pedidos/publicar-push-fake
Breakpoint -> /pubsub-push/pedidos/criados
```
Uso principal:
```text
Debug de endpoint consumidor push.
```

---

### Observação importante sobre Docker

Quando a API roda dentro do Docker, ela acessa o emulator por:
```text
pubsub-emulator:8085
```

Quando a API ou Worker rodam no Visual Studio, eles acessam o emulator por:
```text
127.0.0.1:8085
```

Quando o Pub/Sub Emulator no Docker precisa chamar uma API rodando no Visual Studio, ele usa:
```text
host.docker.internal
```

Por isso, no modo push com API local, o endpoint correto é:
```text
http://host.docker.internal:5044/pubsub-push/pedidos/criados
```

---

### Quando usar cada modo

Use Pull quando o consumidor real for um Worker, Console Application ou BackgroundService.
```text
Exemplo:
    API publica evento.
    Worker consome evento.
```

Use Push quando o consumidor real for um endpoint HTTP.
```text
Exemplo:
    API publica evento.
    Pub/Sub chama outro endpoint HTTP.
```

---

### Relação com Terraform

Em ambiente real, o Terraform pode continuar responsável por criar:
```text
- tópicos
- subscriptions pull
- subscriptions push
- IAM
- service accounts
- dead letter topics
- retry policies
```

No ambiente local, o projeto usa seeders para criar os recursos no Pub/Sub Emulator:
```text
PubSubSeeder:
    cria recursos do modo pull.

PubSubPushSeeder:
    cria recursos do modo push.
```

Essa separação é intencional:
```text
Terraform:
    infraestrutura real na GCP.

Seeders locais:
    infraestrutura fake no Pub/Sub Emulator para debug.
```

O importante é manter os nomes locais alinhados com os nomes reais sempre que possível.

Exemplo:
```text
Terraform real:
    faturamento-pedido-criado
    faturamento-pedido-criado-worker-sub
    faturamento-pedido-criado-push-sub

Local emulator:
    mesmos nomes ou nomes equivalentes
```

Isso facilita reproduzir localmente o comportamento dos consumidores sem depender da GCP real.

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
