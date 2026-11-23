# Wayfare

Corporate Travel & Expense Management System.

## Stack
- ASP.NET Core Web API (.NET 10), EF Core 10, SQL Server
- ASP.NET Identity + JWT
- Angular 21 (standalone, signals, SPA)
- xUnit + Moq

## Structure
- `src/Wayfare.Api`      controllers, middleware, Program.cs
- `src/Wayfare.Business` services, DTOs, constants, interfaces, exceptions
- `src/Wayfare.Data`     entities, DbContext, repositories, migrations
- `tests/Wayfare.Tests`  unit tests
- `client/wayfare-web`   Angular app (added in Stage 9)

Dependency direction: Api -> Business -> Data.

## Status
Stage 1: scaffold complete.