# 🚍 APSRTC Duty Management Portal

### Secure full stack application (ASP.NET Core · React · PostgreSQL · Redis)

<p align="center">
  <img src="https://img.shields.io/badge/Backend-ASP.NET%20Core-512BD4?logo=dotnet&logoColor=white" alt="Backend ASP.NET Core"/>
  <img src="https://img.shields.io/badge/Frontend-React-61DAFB?logo=react&logoColor=black" alt="Frontend React"/>
  <img src="https://img.shields.io/badge/Database-PostgreSQL-316192?logo=postgresql&logoColor=white" alt="Database PostgreSQL"/>
  <img src="https://img.shields.io/badge/Cache-Redis-DC382D?logo=redis&logoColor=white" alt="Cache Redis"/>
  <img src="https://img.shields.io/badge/Security-JWT-orange" alt="Security JWT"/>
  <img src="https://img.shields.io/badge/Build-.NET-512BD4?logo=dotnet&logoColor=white" alt="Build .NET"/>
  <img src="https://img.shields.io/badge/Styled%20With-Tailwind%20CSS-38B2AC?logo=tailwind-css&logoColor=white" alt="Styled with Tailwind CSS"/>
  <img src="https://img.shields.io/badge/Docker-Enabled-2496ED?logo=docker&logoColor=white" alt="Docker enabled"/>
  <img src="https://img.shields.io/badge/License-MIT-green.svg" alt="License MIT"/>
  <a href="https://github.com/krishnakoushik225/APSRTC-Duty-Management-Portal/actions/workflows/ci.yml"><img src="https://github.com/krishnakoushik225/APSRTC-Duty-Management-Portal/actions/workflows/ci.yml/badge.svg" alt="CI status"/></a>
</p>

Internal duty-assignment and leave-management portal for APSRTC operations. The product pairs a **React** single-page application with an **ASP.NET Core** API backed by **PostgreSQL** and **Redis**, with **JWT** authentication, optional **SMTP** for password recovery, and **BCrypt** password hashing.

---

## Table of contents

- [Product experience](#product-experience)
- [Tech stack](#tech-stack)
- [Architecture](#architecture)
  - [System context](#system-context-who-talks-to-whom)
  - [Runtime request flow](#runtime-request-flow)
  - [Backend module design](#backend-module-design)
- [Repository layout](#repository-layout)
- [API overview](#api-overview)
- [Prerequisites](#prerequisites)
- [Compatibility matrix](#compatibility-matrix)
- [Quick start](#quick-start)
- [Configuration reference](#configuration-reference)
- [Security and data handling](#security-and-data-handling)
- [Runtime limits and observability](#runtime-limits-and-observability)
- [Database migrations](#database-migrations)
- [Running tests](#running-tests)
- [Operational endpoints](#operational-endpoints)
- [Production deployment notes](#production-deployment-notes)
- [Troubleshooting](#troubleshooting)
- [Contributing](#contributing)
- [Project governance](#project-governance)
- [License](#license)

---

## Product experience

Screenshots below cover sign-in, registration, and admin flows (directory, add user, add duty, profile). Images may use sample data.

Screenshots live in [`docs/ui/`](docs/ui/) (see [`docs/ui/README.md`](docs/ui/README.md)).

### Authentication

<table>
<tr valign="top">
<td width="50%">

**Sign in** — Employee ID or email, password, forgot-password link, and link to registration.

<p align="center">
  <img src="docs/ui/01-sign-in.png" alt="Sign-in screen with APSRTC branding, employee ID or email field, password, and register CTA" width="100%"/>
</p>

</td>
<td width="50%">

**Registration** — Account fields include name, email, employee ID, contact, **category**, **district**, **depot**, and password (with requirements shown in the UI).

<p align="center">
  <img src="docs/ui/02-registration.png" alt="Registration form with name, email, employee ID, role, district, depot, and password requirements" width="100%"/>
</p>

</td>
</tr>
</table>

### Administrator: workforce & duty operations

Admin navigation includes **Directory**, **Add User**, and **Add Duty**; the directory supports search and pagination.

<table>
<tr valign="top">
<td width="50%">

**Employee directory** — Search by name, employee ID, or mobile; row-level **Edit** / **Delete**; footer shows result counts and paging for larger rosters.

<p align="center">
  <img src="docs/ui/03-employee-directory.png" alt="Admin employee directory table with search, roles, and edit delete actions" width="100%"/>
</p>

</td>
<td width="50%">

**Add user (admin)** — Same kind of fields as registration (including **district** and **depot**).

<p align="center">
  <img src="docs/ui/04-add-user.png" alt="Admin add user form with employee fields district depot and role" width="100%"/>
</p>

</td>
</tr>
<tr valign="top">
<td width="50%">

**Add duty** — **District**, **depot**, **village**, start/end **dates** and **times**, **bus type**.

<p align="center">
  <img src="docs/ui/05-add-duty.png" alt="Add duty form with district depot village dates times and bus type" width="100%"/>
</p>

</td>
<td width="50%">

**Profile** — Name, contact, employee ID, **category** (e.g. ADMIN), **district**, **depot**.

<p align="center">
  <img src="docs/ui/06-admin-profile.png" alt="User profile card with employee details district depot and admin category" width="100%"/>
</p>

</td>
</tr>
</table>

---

## Tech stack

Listed packages come from `apsrtc-react/package.json` and `apsrtc-dotnet/APSRTC.Api/APSRTC.Api.csproj`.

### Frontend tiles (`apsrtc-react`)

| | | |
| :---: | :---: | :---: |
| **React 19** | **React DOM 19** | **React Router 7** |
| **CRACO 7** | **react-scripts 5** | **Create React App (no eject)** |
| **Tailwind CSS 3** | **PostCSS 8** | **Autoprefixer** |
| **TanStack React Query 5** | **Axios** | **tailwind-merge** |
| **MUI 7** | **Emotion 11** | **Flowbite React** |
| **Heroicons** | **Lucide** | **jwt-decode** |
| **react-toastify** | **web-vitals** | **Testing Library** (Jest / DOM / user-event) |

### Backend & data tiles (`apsrtc-dotnet`)

| | | |
| :---: | :---: | :---: |
| **ASP.NET Core** | **.NET 10** | **C# 12+ / implicit usings** |
| **Controllers + DI** | **JWT Bearer** | **BCrypt.Net-Next** |
| **EF Core 10** | **Npgsql provider** | **EF Core Design / Tools** |
| **StackExchange.Redis** | **OTP + token blacklist** | **Singleton connection multiplexer** |
| **Health checks** | **AspNetCore.HealthChecks.NpgSql** | **`/health`** |
| **OpenAPI** | **Microsoft.AspNetCore.OpenApi** | **Dev-only docs surface** |
| **EF InMemory** | **Tests / no-DB fallback** | **Never for production data** |
| **PostgreSQL 16** | **Docker image (Compose)** | **Primary database** |
| **Redis 7** | **Docker image (Compose)** | **Cache + security aux** |
| **Docker Compose** | **Local stack** | **Postgres + Redis** |
| **dotnet-ef** | **`dotnet-tools.json`** | **Migrations** |

### Full inventory

| Area | Technology | Role |
| :--- | :--- | :--- |
| **UI runtime** | React 19, react-dom 19 | Component model and DOM rendering |
| **Routing** | react-router-dom 7 | Client-side navigation and protected views |
| **Build** | @craco/craco 7, react-scripts 5 | Dev server, production bundle, Jest test runner without ejecting CRA |
| **Styling** | tailwindcss 3, postcss, autoprefixer | Utility CSS pipeline (via `postcss.config.js` + CRACO) |
| **Server state** | @tanstack/react-query 5 | Queries/mutations, caching, loading and error UX |
| **HTTP** | axios | API client (`src/api/apiClient.js`) |
| **Components** | @mui/material 7, @emotion/react, @emotion/styled | Material Design primitives and styling |
| **Components** | flowbite-react | Additional UI patterns |
| **Icons** | @heroicons/react, lucide-react | Icon sets |
| **Auth UX** | jwt-decode | Inspect JWT claims in the browser |
| **Feedback** | react-toastify | Non-blocking notifications |
| **Utilities** | tailwind-merge | Safe Tailwind class merging |
| **Quality** | web-vitals | Core Web Vitals reporting |
| **Testing** | @testing-library/react, jest-dom, user-event, @testing-library/dom | Component and interaction tests |
| **API host** | ASP.NET Core on .NET 10 | HTTP API, middleware pipeline, configuration |
| **REST** | MVC controllers | `AuthController`, `UserController`, `AdminController` |
| **Validation** | ApiBehaviorOptions | Consistent 400 JSON for model errors |
| **AuthN/Z** | JWT Bearer + `AddAuthorization` | Bearer tokens, role checks |
| **Passwords** | BCrypt.Net-Next | Hashing and verification |
| **ORM** | Entity Framework Core 10 | `AppDbContext`, migrations, entities |
| **SQL** | Npgsql.EntityFrameworkCore.PostgreSQL | PostgreSQL provider |
| **Migrations** | Microsoft.EntityFrameworkCore.Tools / Design | `dotnet ef` |
| **Redis client** | StackExchange.Redis | Connection multiplexer for OTP + blacklist |
| **Resilience** | Custom middleware | `SecurityHeadersMiddleware`, `RateLimitingMiddleware` |
| **Observability** | Health checks + Npgsql check | Liveness / readiness style checks |
| **Docs** | Microsoft.AspNetCore.OpenApi | OpenAPI in Development |
| **Test fallback** | Microsoft.EntityFrameworkCore.InMemory | In-memory DB when no connection string |
| **Primary DB** | PostgreSQL 16 | Users, duties, leaves, login history |
| **Cache / aux** | Redis 7 | Short-lived OTP, revoked JWT tracking |
| **Local dev** | Docker Compose | One-command Postgres + Redis |

---

## Architecture

Three diagrams: system context, HTTP request path through the API, and backend module layout.

### System context (who talks to whom)

Staff and admins use the React SPA; the API uses PostgreSQL, Redis, and optional SMTP.

```mermaid
flowchart TB
  subgraph actors["People"]
    Staff["Staff / operators"]
    Admins["Administrators"]
  end

  subgraph edge["Client tier"]
    Browser["Browser"]
    SPA["React SPA\nlocalhost:3000 or CDN / Vercel"]
  end

  subgraph server["Backend tier"]
    API["ASP.NET Core API\n:5251"]
  end

  subgraph stores["Data & integrations"]
    PG[("PostgreSQL\nauthoritative data")]
    Redis[("Redis\nOTP + JWT blacklist")]
    Mail["SMTP provider\npassword reset / OTP mail"]
  end

  Staff --> Browser
  Admins --> Browser
  Browser --> SPA
  SPA -->|"HTTPS / REST\nBearer JWT"| API
  API --> PG
  API --> Redis
  API --> Mail
```

### Runtime request flow

End-to-end path through middleware, JWT validation (including blacklist), controllers, services, and stores.

```mermaid
flowchart LR
  subgraph client["Browser"]
    SPA["React SPA\n(CRACO / CRA)"]
  end

  subgraph api["ASP.NET Core API"]
    MW["Pipeline\nSecurity headers\nRate limiting"]
    JWT["JWT validation\n+ Redis blacklist"]
    CTRL["Controllers\nAuth / User / Admin"]
    SVC["Services\nUser, Admin, Duty, Leave, Email"]
  end

  subgraph data["Data & cache"]
    PG[("PostgreSQL")]
    RD[("Redis")]
  end

  SPA -->|REST + Bearer JWT| MW
  MW --> JWT
  JWT --> CTRL
  CTRL --> SVC
  SVC --> PG
  SVC --> RD
```

**Request path (simplified):** the React app calls REST endpoints on the API (`apiClient`). Protected routes send `Authorization: Bearer <token>`. The API validates the JWT and consults Redis to reject blacklisted tokens (for example after logout). Rate limiting and security headers run first in the pipeline.

### Backend module design

`APSRTC.Api`: controllers → services → EF Core / PostgreSQL; JWT, OTP, and token blacklist use Redis where applicable. Email: `System.Net.Mail.SmtpClient` in `Services/EmailService.cs`.

```mermaid
flowchart TB
  subgraph presentation["Presentation — Controllers"]
    AC[AuthController]
    UC[UserController]
    ADC[AdminController]
  end

  subgraph application["Application — Services"]
    USvc[UserService]
    ASvc[AdminService]
    DSvc[DutyService]
    LSvc[LeaveService]
    ESvc[EmailService]
  end

  subgraph security["Security"]
    JWT[JwtTokenService]
    OTP[RedisOtpService]
    BL[RedisTokenBlacklistService]
  end

  subgraph infrastructure["Infrastructure"]
    MW2[SecurityHeadersMiddleware\nRateLimitingMiddleware]
    EF[AppDbContext\nEF Core + Npgsql]
    PG2[(PostgreSQL)]
    RD2[(Redis)]
    SMTP[SmtpClient\nconfigured host:port]
  end

  AC --> USvc
  AC --> JWT
  AC --> BL
  AC --> DSvc

  UC --> USvc
  UC --> LSvc

  ADC --> ASvc

  USvc --> EF
  USvc --> JWT
  USvc --> OTP
  USvc --> ESvc
  ASvc --> EF
  DSvc --> EF
  LSvc --> EF

  ESvc --> SMTP

  OTP --> RD2
  BL --> RD2
  EF --> PG2

  MW2 -.-> presentation
```

---

## Repository layout

```
APSRTC/
├── README.md
├── LICENSE
├── SECURITY.md
├── CODE_OF_CONDUCT.md
├── CHANGELOG.md
├── MAINTAINERS.md
├── .github/
│   ├── workflows/ci.yml         # CI: .NET + React tests
│   ├── dependabot.yml
│   ├── pull_request_template.md
│   └── ISSUE_TEMPLATE/
├── docs/
│   └── ui/                      # README screenshots ([docs/ui/README.md](docs/ui/README.md))
├── apsrtc-react/                # Frontend (React + CRACO + Tailwind)
│   ├── public/
│   ├── src/
│   │   ├── api/                 # Axios client (`apiClient.js`, error handling)
│   │   ├── components/
│   │   ├── pages/               # Routes incl. admin
│   │   └── ...
│   ├── package.json             # Dev proxy → http://localhost:5251
│   ├── craco.config.js
│   └── postcss.config.js
├── apsrtc-dotnet/
│   ├── .gitignore               # Ignores bin/, obj/, local `.env`
│   ├── APSRTC.slnx              # Solution (multi-project)
│   ├── docker-compose.yml       # Local Postgres + Redis
│   ├── .env.example             # Copy to `.env` for local API secrets
│   ├── dotnet-tools.json        # `dotnet-ef` tool manifest
│   ├── APSRTC.Api/              # ASP.NET Core web API
│   │   ├── Controllers/         # Auth, User, Admin
│   │   ├── Data/                # EF Core `AppDbContext`, entities
│   │   ├── Middleware/
│   │   ├── Migrations/
│   │   ├── Program.cs
│   │   ├── Services/
│   │   └── appsettings*.json
│   └── APSRTC.Api.Tests/        # `dotnet test` project
```

---

## API overview

Base URL defaults to **`http://localhost:5251`** in development. The SPA calls these routes via [`apsrtc-react/src/api/apiClient.js`](apsrtc-react/src/api/apiClient.js). For machine-readable detail, use **OpenAPI** in Development ([Operational endpoints](#operational-endpoints)).

### `POST /auth/*` — unauthenticated registration and login

| Method | Path | Purpose |
| :--- | :--- | :--- |
| `POST` | `/auth/register` | Create workforce account |
| `POST` | `/auth/login` | Issue JWT; response shape varies by role |
| `POST` | `/auth/forgot-password` | Start password reset (email / OTP flow) |
| `POST` | `/auth/verify-otp` | Validate OTP; send `Authorization: Bearer <resetToken>` |
| `POST` | `/auth/change-password` | Complete reset; send `Authorization: Bearer <verifiedToken>` |

### `POST /auth/*` — session lifecycle

| Method | Path | Purpose |
| :--- | :--- | :--- |
| `POST` | `/auth/logout` | Blacklist current JWT; send `Authorization: Bearer <loginToken>` |

### User routes (`/user/*`) — authenticated staff

Requires a valid **login JWT** (`[Authorize]` on `UserController`).

| Method | Path | Purpose |
| :--- | :--- | :--- |
| `PUT` | `/user/change-password` | Change password while logged in |
| `POST` | `/user/leave-request` | Submit leave |
| `GET` | `/user/{id}/current-duty` | Current duty for user `id` |
| `GET` | `/user/{id}/previous-duty` | Previous duty for user `id` |

### Admin routes (`/admin/*`) — administrators only

Requires JWT with role **`ADMIN`** (`[Authorize(Roles = "ADMIN")]`).

| Method | Path | Purpose |
| :--- | :--- | :--- |
| `GET` | `/admin/dashboard` | User listing (dashboard) |
| `GET` | `/admin/dashboard/search?keyword=` | Search dashboard |
| `GET` | `/admin/users/search` | User search |
| `POST` | `/admin/users/add` | Create user |
| `GET` | `/admin/users/{id}` | User detail |
| `PUT` | `/admin/users/update/{id}` | Update user |
| `DELETE` | `/admin/users/delete/{id}` | Delete user |
| `POST` | `/admin/duties/add` | Create duty slot |
| `GET` | `/admin/leaves/pending` | Pending leave requests |
| `PUT` | `/admin/leaves/{id}/approve` | Approve leave |
| `PUT` | `/admin/leaves/{id}/reject` | Reject leave |

**Note:** Breaking changes to paths or payloads are not versioned in the URL today; coordinate SPA and API releases together.

---

## Prerequisites

| Tool | Notes |
| :--- | :--- |
| **Node.js** | LTS recommended (matches `react-scripts` / CRACO) |
| **.NET SDK** | **10.x** (project targets `net10.0`) |
| **Docker Desktop** (or compatible engine) | For local Postgres + Redis via Compose |
| **(Optional)** `dotnet-ef` | Restore via `dotnet tool restore` in `apsrtc-dotnet` |

---

## Compatibility matrix

These are the **intended** runtime targets for this repository. Other versions may work but are not validated here.

| Component | Version | Where enforced |
| :--- | :--- | :--- |
| **.NET SDK** | **10.x** | `APSRTC.Api/APSRTC.Api.csproj` → `net10.0` |
| **Node.js** | **Active LTS** (e.g. 20.x or 22.x) | `react-scripts` / CRACO ecosystem |
| **PostgreSQL** | **16** (Compose image) | `apsrtc-dotnet/docker-compose.yml` |
| **Redis** | **7** (Compose image) | `apsrtc-dotnet/docker-compose.yml` |

---

## Quick start

### 1. Start infrastructure (Postgres + Redis)

From `apsrtc-dotnet`:

```bash
docker compose up -d
```

Compose publishes:

- **PostgreSQL:** host port **5433** → container `5432` (DB `apsrtc`, user/password `apsrtc`)
- **Redis:** host port **6379**

### 2. Configure the API

Copy the example env file and edit secrets:

```bash
cd apsrtc-dotnet
cp .env.example .env
```

Set at minimum:

- **`JWT_SECRET`:** at least **32 bytes** when UTF-8 encoded (the API enforces this outside Development/Test).
- **`Database:ConnectionString`** **or** `DB_URL` (+ optional `DB_USERNAME` / `DB_PASSWORD`): must reach Postgres on **`localhost:5433`** when using the default Compose mapping.

Example Npgsql connection string for the bundled Compose database:

```text
Host=localhost;Port=5433;Database=apsrtc;Username=apsrtc;Password=apsrtc
```

You can put this in `.env` as `Database__ConnectionString=...` (double underscore maps to nested config) or merge into `APSRTC.Api/appsettings.Development.json` for local-only use—**never commit real secrets.**

Ensure Redis matches Compose (default `localhost:6379`), e.g. `Redis__Configuration=localhost:6379`.

For **password reset emails**, fill **`Smtp`** / **`SMTP_*`** values in `.env` or configuration; without SMTP, flows that send mail will not work end-to-end.

### 3. Apply database migrations

The API ships EF Core migrations under `APSRTC.Api/Migrations/`. Apply them once Postgres is up:

```bash
cd apsrtc-dotnet
dotnet tool restore
cd APSRTC.Api
dotnet ef database update --project . --startup-project .
```

If `dotnet-ef` is not found, install the tool version from `dotnet-tools.json` or use:

```bash
dotnet ef database update
```

from the `APSRTC.Api` directory after a local tool install.

### 4. Run the API

```bash
cd apsrtc-dotnet/APSRTC.Api
dotnet run --launch-profile http
```

Default URL: **http://localhost:5251** (see `Properties/launchSettings.json`).

In **Development**, OpenAPI is mapped (see `Program.cs`); JWT may use an ephemeral secret if `JWT_SECRET` is unset—suitable **only** for local work.

### 5. Run the React app

```bash
cd apsrtc-react
npm install
npm start
```

Dev server: **http://localhost:3000** — `package.json` sets **`proxy`** to `http://localhost:5251` for same-origin convenience.

Optional: create `apsrtc-react/.env` with:

```bash
REACT_APP_API_URL=http://localhost:5251
```

The client falls back to this base URL when not using the proxy.

**Smoke check:** `curl -s http://localhost:5251/health` should return a health payload once the API and database are wired.

---

## Configuration reference

### Backend (`apsrtc-dotnet`)

| Key / pattern | Purpose |
| :--- | :--- |
| `JWT_SECRET` / `Jwt:Secret` | Symmetric key for signing JWTs (≥ 32 UTF-8 bytes in production) |
| `Database:ConnectionString` / `DB_URL` | Npgsql connection |
| `Redis:Configuration`, `Redis:Password` | Redis endpoints |
| `Cors:AllowedOrigins` / `CORS_ALLOWED_ORIGINS` | Browser origins allowed to call the API with credentials |
| `Smtp:*` / `SMTP_*` | Outbound email for OTP / reset flows |

### Frontend (`apsrtc-react`)

| Variable | Purpose |
| :--- | :--- |
| `REACT_APP_API_URL` | API base URL (defaults to `http://localhost:5251` in code if unset) |

---

## Security and data handling

- **Secrets:** Never commit `.env`, production connection strings, or `Jwt:Secret` / `JWT_SECRET`. Use your platform’s secret store in production; rotate keys on compromise or team churn.
- **Passwords:** Stored using **BCrypt** (see backend). Enforce strong passwords in policy and UI; the API still depends on transport security (**HTTPS** in production).
- **JWTs:** Signed with **HMAC-SHA256** and a symmetric secret (`SecurityAlgorithms.HmacSha256` in `JwtTokenService`). Token lifetime is configured under `Jwt` in `appsettings` (see `TokenLifetimeHours`). **Logout** adds the token to a **Redis-backed blacklist** so reuse stops after logout (subject to TTL alignment with token expiry).
- **OTP / reset:** Reset and verification tokens are short-lived; OTP material is held in **Redis**. Without **SMTP** configured, operators cannot complete email-based reset end-to-end.
- **Authorization:** `UserController` requires authentication; `AdminController` requires role **`ADMIN`**. Do not rely on “security through obscurity” for admin URLs—always enforce on the server (as implemented).
- **Headers:** `SecurityHeadersMiddleware` adds defense-in-depth response headers; this is not a substitute for correct CORS, cookies (if ever used), or XSS discipline in the SPA.
- **Scope:** For formal audits, document trust boundaries (browser ↔ API ↔ DB/Redis/SMTP) and data handling rules separately.
- **Coordinated disclosure:** Use [`SECURITY.md`](SECURITY.md) for vulnerability reports — not public GitHub issues.

---

## Runtime limits and observability

- **Rate limiting (abuse-sensitive auth paths):** `RateLimitingMiddleware` applies to **`/auth/login`**, **`/auth/register`**, and **`/auth/forgot-password`** only. Default budget: **5 requests per client IP + path per 60-second sliding window** (see `Program.cs` and `Middleware/RateLimitingMiddleware.cs`). Excess calls receive **429** with JSON `retryAfterSeconds`. Successful responses may include `X-RateLimit-*` headers for those routes.
- **Health:** `GET /health` — includes a PostgreSQL check when a database connection string is configured.
- **OpenAPI:** Available in **Development** only — see [Operational endpoints](#operational-endpoints).
- **In-memory database:** If no DB connection string is set, EF Core can use an **in-memory** database for local/test convenience — **do not use for real workloads** (see `Program.cs`).

---

## Database migrations

- Migrations live in `apsrtc-dotnet/APSRTC.Api/Migrations/`.
- The API does **not** automatically call `Migrate()` on startup; run **`dotnet ef database update`** when schema changes.
- If no connection string is configured, the API can fall back to an **in-memory** EF database (development/test only)—not for real data.

---

## Running tests

**Frontend** (Jest via CRACO):

```bash
cd apsrtc-react
npm test
```

**.NET** (xUnit test project `APSRTC.Api.Tests`):

```bash
cd apsrtc-dotnet/APSRTC.Api.Tests
dotnet test
```

---

## Operational endpoints

| Route | Description |
| :--- | :--- |
| `GET /health` | Health checks (includes Postgres when a DB connection string is configured) |
| `GET /openapi/v1.json` | **Development only** — OpenAPI document (default path for `MapOpenApi()` in ASP.NET Core 10) |

See [API overview](#api-overview). Client calls: [`apsrtc-react/src/api/apiClient.js`](apsrtc-react/src/api/apiClient.js).

---

## Production deployment notes

- Set a **strong** `JWT_SECRET` and stable **PostgreSQL** + **Redis** endpoints.
- Restrict **`Cors:AllowedOrigins`** to real frontend origins (production build already references a Vercel URL in `appsettings.json`).
- Terminate TLS at the edge (reverse proxy or platform ingress); configure **`AllowedHosts`** and HTTPS as appropriate.
- Use a real SMTP relay for password recovery; rotate credentials via secrets management.
- Run **`dotnet ef database update`** or your pipeline equivalent **before** cutting traffic to a new API version that requires schema changes.

---

## Troubleshooting

| Symptom | Likely cause |
| :--- | :--- |
| CORS errors from the browser | Frontend origin not listed in `Cors:AllowedOrigins` |
| `401` immediately after login | Clock skew, invalid JWT secret between instances, or blacklisted token |
| DB connection failures | Wrong port (Compose uses **5433** on the host), firewall, or missing `dotnet ef database update` |
| Email not sent | Missing or invalid SMTP configuration |
| React calls wrong API | Set `REACT_APP_API_URL` or fix `proxy` / backend URL |
| `429 Too Many Requests` on login/register/forgot | Auth rate limit exceeded; wait for `retryAfterSeconds` or reduce automated retries |

---

## Contributing

1. **Code of conduct:** By participating, you agree to [`CODE_OF_CONDUCT.md`](CODE_OF_CONDUCT.md).
2. **Branch / PR:** Open pull requests against `main` or `master`. CI should pass (badge at the top of this file).
3. **Verify locally:** `dotnet test` in `apsrtc-dotnet/APSRTC.Api.Tests`, and `CI=true npm test -- --watchAll=false` in `apsrtc-react` for areas you touch.
4. **Docs:** Update this README when you change ports, env vars, auth flows, or public API paths. Summarize user-visible changes in [`CHANGELOG.md`](CHANGELOG.md) under `[Unreleased]`.
5. **Secrets:** Never commit credentials; use `.env` locally and platform secrets in deployment.
6. **Security:** Follow [`SECURITY.md`](SECURITY.md) for vulnerability reports (not public issues).

Pull requests are welcome. For larger changes, open an issue first. Contacts: [`MAINTAINERS.md`](MAINTAINERS.md).

---

## Project governance

| Document | Purpose |
| :--- | :--- |
| [`SECURITY.md`](SECURITY.md) | Vulnerability reporting (private disclosure) |
| [`CODE_OF_CONDUCT.md`](CODE_OF_CONDUCT.md) | Contributor Covenant |
| [`CHANGELOG.md`](CHANGELOG.md) | Release history |
| [`MAINTAINERS.md`](MAINTAINERS.md) | Maintainers and routing |
| [CI workflow](.github/workflows/ci.yml) | `dotnet test` and `npm test` on push/PR |
| [PR template](.github/pull_request_template.md) | PR checklist |

The CI badge at the top links to the workflow runs on GitHub.

---

## License

Open source under the [MIT License](LICENSE).

The MIT license applies to the code in this repository. **APSRTC** names and logos may have separate trademark rules where you use them.

Participation: [`CODE_OF_CONDUCT.md`](CODE_OF_CONDUCT.md). Security reports: [`SECURITY.md`](SECURITY.md).
