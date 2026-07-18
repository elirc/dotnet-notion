# NetNotion

NetNotion is a Notion-style collaborative docs/wiki app built with .NET 8 Web API, EF Core, PostgreSQL, React, TypeScript, Vite, and TanStack Query.

## What is included

- Clean architecture backend: `Api -> Application -> Domain -> Infrastructure`
- CQRS-lite with MediatR and FluentValidation
- JWT bearer auth with refresh tokens
- PostgreSQL EF Core code-first model with JSONB block content and `xmin` concurrency
- Workspace/page-tree APIs, recursive block data, autosave batch block mutation endpoint
- Page permissions with workspace role inheritance and explicit page overrides
- Comments, notifications, search hooks, trash/restore, snapshots, restore-to-version
- React editor shell with page tree, recursive block rendering, search, autosave status, comments, and history panel
- Docker Compose for PostgreSQL and Redis
- Unit, integration, and E2E test projects
- GitHub Actions CI for backend and frontend

## Local setup

Prerequisites:

- .NET 8 SDK or newer
- Node.js 22 or newer
- Docker Desktop

Start infrastructure:

```powershell
docker compose up -d
```

Run the API:

```powershell
dotnet restore
dotnet run --project src/NetNotion.Api
```

Run the client:

```powershell
cd client
npm install
npm run dev
```

Open `http://localhost:5173`. Seed data creates:

- Email: `demo@netnotion.local`
- Password: `Password123!`

## Useful commands

```powershell
dotnet test
dotnet ef migrations add <Name> --project src/NetNotion.Infrastructure --startup-project src/NetNotion.Api
dotnet ef database update --project src/NetNotion.Infrastructure --startup-project src/NetNotion.Api
cd client; npm run build
```

## API

Swagger is available at `/swagger` in development. All JSON endpoints are versioned under `/api/v1/`.

Core endpoints:

- `POST /api/v1/auth/register`
- `POST /api/v1/auth/login`
- `GET /api/v1/workspaces`
- `GET /api/v1/workspaces/{workspaceId}/tree`
- `POST /api/v1/pages`
- `GET /api/v1/pages/{pageId}`
- `POST /api/v1/blocks/batch`
- `GET /api/v1/comments/page/{pageId}`
- `GET /api/v1/search`
- `GET /api/v1/pages/{pageId}/versions`

## Notes

This repo intentionally does not include the stretch features yet. See [docs/stretch-considerations.md](docs/stretch-considerations.md) for how real-time presence, templates, and export could be added and what would have changed if they were planned from day one.
