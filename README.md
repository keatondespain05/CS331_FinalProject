# Password Authentication Lab

This application uses an ASP.NET Core API for account creation, login, password resets, and a simple account-linked clicker game. The Node.js server serves the static frontend.

## Requirements

- Node.js 22
- .NET 10 SDK

## Run the application

1. Start the C# API in a terminal:

   ```powershell
   cd CS331_FinalProject
   dotnet run --launch-profile http
   ```

   The API listens at `http://localhost:5059`.

2. In a second terminal, start the frontend:

   ```powershell
   npm ci
   npm start
   ```

3. Open `http://localhost:3310`.

The API creates its SQLite database (`users.db`) on first startup.
## Windows launcher

From the repository folder, run:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Start-App.ps1
```

The launcher selects Node.js 22 from `%LOCALAPPDATA%\Programs\NodeJS22`,
installs frontend dependencies if needed, and runs both servers. Open
http://localhost:3310 once the API is listening. Press Ctrl+C to stop.
The `global.json` file selects the installed .NET 10 SDK.

After changing PATH, reopen your terminal or editor to refresh its environment.
If another Node.js version takes precedence on the system PATH, use this launcher.

## Clicker game

Log in to play. Click Me earns one point initially. Auto Clicker starts at
10 points and adds one point per second; God Click starts at 50 points and adds
ten points per click. Each purchase raises that upgrade's next price by 15%,
rounded up.

Scores, upgrade counts, and passive earnings are saved to the logged-in account
in `CS331_FinalProject/users.db`. Auto clickers also earn while you are away.
Logging out or switching accounts does not reset progress. Existing account
databases are upgraded automatically without deleting accounts.

The API uses an HTTP-only login cookie and chooses the account from that session.
Game requests do not accept a username or a client-provided score.

## Verify the game

With Node.js 22 and .NET 10 available, run from the repository folder:

```powershell
dotnet build CS331_FinalProject/CS331_FinalProject.csproj
npm test
```

The integration tests use a temporary SQLite database and a separate local port.
They cover login requirements, account isolation, concurrent clicks, upgrade
costs/effects, passive earnings, logout, password reset, server restarts, and
upgrading an existing account database. They do not modify your real accounts.
