# TaskMate — Project Requirements, Modules & Setup Commands

> TaskMate is an **ASP.NET Core 10 + Vite/JavaScript** project, so dependencies are managed by **NuGet** (`dotnet`) and **npm** (Node.js).

## 1. System Prerequisites

- .NET SDK 10.0+
- Node.js 24+ (includes npm)
- SQL Server or SQL Server LocalDB (`MSSQLLocalDB`)
- Docker Engine + Docker Compose v2 (optional, for container deployment)

## 2. Backend NuGet Modules (`backend/TaskMate.Api/TaskMate.Api.csproj`)

- `Microsoft.AspNetCore.Authentication.Google == 10.0.13`
- `Microsoft.AspNetCore.Authentication.JwtBearer == 10.0.13`
- `Microsoft.AspNetCore.Identity.EntityFrameworkCore == 10.0.13`
- `Microsoft.EntityFrameworkCore.Design == 10.0.13`
- `Microsoft.EntityFrameworkCore.SqlServer == 10.0.13`

## 3. Test NuGet Modules (`backend/TaskMate.Tests/TaskMate.Tests.csproj`)

- `Microsoft.EntityFrameworkCore.Sqlite == 10.0.13`

## 4. .NET Global / Local CLI Tools

- `dotnet-ef == 10.0.13`

## 5. Frontend npm Modules (`frontend/package.json`)

- `vite == latest`

## 6. One-Shot Install Commands (Run from repository root)

**Windows PowerShell:**

```powershell
dotnet restore TaskMate.slnx; dotnet tool install --global dotnet-ef --version 10.0.13; npm install --prefix frontend; npm run build --prefix frontend
```

**Linux / macOS Bash:**

```bash
dotnet restore TaskMate.slnx && dotnet tool install --global dotnet-ef --version 10.0.13 && npm install --prefix frontend && npm run build --prefix frontend
```

**Apply SQL Server Migrations:**

```bash
dotnet ef database update --project backend/TaskMate.Api/TaskMate.Api.csproj
```
