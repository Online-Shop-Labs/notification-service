
# CartNova Notification Service

A .NET 8 Worker Service with ASP.NET Core REST APIs for managing CartNova customer notifications.

## Technology Stack

- .NET 8
- C#
- ASP.NET Core Web API
- Background Worker Service
- NUnit
- Docker
- Jenkins
- SonarQube
- Trivy
- AWS ECR
- Kubernetes
- Helm

## Features

- Create customer notifications
- Retrieve all notifications
- Retrieve notifications by ID
- Retrieve notifications by customer
- Update notification status
- Track notification channels
- Track notification failures
- Health endpoint
- Background worker monitoring

## Notification Channels

- Email
- SMS
- Push

## Notification Statuses

- Pending
- Processing
- Sent
- Failed

## API Endpoints

| Method | Endpoint | Description |
|---|---|---|
| GET | /health | Health check |
| POST | /api/notifications | Create notification |
| GET | /api/notifications | List notifications |
| GET | /api/notifications/{id} | Get notification |
| GET | /api/notifications/customer/{customerId} | Get customer notifications |
| PATCH | /api/notifications/{id}/status | Update notification status |

## Run Locally

Install the .NET 8 SDK.

Build:

```bash
dotnet restore NotificationService.csproj
dotnet build NotificationService.csproj
```

Run tests:

```bash
dotnet test tests/NotificationService.Tests/NotificationService.Tests.csproj
```

Run application:

```bash
dotnet run --project NotificationService.csproj --urls http://localhost:8083
```

Health endpoint:

```bash
curl http://localhost:8083/health
```

## Docker

Build:

```bash
docker build -t cartnova/notification-service:local .
```

Run:

```bash
docker run -d \
  --name notification-service \
  -p 8083:8083 \
  cartnova/notification-service:local
```

Test:

```bash
curl http://localhost:8083/health
```

## CI/CD

The planned Jenkins pipeline includes:

1. GitHub checkout
2. .NET restore and build
3. NUnit unit tests
4. SonarQube analysis
5. Quality Gate
6. Trivy filesystem scan
7. Docker image build
8. Trivy image scan
9. AWS ECR image push
10. Kubernetes deployment using Helm
11. Deployment verification

## Kubernetes

The Notification Service will be deployed into the CartNova development namespace.

Application port: `8083`

API base path: `/api/notifications`

## Current Implementation Limitations

- Notification records are stored in memory.
- Records are lost when the application restarts.
- Email, SMS, and push delivery are not connected to external providers.
- The background worker currently provides service monitoring rather than actual message delivery.

This is an initial demonstration implementation. Persistent storage and real notification-provider integrations can be added later.
