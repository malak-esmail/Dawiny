# Pharma / Dawiny Backend Monorepo

Pharmacy & Medicine Delivery platform backend structured by stack (`services/dotnet`, `services/node`, `services/laravel`) with **Clean Architecture**, **Database-per-Service Microservices**, and automated GitHub Actions CI.

> **Team Documentation:** See [docs/BACKEND_DOCUMENTATION.md](./docs/BACKEND_DOCUMENTATION.md) for complete API contracts, architecture diagrams, PostgreSQL database schema, error codes, testing, and Postman setup.

## Live Deployment (`Identity.API v1` — `.NET`)
- **Base URL:** `https://pharma-identity.runasp.net`
- **Swagger UI:** https://pharma-identity.runasp.net/swagger/index.html
- **Health Check:** https://pharma-identity.runasp.net/health

## Repository Structure

```text
Dawiny/
├── .github/workflows/ci.yml               # GitHub Actions CI (PR tests check + .NET, Node, Laravel, Python)
├── docs/
│   ├── BACKEND_DOCUMENTATION.md           # Full team documentation
│   ├── dawiny-schema.drawio               # Editable ERD for all microservices
│   └── postman/                           # Ready-to-import Postman collection & environment
└── services/
    ├── dotnet/                            # ASP.NET Core 8 (Identity, Pharmacy, Inventory, Ordering)
    │   ├── Dawiny.slnx
    │   ├── Directory.Build.props          # Shared .NET 8 / Nullable / ImplicitUsings settings
    │   ├── Directory.Packages.props       # Central Package Management (CPM)
    │   ├── dotnet-tools.json
    │   ├── src/
    │   │   ├── BuildingBlocks/
    │   │   │   └── Dawiny.BuildingBlocks/
    │   │   └── Services/
    │   │       └── Identity/              # Implemented (Domain, Application, Infrastructure, API)
    │   └── tests/
    │       └── Identity/                  # ArchitectureTests (5), UnitTests (35), IntegrationTests (15)
    ├── node/                              # Node.js backend services (Caregiver APIs, Notifications, AI orchestration)
    └── laravel/                           # PHP / Laravel backend services (Patient & Medication tracking)
```

## Implemented Endpoints (`Identity.API v1`)

### Auth (`/api/v1/auth`)
- `POST /register` | `POST /login` | `POST /refresh-token` | `POST /logout`
- `POST /forgot-password` | `POST /resend-otp` | `POST /verify-otp` | `POST /reset-password`
- `POST /google`

### Profile (`/api/v1/profile`)
- `GET /` | `PUT /` | `PUT /change-password` | `DELETE /`
- `POST /avatar` | `DELETE /avatar`
- `GET /audit-logs`

### Addresses (`/api/v1/addresses`)
- `GET /` | `GET /default` | `GET /{id}` | `POST /` | `PUT /{id}` | `DELETE /{id}` | `PATCH /{id}/default`

## Next `.NET` Services (Per Team Allocation)
1. `Pharmacy.Service` (Pharmacies, Branches, Onboarding Approvals, Delivery Drivers)
2. `Inventory.Service` (Branch Stock & Reservations)
3. `Ordering.Service` (Cart, Auto-Matching, Schedule I Compliance, Live Order Tracking)
4. `ApiGateway` (YARP) & Docker Compose
