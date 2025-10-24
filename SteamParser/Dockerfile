# SteamParser/Dockerfile
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["SteamParser/SteamParser.csproj", "SteamParser/"]
RUN dotnet restore "SteamParser/SteamParser.csproj"

COPY . .
WORKDIR "/src/SteamParser"
RUN dotnet build "SteamParser.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "SteamParser.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=publish /app/publish .

# Копируем папку cache напрямую
COPY --from=build /src/SteamParser/Data/cache ./cache

EXPOSE 8081
ENTRYPOINT ["dotnet", "SteamParser.dll"]