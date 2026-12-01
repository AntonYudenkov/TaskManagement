# Сборка выполняется из корня решения:
#   docker build -f src/TaskManagement.EventConsumer/Dockerfile .
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY Directory.Build.props Directory.Packages.props ./
COPY src/ src/

RUN dotnet restore src/TaskManagement.EventConsumer/TaskManagement.EventConsumer.csproj
RUN dotnet publish src/TaskManagement.EventConsumer/TaskManagement.EventConsumer.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/runtime:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
RUN mkdir -p /app/logs && chown -R $APP_UID /app/logs
USER $APP_UID
ENTRYPOINT ["dotnet", "TaskManagement.EventConsumer.dll"]
