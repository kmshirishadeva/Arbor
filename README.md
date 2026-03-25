# Arbor

Arbor is an ASP.NET Core MVC application for managing a recursive parent-child hierarchy of items.

## Features

- Basic login (hardcoded demo user)
- Items CRUD (Create, Read, Update, Delete)
- Search items by name
- Process Item: create multiple children under one parent in a single request
- Business validation: total child weight must not exceed parent weight
- Tree View: recursively renders the full hierarchy

## Tech Stack

- ASP.NET Core MVC (.NET 10)
- C#
- Entity Framework Core (Code First)
- SQL Server
- Bootstrap 5

## Setup

1. Install prerequisites
   - .NET SDK: https://dotnet.microsoft.com/download
   - SQL Server (e.g., local `localhost\SQLEXPRESS`)

2. Configure SQL Server connection string
   - Update `appsettings.json`:
     - `ConnectionStrings:DefaultConnection`

3. Create/Update database schema
   - If `dotnet ef` is not available, install it:
     - `dotnet tool install --global dotnet-ef`
   - Migrations are included. Run:
     - `dotnet ef database update`

   Optionally, you can create the schema using `database.sql`:
   - Execute `database.sql` in SQL Server Management Studio.

4. Run the project
   - `dotnet run`

## Demo Login

- Email: `admin@arbor.local`
- Password: `Arbor@123`

## Tree View Note

If there are no root items (`ParentId IS NULL`), the app seeds a default root automatically on startup so the Tree View won’t be empty.

