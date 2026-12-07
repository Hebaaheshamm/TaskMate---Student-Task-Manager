# TaskMate — Student Task Manager

TaskMate is a full-stack student task and academic planner. Register an account (with email verification or Google Sign-In), manage courses, assignments, exams, weekly class schedules, Pomodoro focus sessions, and receive automatic email deadline reminders.

It uses an **ASP.NET Core 10 Web API**, **EF Core 10**, **SQL Server (LocalDB / SQL Server)**, **JWT Bearer Authentication**, and a **vanilla JavaScript** frontend bundled with **Vite**.

## Features

- **Authentication & Security:** Six-digit email verification before account creation, optional Google Sign-In (`OAuth 2.0`), salted password hashing (`IPasswordHasher<User>`), JWT-protected user-scoped endpoints, per-IP auth rate limiting, security headers (`CSP`, `X-Frame-Options`, `HSTS`), and production JWT secret checks.
- **Tasks & Subtasks:** Create, edit, complete, and delete tasks with start/due dates, deadline time, priority, status, category, estimated duration, notes, URL/file attachments, and subtasks with automatic completion progress.
- **Courses & Grades:** Organize tasks by course with custom colors, completion progress, and expected/actual grade tracking.
- **Dashboard & Analytics:** Live totals for all tasks, completed tasks, today's tasks, overdue tasks (date & time aware), incomplete tasks by priority, 7-day Weekly Activity chart, weekly goals, study streak, and achievement badges.
- **Calendar & Weekly Schedule:** Month, Week, and Day calendar views plus a 7-day Weekly Schedule with drag-and-drop and class/task quick-add.
- **Pomodoro Focus & Exam Mode:** Built-in Pomodoro timer linked to tasks and a dedicated exam countdown view.
- **Automatic Email & Browser Reminders:** Background service (`TaskEmailReminderService`) checks upcoming and overdue tasks and sends HTML reminder emails automatically, with an enable/disable toggle in Settings and browser notification support.
- **Bilingual & Themed UI:** Full English & Arabic (`RTL`) support with Light and Dark modes.

## Requirements

- .NET SDK 10.0 or later.
- SQL Server / SQL Server LocalDB (default local connection string uses `(localdb)\MSSQLLocalDB`).
- Node.js 24 or later for the Vite frontend.
- Docker Engine with Docker Compose v2 (optional, for container deployment).

For exact package versions and one-shot setup commands, see [`docs/SETUP.md`](docs/SETUP.md).

## Run locally

From two terminals in the repository root:

```powershell
dotnet restore backend/TaskMate.Api/TaskMate.Api.csproj
dotnet run --project backend/TaskMate.Api/TaskMate.Api.csproj
```

Then start the frontend development server:

```powershell
npm install --prefix frontend
npm run dev --prefix frontend
```

Open **http://localhost:5173** (the Vite server forwards `/api` requests to the API), or build the frontend into `backend/TaskMate.Api/wwwroot` and open the API URL directly:

```powershell
npm run build --prefix frontend
```

The development JWT signing key in `appsettings.json` is for local use only. Production startup refuses to use it. Set a unique key of at least 32 bytes before starting in Production:

```powershell
$env:Authentication__Jwt__SigningKey = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(48))
$env:ASPNETCORE_ENVIRONMENT = "Production"
$env:ASPNETCORE_URLS = "http://localhost:8080"
dotnet run --no-launch-profile --project backend/TaskMate.Api/TaskMate.Api.csproj
```

For bash:

```bash
export Authentication__Jwt__SigningKey="$(openssl rand -base64 48)"
export ASPNETCORE_ENVIRONMENT=Production
export ASPNETCORE_URLS=http://localhost:8080
dotnet run --no-launch-profile --project backend/TaskMate.Api/TaskMate.Api.csproj
```

## Database migrations

`Database:ApplyMigrationsOnStartup` is `false` by default in `appsettings.json` (set it to `true` to apply migrations automatically on startup). To apply EF Core migrations manually:

```powershell
dotnet tool install --global dotnet-ef --version 10.0.13
dotnet ef database update --project backend/TaskMate.Api/TaskMate.Api.csproj
```

## API overview

All JSON properties use camel case. Task statuses are `ToDo`, `InProgress`, and `Completed`; priorities are `Low`, `Medium`, and `High`; categories are `Assignment`, `Exam`, `Project`, and `Personal`. Dates use `yyyy-MM-dd`.

| Method | Route | Auth | Purpose |
|---|---|---|---|
| `GET` | `/api/health` | No | Liveness response |
| `POST` | `/api/auth/register` | No | Send a six-digit email-verification code |
| `POST` | `/api/auth/verify-email` | No | Verify code, create account, return bearer token |
| `POST` | `/api/auth/resend-verification` | No | Send a fresh six-digit verification code |
| `POST` | `/api/auth/login` | No | Sign in and return a bearer token |
| `GET` | `/api/auth/me` | Yes | Return the signed-in profile |
| `GET` | `/api/dashboard?today=yyyy-MM-dd` | Yes | Summary counts, weekly activity, course stats, weekly goal |
| `GET` / `POST` | `/api/tasks` | Yes | List tasks (filters, sorting, pagination) or create a task |
| `GET` / `PUT` / `DELETE` | `/api/tasks/{id}` | Yes | Read, update, or delete an owned task |
| `POST` / `PUT` / `DELETE` | `/api/tasks/{id}/subtasks` | Yes | Manage task subtasks |
| `GET` / `POST` / `PUT` / `DELETE` | `/api/courses` | Yes | Manage courses |
| `GET` / `POST` / `PUT` / `DELETE` | `/api/schedule` | Yes | Manage weekly schedule items |
| `GET` / `PUT` | `/api/weekly-goals` | Yes | Read or set weekly task goals |
| `GET` | `/api/reminders` | Yes | List due and overdue task reminders |
| `GET` / `PUT` | `/api/reminders/email-preferences` | Yes | Read or toggle automatic email deadline reminders |
| `POST` | `/api/reminders/send-email` | Yes | Trigger a reminder email for the current user |

Send the bearer token in `Authorization: Bearer <token>` for protected routes. Validation errors use ASP.NET Core Problem Details responses.

## Configuration

| Setting | Default | Notes |
|---|---|---|
| `ConnectionStrings__DefaultConnection` | `Server=(localdb)\MSSQLLocalDB;Database=TaskMate;...` | SQL Server connection string |
| `Database__ApplyMigrationsOnStartup` | `false` | Apply EF Core migrations automatically on startup |
| `Authentication__Jwt__SigningKey` | Local development key | Production requires a unique secret of at least 32 bytes |
| `Authentication__Jwt__Issuer` | `TaskMate` | Token issuer |
| `Authentication__Jwt__Audience` | `TaskMate.Web` | Token audience |
| `Authentication__Jwt__AccessTokenMinutes` | `720` | Must be between 5 and 1440 minutes |
| `Authentication__Google__ClientId` / `ClientSecret` | Unset | Optional Google Sign-In OAuth credentials |
| `Email__Host` | Unset | SMTP host, e.g. `smtp.gmail.com` |
| `Email__Port` | `587` | SMTP port |
| `Email__Username` / `Email__Password` | Unset | SMTP login; use an app password, never your normal password |
| `Email__FromAddress` | Unset | Sender email address |
| `ForwardedHeaders__KnownProxies__0` | Unset | Optional trusted proxy IP for client IP and HTTPS scheme |
| `AllowedHosts` | `*` | Set this to your production host names |

## Email verification & reminder setup

Verification codes and automatic deadline reminder emails share the `Email` SMTP configuration. Keep secrets out of `appsettings.json` by placing them in `backend/TaskMate.Api/appsettings.Local.json` (already gitignored and loaded automatically) or environment variables:

```powershell
$env:Email__Host = "smtp.gmail.com"
$env:Email__Port = "587"
$env:Email__Username = "your-address@gmail.com"
$env:Email__Password = "your-gmail-app-password"
$env:Email__FromAddress = "your-address@gmail.com"
```

When `Email:Host` and `Email:FromAddress` are unset, TaskMate uses `DevelopmentEmailSender` and logs verification codes and reminder summaries to the server console.

## Project structure

```text
TaskMate/
├── backend/
│   ├── TaskMate.Api/
│   │   ├── Contracts/        # Request, response, and query DTOs
│   │   ├── Controllers/      # Auth, tasks, courses, schedule, goals, dashboard, reminders
│   │   ├── Data/             # EF Core DbContext, design-time factory, migrations
│   │   ├── Domain/           # User, TaskItem, Subtask, Course, WeeklyScheduleItem, WeeklyGoal
│   │   ├── Repositories/     # SQL Server data access repositories
│   │   ├── Services/         # Auth, JWT, task logic, SMTP & background email reminder service
│   │   ├── appsettings.json
│   │   └── TaskMate.Api.csproj
│   └── TaskMate.Tests/       # Backend integration & API tests
├── frontend/                 # Vanilla JavaScript + Vite browser UI
│   ├── src/
│   │   ├── styles/           # Theme and feature stylesheets (theme.css, features.css)
│   │   └── main.js           # Application logic & views
│   ├── index.html
│   ├── package.json
│   └── vite.config.js
├── database/                 # SQL setup scripts
├── docs/                     # Setup & dependency documentation (SETUP.md)
├── scripts/                  # Local run & import helpers
├── tools/                    # Utility tools (SqliteToSqlServerImporter)
├── Dockerfile
├── compose.yaml
├── TaskMate.slnx
└── README.md
```

## License

No license has been selected for this repository yet. Add one before redistributing the project.
