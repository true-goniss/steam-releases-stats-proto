# SteamReleaseTracker/Dockerfile
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["SteamReleaseTracker/SteamReleaseTracker.csproj", "SteamReleaseTracker/"]
COPY ["SteamParser/SteamParser.csproj", "SteamParser/"]
RUN dotnet restore "SteamReleaseTracker/SteamReleaseTracker.csproj"

COPY . .
WORKDIR "/src/SteamReleaseTracker"
RUN dotnet build "SteamReleaseTracker.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "SteamReleaseTracker.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=publish /app/publish .

# curl для healthcheck
RUN apt-get update && apt-get install -y curl && rm -rf /var/lib/apt/lists/*

EXPOSE 8080
ENTRYPOINT ["dotnet", "SteamReleaseTracker.dll"]