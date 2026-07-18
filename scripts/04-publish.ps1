$env:PUBSUB_EMULATOR_HOST = "localhost:8085"
dotnet run --project .\src\PubSubDockerDemo.Console\PubSubDockerDemo.Console.csproj -- publish
