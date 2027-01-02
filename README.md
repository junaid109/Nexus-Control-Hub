# Nexus Control Hub

**Nexus Control Hub** is an admin panel for Unity multiplayer games, built with **.NET 10** and **PostgreSQL**. It manages remote feature flags and game assets, with more LiveOps tools planned.

## 🚀 Key Features

*   **Admin sign-in**: Every page and the SignalR hub require a signed-in admin.
*   **Remote Configuration**: Feature flags with JSON rules, managed in the UI and polled by Unity clients at `GET /api/config`.
*   **Asset Management**: Upload and download game assets, stored on local disk with SHA-256 hashes.
*   **Dashboard UI**: Operations and server pages, currently showing sample data.

## 🗺️ Roadmap

Planned, not built yet:

*   Live CCU, server and alert data on the dashboard (the SignalR hub is wired up, but nothing publishes to it)
*   Flag rule evaluation by `clientVersion`
*   Asset delivery to game clients, and Azure Blob Storage
*   Azure SignalR Service
*   Player moderation, inventory control and social graph

## 🛠️ Technology Stack

*   **Backend**: .NET 10 (ASP.NET Core MVC / Web API)
*   **Database**: PostgreSQL (Entity Framework Core)
*   **Frontend**: Razor Views + Vanilla CSS ("Glassmorphism" Design)
*   **Real-time**: ASP.NET Core SignalR

## 📦 Getting Started

### Prerequisites

*   .NET 10 SDK
*   PostgreSQL Database

### Installation

1.  Clone the repository:
    ```bash
    git clone https://github.com/junaid109/Nexus-Control-Hub.git
    cd Nexus-Control-Hub
    ```

2.  Configure Database Credentials:
    Secrets are kept in user-secrets (or environment variables), not in `appsettings.json`:
    ```bash
    dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Database=NexusControlDb;Username=postgres;Password=<db-password>" --project NexusControl.Web
    dotnet user-secrets set "Admin:Username" "admin" --project NexusControl.Web
    dotnet user-secrets set "Admin:Password" "<admin-password>" --project NexusControl.Web
    ```
    Optionally set `Unity:ApiKey` to show a project key on the Servers page.

3.  Apply Migrations:
    ```bash
    dotnet ef database update -p NexusControl.Infrastructure -s NexusControl.Web
    ```

4.  Run the Application:
    ```bash
    dotnet run --project NexusControl.Web
    ```

### Tests

```bash
dotnet test NexusControl.Tests
```

The tests use an in-memory database, so they don't need PostgreSQL.

## 📄 License

Code and documentation copyright 2026 Junaid Malik.
For custom solutions or commercial usage permissions, please contact: **junaidmalik.rm@gmail.com**

## 🤝 Contact

**Junaid Malik** - [junaidmalik.rm@gmail.com](mailto:junaidmalik.rm@gmail.com)
