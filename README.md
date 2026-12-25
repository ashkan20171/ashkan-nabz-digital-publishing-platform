# Ashkan Nabz — Digital Publishing Platform

<p align="center">
  <strong>A Modern, Bilingual Digital Publishing & Content Management Platform</strong>
</p>

<p align="center">
  React · ASP.NET Core 8 · C# · SQL Server · REST API
</p>

<p align="center">
  <em>Engineering a scalable foundation for modern digital publishing, subscriptions, and organization-based content services.</em>
</p>

---

## Overview

**Ashkan Nabz** is a full-stack digital publishing platform designed to bring content management, subscription services, reader engagement, and organizational collaboration together in one application.

The project combines a modern React frontend with an ASP.NET Core 8 Web API and SQL Server backend. Its architecture is designed to support bilingual experiences, modular business capabilities, role-based access, and maintainable application development.

Beyond traditional content publishing, Ashkan Nabz includes subscription workflows, organization workspaces, customer support operations, and administrative tools.

## Key Features

### Publishing & Content Management
- Digital stories and article management
- Category-based content organization
- Reader-facing publishing experience
- Premium content access based on subscription entitlements
- Administrative content management

### User & Subscription Management
- User authentication and authorization
- Subscription plans and entitlement checks
- Subscription group and organization membership
- Role-aware access to organization features
- Subscription and account dashboards

### Organization Workspace
- Organization member management
- Owner, Manager, and Member roles
- Secure, expiring invitation links
- Invitation acceptance with account email verification
- Organization invoice records
- Member capacity visibility

### Customer Support
- Support ticket workflows
- Customer and support-agent conversations
- Ticket status management
- File attachment support with controlled access
- Email notification workflows

### Administration & Operations
- Administrative dashboards
- Comment moderation
- Newsletter subscriber management
- Organization and subscription operations
- Background processing workflows
- Health and readiness endpoints
- Correlation IDs for request tracing

### API & Integration
- ASP.NET Core REST API
- Versioned mobile API endpoints
- Paginated story endpoints
- Category, profile, notification, and subscription endpoints
- Swagger/OpenAPI support

## Technology Stack

| Area | Technology |
|---|---|
| Frontend | React |
| Build Tool | Vite |
| Backend | ASP.NET Core 8 Web API |
| Language | C# |
| Database | Microsoft SQL Server |
| API Style | REST |
| Authentication | JWT-based authentication |
| Background Processing | Hosted services and persistent job workflows |
| Containerization | Docker support |
| API Documentation | Swagger / OpenAPI |

## Architecture

The application follows a client-server architecture:

```text
┌─────────────────────────────────────┐
│          React Web Application      │
│       UI · Routing · API Client     │
└──────────────────┬──────────────────┘
                   │ HTTP / REST
                   ▼
┌─────────────────────────────────────┐
│        ASP.NET Core 8 Web API       │
│                                     │
│ Authentication · Authorization     │
│ Publishing · Subscriptions          │
│ Organizations · Support             │
│ Notifications · Administration     │
└──────────────────┬──────────────────┘
                   │ Entity / Data Access
                   ▼
┌─────────────────────────────────────┐
│          Microsoft SQL Server       │
│ Users · Content · Subscriptions     │
│ Organizations · Invoices · Tickets  │
└─────────────────────────────────────┘
```

The frontend and backend are maintained as separate application layers, allowing the API to serve additional clients such as future mobile applications.

## Project Structure

```text
ashkan-nabz/
├── backend/
│   ├── src/
│   │   └── Nabz.Api/
│   └── sql/
├── src/
│   ├── pages/
│   ├── services/
│   └── ...
├── public/
├── package.json
├── vite.config.js
└── README.md
```

*The structure above is a high-level overview; individual folders may evolve as the application grows.*

## Getting Started

### Prerequisites

- Node.js and npm
- .NET 8 SDK
- Microsoft SQL Server
- Git

### 1. Clone the repository

```bash
git clone https://github.com/YOUR_USERNAME/ashkan-nabz-digital-publishing-platform.git
cd ashkan-nabz-digital-publishing-platform
```

### 2. Configure the backend

Configure the database connection and required application secrets using your local development configuration or environment variables.

Do not commit production credentials, JWT signing keys, SMTP passwords, or other secrets to source control.

### 3. Apply database scripts

Review the SQL upgrade scripts in `backend/sql/` and execute the scripts required by your starting database version.

Always back up an existing database before applying schema changes.

### 4. Start the backend

```bash
dotnet restore
dotnet build
dotnet run --project backend/src/Nabz.Api/Nabz.Api.csproj
```

### 5. Start the frontend

In a separate terminal:

```bash
npm install
npm run dev
```

Use the local URL printed by Vite to access the application.

## Configuration & Security

Before deploying the application:

- Configure a secure SQL Server connection.
- Set strong JWT signing credentials.
- Configure SMTP credentials through environment variables or a secret manager.
- Use HTTPS in deployed environments.
- Restrict upload types, file sizes, and access permissions.
- Configure persistent storage and backups for uploaded files.
- Review CORS, authentication, authorization, and rate-limiting policies.
- Apply database upgrade scripts in the correct version order.

Never publish real credentials or private user data in the repository.

## Quality & Testing

The project includes application-level validation and development checks. Before a production release, run the frontend production build, backend build, automated test suites, database migration checks, and end-to-end security tests in the target environment.

A successful source-code inspection alone should not be interpreted as proof of production readiness.

## Roadmap

- [x] Core publishing platform
- [x] Subscription and entitlement workflows
- [x] Organization workspace and member roles
- [x] Organization invitations and invoice records
- [x] Customer support workflows
- [x] Mobile-oriented API foundations
- [ ] Native Android and iOS application
- [ ] Expanded automated integration and end-to-end tests
- [ ] Advanced analytics and reporting
- [ ] Further production-readiness improvements

## Engineering Principles

The project aims to follow these principles:

- Clean and maintainable code
- Separation of concerns
- Secure authentication and authorization
- API-first integration
- Modular and extensible architecture
- Consistent user experience
- Practical operational observability

## Current Development Status

Ashkan Nabz is an actively evolving software project. Its feature set and architecture are being expanded incrementally.

The repository should be treated as a development project until the complete build, automated tests, security review, database upgrade process, and deployment configuration have been validated in the intended environment.

## Author

**Ashkan**

Full-Stack Software Development

## License

Choose and add an appropriate license before making this repository public. Until a license is included, all rights remain reserved by the copyright holder.

---

<p align="center">
  <strong>Ashkan Nabz</strong><br/>
  Modern Publishing. Connected Experiences.
</p>
