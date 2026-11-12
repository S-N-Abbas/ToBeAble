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

Then restore and launch:

```powershell
dotnet restore TwoBAble.sln
dotnet run --project src/TwoBAble.Web
```

The first-run project is a foundation, not a production-ready school system. No school data tables, admin account, or migration have been created yet. The next implementation step is to define student/admission data, add the first migration, and establish a secure first-Admin provisioning flow. Never expose this development server directly to the public internet.

## LAN deployment direction

For office use, the web project will run on one designated host computer and office devices will connect to that host over the school LAN. Before real student data is entered, configure HTTPS for the LAN hostname, restrict inbound access to the school network, use a dedicated database account, and set up a separate scheduled backup with a tested restore procedure. Development launch settings currently target the local machine only.
