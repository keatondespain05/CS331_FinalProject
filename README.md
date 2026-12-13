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

## Password strength and AI feedback

Registration now shows a live password strength estimate and practical tips below
the existing password field, using native browser controls and the original page
formatting. Local zxcvbn analysis recognizes common passwords, repetition,
keyboard walks, and account details. Estimates are advisory and do not guarantee
security or check whether a password has appeared in a breach.

Click **Get AI feedback** for an AI assessment and suggestions. AI requests are
optional; registration and local tips work even when AI is not configured or is
unavailable. Only length, the local strength score, and boolean pattern flags
are sent to the API and then to OpenAI. Passwords, password hashes, matched text,
usernames, email addresses, and security answers are never included in those
analysis requests. Account creation still submits credentials to the account API
as before. Analysis results are not saved to the account database.

To enable OpenAI, set your key locally in the PowerShell terminal that will start
the application, then start the application from that same terminal:

```powershell
$env:OPENAI_API_KEY = 'your-api-key'
powershell -NoProfile -ExecutionPolicy Bypass -File .\Start-App.ps1
```

If the application is already running, stop it before starting it with the new
environment. The default model is `gpt-5.4-mini`; override it with `OPENAI_MODEL` 
if needed. The server limits analysis requests to six per minute per IP address 
and times out slow provider requests. The API key stays on the server.

The API uses the installed .NET runtime (`UseAppHost=false`), so Windows does
not need to launch a generated application executable.

`npm test` also runs local scoring checks and mocked OpenAI service checks for
privacy, malformed responses, refusals, timeouts, and missing configuration.
These tests do not use a real API key or incur API charges. Browser verification
also covers unchanged page formatting, stale responses, signup, and fallback
behavior. A live OpenAI response still needs your configured key.

References: [OpenAI API quickstart](https://developers.openai.com/api/docs/quickstart),
[Structured outputs](https://developers.openai.com/api/docs/guides/structured-outputs),
[zxcvbn](https://github.com/dropbox/zxcvbn), and
[NIST password guidance](https://www.nist.gov/cybersecurity-and-privacy/how-do-i-create-good-password).
