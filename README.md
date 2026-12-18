# Pharma / Dawiny Backend (.NET 8 Clean Architecture & Microservices)

Pharmacy & Medicine Delivery platform backend structured with **Clean Architecture**, **Central Package Management**, and **Database-per-Service Microservices** on **PostgreSQL**.

> **Team Documentation:** See [docs/BACKEND_DOCUMENTATION.md](./docs/BACKEND_DOCUMENTATION.md) for complete API contracts, architecture diagrams, PostgreSQL database schema, error codes, testing, and Postman setup.

## Live Deployment (`Identity.API v1`)
- **Base URL:** `https://pharma-identity.runasp.net`
- **Swagger UI:** https://pharma-identity.runasp.net/swagger/index.html
- **Health Check:** https://pharma-identity.runasp.net/health

## Solution Structure

```text
Dawiny/
├── .github/workflows/ci.yml               # GitHub Actions CI (Build + 55 Tests)
├── docs/
│   ├── BACKEND_DOCUMENTATION.md           # Full team documentation
│   ├── dawiny-schema.drawio               # Editable ERD for all microservices
│   └── postman/                           # Ready-to-import Postman collection & environment
├── src/
│   ├── BuildingBlocks/
│   │   └── Dawiny.BuildingBlocks        # BaseEntity, ISoftDeletable, Result, PagedList, AuditLog, ICacheService
│   └── Services/
│       └── Identity/                      # Implemented (Domain, Application, Infrastructure, API)
└── tests/
    └── Identity/                          # ArchitectureTests (5), UnitTests (35), IntegrationTests (15)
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
