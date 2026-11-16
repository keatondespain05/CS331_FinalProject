# Password Authentication Lab

This application uses an ASP.NET Core API for account creation, login, and password resets. The Node.js server only serves the static frontend.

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