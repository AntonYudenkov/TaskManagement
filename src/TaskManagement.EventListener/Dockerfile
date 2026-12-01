# Сборка выполняется из корня решения:
#   docker build -f src/TaskManagement.EventListener/Dockerfile .
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY Directory.Build.props Directory.Packages.props ./
COPY src/ src/

RUN dotnet restore src/TaskManagement.EventListener/TaskManagement.EventListener.csproj
RUN dotnet publish src/TaskManagement.EventListener/TaskManagement.EventListener.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
RUN mkdir -p /app/logs && chown -R $APP_UID /app/logs
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "TaskManagement.EventListener.dll"]
