# A2PMessage

A .NET 10 REST API and web dashboard for enqueueing and simulating SMS, email, and push-notification delivery. Message records are stored in PostgreSQL; queued work is held in an in-memory queue.

> **Limitations:** This project is a demonstration, not a production messaging platform. The queue is not durable, so messages still waiting in memory are lost when the application stops. Delivery is simulated; no external SMS, email, or push provider is contacted.

## Features

- REST endpoints for submitting messages, querying their status, and viewing message statistics.
- PostgreSQL message-record storage, initialized automatically at startup.
- In-memory queue with a single hosted processor, bounded concurrency, retries, and dead-letter status.
- Dashboard, pending-message view, and Swagger API documentation.
- Structured console logging with Serilog.

## Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) for local development.
- PostgreSQL 16 or Docker Compose.

## Run with Docker Compose

1. Copy `.env.example` to `.env`.
2. Set `POSTGRES_PASSWORD` in `.env` to a strong local password. For example, `openssl rand -hex 24` generates a password without connection-string delimiters.
3. From the repository root, start the services:

   ```sh
   docker compose up --build
   ```

Compose waits for PostgreSQL to become healthy before starting the API. Open:

- Dashboard: <http://localhost:5000/dashboard/>
- Swagger: <http://localhost:5000/swagger>
- Landing page: <http://localhost:5000/>

Stop the services with `docker compose down`. Add `-v` only if you also intend to remove the PostgreSQL data volume.

## Run locally

Create a PostgreSQL database named `msgqueue`, then configure the connection string before starting the API.

PowerShell:

```powershell
$env:ConnectionStrings__DefaultConnection = "Host=localhost;Database=msgqueue;Username=postgres;Password=your-local-password"
dotnet run --project .\MessagingQueueApp
```

Bash:

```sh
export ConnectionStrings__DefaultConnection="Host=localhost;Database=msgqueue;Username=postgres;Password=your-local-password"
dotnet run --project MessagingQueueApp
```

The application creates the `messages` table on startup. It fails fast with a configuration error if `ConnectionStrings__DefaultConnection` is not set.

## API

| Method | Endpoint | Description |
| --- | --- | --- |
| `POST` | `/api/messages` | Enqueue a message |
| `GET` | `/api/messages/{id}` | Get a message by ID |
| `GET` | `/api/messages/all` | List messages |
| `GET` | `/api/messages/stats` | Count messages by status |
| `GET` | `/api/messages/type-stats` | Count messages by type |
| `GET` | `/api/messages/pending` | List pending messages |
| `POST` | `/api/messages/{id}/status` | Update a message's status |
| `GET` | `/api/metrics` | Get in-memory queue depth |

Message types are `SMS`, `Email`, and `PushNotification` (numeric JSON values `0`, `1`, and `2`). Status updates accept the numeric status and an optional non-negative `retryCount`.

## Tests

The API tests exercise the running application and require a reachable PostgreSQL database. Set `ConnectionStrings__DefaultConnection` as above, then run:

```sh
dotnet test .\MessagingQueueApp.sln
```
