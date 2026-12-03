
# Build stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build

WORKDIR /src

COPY NotificationService.csproj ./
RUN dotnet restore NotificationService.csproj

COPY . .

RUN dotnet publish NotificationService.csproj \
    --configuration Release \
    --output /app/publish \
    --no-restore

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime

WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8083
ENV ASPNETCORE_HTTP_PORTS=8083
ENV DOTNET_EnableDiagnostics=0

COPY --from=build /app/publish .

EXPOSE 8083

USER app

ENTRYPOINT ["dotnet", "NotificationService.dll"]
