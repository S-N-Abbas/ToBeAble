# 2 B Able School Management System

Initial project foundation for the LAN-based school office application.

## Solution layout

- `src/TwoBAble.Web` — ASP.NET Core Razor Pages, application shell, and sign-in UI.
- `src/TwoBAble.Core` — domain rules and shared school concepts.
- `src/TwoBAble.Data` — Entity Framework Core, PostgreSQL, and Identity persistence.

The web application is the only deployable application. Core and Data are class libraries referenced by the web project; this is a modular monolith, not a collection of separately deployed services.

## Requirements

- .NET 10 SDK
- PostgreSQL database server

## Configure a development database

Create a PostgreSQL database and application account for local development. Do not commit a real password or production connection string. From the repository root, set a development secret for the web project:

```powershell
dotnet user-secrets --project src/TwoBAble.Web init
dotnet user-secrets --project src/TwoBAble.Web set "ConnectionStrings:SchoolDatabase" "Host=localhost;Port=5432;Database=twobable_school;Username=twobable_app;Password=YOUR_LOCAL_PASSWORD"
```

Install the EF CLI and design package, create/apply the first migration, then create the initial Admin account from an interactive terminal:

```powershell
dotnet restore TwoBAble.sln
dotnet tool install --global dotnet-ef --version 10.0.14
dotnet add src/TwoBAble.Data package Microsoft.EntityFrameworkCore.Design --version 10.0.14
dotnet ef migrations add InitialSchoolSchema --project src/TwoBAble.Data --startup-project src/TwoBAble.Web --output-dir Persistence/Migrations
dotnet ef database update --project src/TwoBAble.Data --startup-project src/TwoBAble.Web
dotnet run --project src/TwoBAble.Web -- --setup-admin
```

The Admin setup command runs only while the Identity user store is empty. It asks for the Admin email and a password without echoing the password. The web UI does not allow public self-registration. After setup, launch the web app normally:

```powershell
dotnet run --project src/TwoBAble.Web
```

The project is a foundation, not a production-ready school system. The student/contact model is ready for the initial Identity and school-data migration. Admission screens, student search, Admin/Clerk account management, record auditing, and deployment hardening remain to be implemented. Never expose this development server directly to the public internet.

## LAN deployment direction

For office use, the web project will run on one designated host computer and office devices will connect to that host over the school LAN. Before real student data is entered, configure HTTPS for the LAN hostname, restrict inbound access to the school network, use a dedicated database account, and set up a separate scheduled backup with a tested restore procedure. Development launch settings currently target the local machine only.
