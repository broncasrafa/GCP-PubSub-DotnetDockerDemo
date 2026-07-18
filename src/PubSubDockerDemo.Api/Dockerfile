FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["src/PubSubDockerDemo.Api/PubSubDockerDemo.Api.csproj", "src/PubSubDockerDemo.Api/"]
COPY ["src/PubSubDockerDemo.PubSub/PubSubDockerDemo.PubSub.csproj", "src/PubSubDockerDemo.PubSub/"]

RUN dotnet restore "src/PubSubDockerDemo.Api/PubSubDockerDemo.Api.csproj"

COPY . .

RUN dotnet publish "src/PubSubDockerDemo.Api/PubSubDockerDemo.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "PubSubDockerDemo.Api.dll"]