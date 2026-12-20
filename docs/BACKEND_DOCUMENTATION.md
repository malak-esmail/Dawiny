# Dawiny / Pharma Backend Documentation (.NET)

> **Status:** `Identity.API (v1)` is **implemented, tested (55/55 passing), and deployed live** on MonsterASP.NET with PostgreSQL.  
> **Intended Audience:** Flutter, React, Angular, Laravel, Node.js, and AI teammates.

---

## 1. Quick Links & Live Server Info

| Resource | URL / Value |
| --- | --- |
| **Live Base URL (HTTPS)** | `https://pharma-identity.runasp.net` |
| **Swagger UI (Interactive Docs)** | `https://pharma-identity.runasp.net/swagger/index.html` |
| **OpenAPI JSON Spec** | `https://pharma-identity.runasp.net/swagger/v1/swagger.json` |
| **Health Check** | `https://pharma-identity.runasp.net/health` |
| **Local Dev URLs** | `https://localhost:7230` (HTTPS) / `http://localhost:5151` (HTTP) |
| **GitHub Repository** | `https://github.com/malak-esmail/Dawiny` |
| **API Version** | `v1` (URL segment: `/api/v1/...`, header: `api-supported-versions: 1.0`) |
| **Hosting Stack** | MonsterASP.NET (IIS / ASP.NET Core 8.0 + PostgreSQL 18, Let's Encrypt SSL) |

### CORS Configuration (Web Frontends)
CORS is enabled on `Identity.API` with `AllowCredentials()` for local web development:
- **React:** `http://localhost:3000`, `https://localhost:3000`, `http://localhost:5173`, `https://localhost:5173`
- **Angular:** `http://localhost:4200`, `https://localhost:4200`
- *(Additional production frontend domains can be added via server Environment Variables `Cors__AllowedOrigins__0`, etc., without code changes.)*

---

## 2. Tech Stack & Packages

- **Framework:** `.NET 8.0` (ASP.NET Core Web API)
- **Architecture:** Clean Architecture + Database-per-Service Microservices
- **Database:** PostgreSQL (`Npgsql.EntityFrameworkCore.PostgreSQL 8.0.11`)
- **Authentication:** JWT Bearer (`Microsoft.AspNetCore.Authentication.JwtBearer`) + Google Sign-In (`Google.Apis.Auth`)
- **Validation:** `FluentValidation`
- **API Versioning & Docs:** `Asp.Versioning.Mvc`, `Asp.Versioning.Mvc.ApiExplorer`, `Swashbuckle.AspNetCore`
- **Package Management:** Central Package Management (`Directory.Packages.props` + `Directory.Build.props`)
- **Testing:** `xUnit`, `FluentAssertions`, `NSubstitute`, `NetArchTest.Rules`, `Microsoft.AspNetCore.Mvc.Testing` + `SQLite`
- **CI/CD:** GitHub Actions (`.github/workflows/ci.yml`)

---

## 3. Project Architecture

The backend follows **Clean Architecture** inside each microservice, enforcing strict dependency direction enforced automatically by Architecture Tests:

```text
API (Controllers, Middlewares, DI)
 └──► Infrastructure (EF Core DbContext, Repositories, JWT, Google Auth, File Storage)
       └──► Application (Services, DTOs, Validators, Abstractions)
             └──► Domain (Entities, Enums, Business Rules)
                   └──► Dawiny.BuildingBlocks (Shared Kernel: BaseEntity, Result, PagedList, AuditLog)
```

```mermaid
flowchart TD
    Clients["Clients: Flutter / React / Angular"] --> API["Identity.API (v1 + Swagger + CORS)"]
    API --> App["Identity.Application (Services & FluentValidation)"]
    App --> Domain["Identity.Domain (Entities & Rules)"]
    API --> Infra["Identity.Infrastructure (EF Core + JWT + Google + Storage)"]
    Infra --> App
    Domain --> BB["Dawiny.BuildingBlocks (Shared Abstractions)"]
    Infra --> PG[("PostgreSQL: DawinyIdentityDb")]
```

### Key Architectural Patterns Built In
1. **Result Pattern (`Result` / `Result<T>`):** Business failures return typed `Error` objects mapped cleanly to RFC 7807 `ProblemDetails` instead of throwing exceptions for expected validation/conflict cases.
2. **Global Exception Handling (`GlobalExceptionMiddleware`):** Catches unhandled errors and returns `application/problem+json` (full details in Development, safe generic message in Production).
3. **Soft Delete + Re-Registration (`ISoftDeletable`):** `User` and `UserAddress` implement soft deletion (`IsDeleted`, `DeletedAt`) with EF Core global query filters and filtered PostgreSQL unique indexes (`WHERE "IsDeleted" = FALSE`).
4. **Automatic Audit Logging (`AuditLogs`):** `IdentityDbContext.SaveChangesAsync` automatically records `Created`, `Updated`, `SoftDeleted`, and `Deleted` changes with actor info and JSON diffs, excluding sensitive properties marked `[AuditIgnore]`.
5. **Extensibility Ready:** `ICacheService` contract is ready in `Dawiny.BuildingBlocks` for future Redis caching, and `Directory.Packages.props` manages all package versions centrally for upcoming `.NET` services (`Pharmacy`, `Inventory`, `Ordering`).

---

## 4. Project Structure

```text
Dawiny/
├── .github/
│   └── workflows/
│       └── ci.yml                             # GitHub Actions CI (PR Tests Check + .NET, Node, Laravel, Python)
├── docs/
│   ├── BACKEND_DOCUMENTATION.md               # This team documentation
│   ├── dawiny-schema.drawio                   # Full 9-service editable ERD diagram
│   └── postman/
│       ├── Dawiny.Identity.postman_collection.json
│       └── Dawiny.Local.postman_environment.json
└── services/
    ├── dotnet/                                # ASP.NET Core 8 backend services
    │   ├── src/
    │   │   ├── BuildingBlocks/
    │   │   │   └── Dawiny.BuildingBlocks/
    │   │   │       ├── Auditing/AuditLog.cs   # AuditLog, AuditIgnoreAttribute, ICurrentUserService
    │   │       ├── Caching/ICacheService.cs
    │   │       ├── Common/                # BaseEntity, ISoftDeletable
    │   │       ├── Pagination/PagedList.cs
    │   │       └── Results/               # Result, Error
    │   │   └── Services/
    │   │       └── Identity/
    │   │           ├── Identity.Domain/       # User, UserAddress, RefreshToken, OtpVerification, OtpPurpose
    │   │           ├── Identity.Application/  # AuthService, ProfileService, AddressService, DTOs, Validators
    │   │           ├── Identity.Infrastructure/ # IdentityDbContext, Migrations, Repositories, JWT, Google, Storage
    │   │           └── Identity.API/          # Controllers, Extensions, GlobalExceptionMiddleware, Program.cs
    │   ├── tests/
    │   │   └── Identity/
    │   │       ├── Identity.ArchitectureTests/ # 5 tests (Clean Architecture boundaries)
    │   │       ├── Identity.UnitTests/        # 35 tests (Domain, Validators, Application Services)
    │       └── Identity.IntegrationTests/ # 15 tests (End-to-end HTTP + Auth + CORS + DB + Storage)
    │   ├── Directory.Build.props              # Shared .NET 8 / Nullable / ImplicitUsings settings
    │   ├── Directory.Packages.props           # Central Package Management (CPM)
    │   ├── dotnet-tools.json
    │   └── Dawiny.slnx                        # .NET Solution file
    ├── node/                                  # Node.js services (Caregiver APIs, Notifications, AI orchestration)
    └── laravel/                               # PHP / Laravel services (Patient & Medication tracking)
```

---

## 5. Database Documentation (`DawinyIdentityDb`)

Database Engine: **PostgreSQL 18** (`EF Core 8 + Npgsql`).  
For the full planned system ERD across all team services (`.NET`, `Laravel`, `Node.js`, `AI`), open [`docs/dawiny-schema.drawio`](./dawiny-schema.drawio) in [app.diagrams.net](https://app.diagrams.net).

```mermaid
erDiagram
    Users ||--o{ UserAddresses : has
    Users ||--o{ RefreshTokens : has
    Users ||--o{ OtpVerifications : receives

    Users {
        uuid Id PK
        varchar FullName
        varchar Email "Unique where IsDeleted=false"
        varchar PhoneNumber "Nullable, Unique where IsDeleted=false"
        text PasswordHash "AuditIgnore"
        varchar GoogleId "Nullable, Unique where IsDeleted=false"
        varchar AvatarUrl
        boolean IsActive
        boolean IsDeleted
        timestamptz DeletedAt
        timestamptz CreatedAt
        timestamptz UpdatedAt
    }

    UserAddresses {
        uuid Id PK
        uuid UserId FK
        varchar FormattedAddress
        double Latitude
        double Longitude
        varchar BuildingName
        varchar Floor
        varchar ApartmentNo
        varchar Street
        varchar Notes
        boolean IsDefault
        boolean IsDeleted
        timestamptz DeletedAt
    }

    RefreshTokens {
        uuid Id PK
        uuid UserId FK
        varchar Token "Unique, AuditIgnore"
        timestamptz ExpiresAt
        timestamptz RevokedAt
    }

    OtpVerifications {
        uuid Id PK
        uuid UserId FK "Nullable"
        varchar Target
        varchar CodeHash "AuditIgnore"
        int Purpose "1=VerifyEmail, 2=ResetPassword"
        timestamptz ExpiresAt
        timestamptz VerifiedAt
        varchar ResetTokenHash "AuditIgnore"
        boolean IsUsed
        int AttemptsCount
    }

    AuditLogs {
        uuid Id PK
        uuid UserId
        varchar UserEmail
        varchar EntityName
        varchar EntityId
        varchar Action "Created, Updated, SoftDeleted, Deleted"
        text OldValues
        text NewValues
        text ChangedColumns
        varchar IpAddress
        timestamptz Timestamp
    }
```

### Important Database Rules
- **Soft Delete & Re-Registration:** Calling `DELETE /api/v1/profile` marks the user `IsDeleted = true`, `IsActive = false`, and revokes all active refresh tokens. The same email or phone can register again later as a completely independent account with a **new `User.Id`**.
- **Default Address Promotion:** The first address created for a user is automatically `IsDefault = true`. Deleting the default address promotes the next most recent active address automatically.
- **Audit Security:** `PasswordHash`, `RefreshToken.Token`, `OtpVerification.CodeHash`, and `OtpVerification.ResetTokenHash` are decorated with `[AuditIgnore]` so secrets are never written to `AuditLogs`.

---

## 6. API Documentation (`Identity.API v1`)

### Authentication Header
Protected endpoints require a JWT Bearer token:
```http
Authorization: Bearer <accessToken>
```
- **Access Token lifetime:** `30 minutes`
- **Refresh Token lifetime:** `14 days` (single-use rotation: calling `/refresh-token` revokes the old token and issues a new pair)

### Standard Error Format (`application/problem+json`)
```json
{
  "title": "Auth.InvalidCredentials",
  "status": 401,
  "detail": "Invalid credentials."
}
```
Validation errors return HTTP `400` with an `errors` dictionary (`ValidationProblemDetails`).

| Error Code | HTTP | Meaning |
| --- | --- | --- |
| `Auth.EmailExists` / `Auth.PhoneExists` | `409` | Email or phone already belongs to an active account |
| `Auth.InvalidCredentials` | `401` | Wrong identifier/password or inactive/deleted account |
| `Auth.InvalidRefreshToken` | `401` | Refresh token missing, expired, or revoked |
| `Auth.OtpInvalid` / `Auth.OtpIncorrect` | `400` | OTP missing, expired, or wrong code |
| `Auth.OtpLocked` | `403` | Exceeded 5 failed OTP attempts; request a new OTP |
| `Auth.ResetTokenInvalid` / `Expired` | `400` | Reset token invalid, already used, or >15 min old |
| `Auth.GoogleFailed` | `401` | Google ID token invalid or expired |
| `Profile.NotFound` / `Address.NotFound` | `404` | Record not found (or soft-deleted) |
| `Profile.PhoneExists` | `409` | Phone already in use by another active account |
| `Profile.WrongPassword` | `400` | Current password is incorrect |

---

### 6.1 Auth Endpoints (`/api/v1/auth`)

| Method | Endpoint | Auth | Description |
| --- | --- | --- | --- |
| `POST` | `/api/v1/auth/register` | Public | Register a new account and return JWT + Refresh Token |
| `POST` | `/api/v1/auth/login` | Public | Login using **Email or Phone** (`identifier`) + password |
| `POST` | `/api/v1/auth/refresh-token` | Public | Rotate refresh token and get a new access token |
| `POST` | `/api/v1/auth/logout` | Bearer | Revoke the provided refresh token |
| `POST` | `/api/v1/auth/forgot-password` | Public | Generate 6-digit password reset OTP (returns `204` even if email not found) |
| `POST` | `/api/v1/auth/resend-otp` | Public | Generate and send a fresh 6-digit OTP |
| `POST` | `/api/v1/auth/verify-otp` | Public | Verify 6-digit OTP (max 5 attempts) and return `resetToken` |
| `POST` | `/api/v1/auth/reset-password` | Public | Reset password using `resetToken` (valid 15 min) and revoke all tokens |
| `POST` | `/api/v1/auth/google` | Public | Sign in or create/link account using Google `idToken` |

#### Key Auth Payloads
**`POST /api/v1/auth/register`**
```json
// Request
{
  "fullName": "Sara Ahmed",
  "email": "sara@example.com",
  "phoneNumber": "+201012345678",
  "password": "Password@123",
  "confirmPassword": "Password@123"
}

// Response (200 OK)
{
  "accessToken": "eyJ...",
  "accessTokenExpiresAt": "2026-12-18T15:45:00Z",
  "refreshToken": "base64...",
  "user": {
    "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "fullName": "Sara Ahmed",
    "email": "sara@example.com",
    "phoneNumber": "+201012345678",
    "avatarUrl": null
  }
}
```

**`POST /api/v1/auth/login`**
```json
// Request ("identifier" accepts email OR phoneNumber)
{
  "identifier": "sara@example.com",
  "password": "Password@123"
}
// Response: 200 OK (same AuthResponse object)
```

**Forgot / Verify / Reset Password Flow**
1. `POST /api/v1/auth/forgot-password` `{ "email": "sara@example.com" }` ➔ `204 No Content`  
   *(Note for Dev/Testing: SMTP/SMS is not wired yet; the 6-digit OTP is currently logged in server logs by `OtpService`.)*
2. `POST /api/v1/auth/verify-otp` `{ "email": "sara@example.com", "code": "123456" }` ➔ `200 OK`:
   ```json
   { "resetToken": "..." }
   ```
3. `POST /api/v1/auth/reset-password`:
   ```json
   {
     "resetToken": "...",
     "newPassword": "NewPassword@123",
     "confirmPassword": "NewPassword@123"
   }
   ```
   ➔ `204 No Content`

**`POST /api/v1/auth/google`**
```json
{ "idToken": "<google-oidc-id-token>" }
```
➔ `200 OK` (returns `AuthResponse`).

---

### 6.2 Profile & Activity Endpoints (`/api/v1/profile`) — All Require Bearer Auth

| Method | Endpoint | Body / Params | Success Response |
| --- | --- | --- | --- |
| `GET` | `/api/v1/profile` | — | `200 OK` (`ProfileDto`) |
| `PUT` | `/api/v1/profile` | `{ "fullName": "...", "phoneNumber": "..." }` | `200 OK` (`ProfileDto`) |
| `PUT` | `/api/v1/profile/change-password` | `{ "currentPassword", "newPassword", "confirmPassword" }` | `204 No Content` |
| `POST` | `/api/v1/profile/avatar` | `multipart/form-data` key `file` (`.jpg/.jpeg/.png/.webp`) | `200 OK` `{ "avatarUrl": "/avatars/..." }` |
| `DELETE` | `/api/v1/profile/avatar` | — | `204 No Content` |
| `GET` | `/api/v1/profile/audit-logs` | Query: `pageNumber=1&pageSize=20` | `200 OK` (`PagedList<AuditLogDto>`) |
| `DELETE` | `/api/v1/profile` | — | `204 No Content` (Soft-deletes account) |

> **Rendering Avatars on Frontend/Mobile:**  
> Prepend the server Base URL to `avatarUrl`:  
> `https://pharma-identity.runasp.net` + `/avatars/{userId}/{fileName}`

---

### 6.3 Addresses Endpoints (`/api/v1/addresses`) — All Require Bearer Auth

| Method | Endpoint | Body | Success Response |
| --- | --- | --- | --- |
| `GET` | `/api/v1/addresses` | — | `200 OK` (`AddressDto[]`, default first) |
| `GET` | `/api/v1/addresses/default` | — | `200 OK` (`AddressDto`) or `404` |
| `GET` | `/api/v1/addresses/{id}` | — | `200 OK` (`AddressDto`) or `404` |
| `POST` | `/api/v1/addresses` | `CreateAddressRequest` | `201 Created` (`AddressDto`) |
| `PUT` | `/api/v1/addresses/{id}` | `UpdateAddressRequest` | `200 OK` (`AddressDto`) |
| `DELETE` | `/api/v1/addresses/{id}` | — | `204 No Content` (Soft delete) |
| `PATCH` | `/api/v1/addresses/{id}/default` | — | `204 No Content` |

**`CreateAddressRequest` / `AddressDto` Example:**
```json
{
  "formattedAddress": "123 Alexandria El Shatby",
  "latitude": 31.2089,
  "longitude": 29.9092,
  "buildingName": "Al Nour Building",
  "floor": "3",
  "apartmentNo": "12",
  "street": "Teseen St",
  "notes": "Near Costa Coffee",
  "isDefault": true
}
```

### 6.4 Health Check
- `GET /health` ➔ `200 OK` (`Healthy`)

---

## 7. Automated Testing & CI/CD

### Test Suites (`55 / 55 Passing`)
| Project | Count | What It Covers |
| --- | --- | --- |
| `Identity.UnitTests` | 35 | Domain rules (`User`, `UserAddress`, `RefreshToken`, `AuditLog`), FluentValidation, `AuthService`, `ProfileService`, `AddressService` |
| `Identity.ArchitectureTests` | 5 | Enforces Clean Architecture layer boundaries (`NetArchTest.Rules`), `BaseEntity` inheritance, Controller naming |
| `Identity.IntegrationTests` | 15 | Full HTTP pipeline via `WebApplicationFactory` + SQLite In-Memory: auth, token rotation, soft-delete + re-registration, avatar upload/delete, CORS preflight, audit log isolation & secret masking |

### GitHub Actions CI (`.github/workflows/ci.yml`)
Every `push` or `pull_request` targeting `main` automatically runs on `ubuntu-latest`:
1. `dotnet restore services/dotnet/Dawiny.slnx`
2. `dotnet build services/dotnet/Dawiny.slnx --no-restore --configuration Release`
3. `dotnet test services/dotnet/Dawiny.slnx --no-build --configuration Release`
4. Auto-detects `package.json` (`services/node/`) and `composer.json` (`services/laravel/`) to lint, build, and run their test suites, and verifies PRs with production changes include tests.

---

## 8. Postman Setup for the Team

1. Import both files from `docs/postman/`:
   - [`Dawiny.Identity.postman_collection.json`](./postman/Dawiny.Identity.postman_collection.json) (organized into `Auth`, `Profile`, `Addresses`)
   - [`Dawiny.Local.postman_environment.json`](./postman/Dawiny.Local.postman_environment.json)
2. Select the **`Dawiny Local`** environment and set `baseUrl` to:
   - `https://pharma-identity.runasp.net` (to test against the live server), or
   - `https://localhost:7230` (to test locally).
3. Test scripts automatically capture `accessToken`, `refreshToken`, `resetToken`, and `addressId` into environment variables.

---

## 9. Local Setup (For Backend Developers)

1. Prerequisites: `.NET 8 SDK`, `.NET 10 SDK` (for `.slnx` CLI support), and `PostgreSQL`.
2. Configure your local PostgreSQL connection string safely in **User Secrets** (never commit passwords):
   ```powershell
   dotnet user-secrets set "ConnectionStrings:IdentityDb" "Host=localhost;Port=5432;Database=DawinyIdentityDb;Username=postgres;Password=YOUR_PASSWORD" --project services/dotnet/src/Services/Identity/Identity.API/Identity.API.csproj
   ```
3. Apply migrations & run:
   ```powershell
   cd services/dotnet
   dotnet tool restore
   dotnet tool run dotnet-ef database update --project src/Services/Identity/Identity.Infrastructure --startup-project src/Services/Identity/Identity.API
   dotnet run --project src/Services/Identity/Identity.API
   ```
4. Run all tests:
   ```powershell
   dotnet test services/dotnet/Dawiny.slnx
   ```

---

## 10. Next Planned Steps (Pending Team Alignment)
1. **Agree on Cross-Service Ownership & Contracts:** Confirm whether `Identity.Service` acts as the central JWT issuer across `.NET`, `Laravel`, and `Node.js`, and align `MedicineId` identifiers with the trusted Medicine API.
2. **Extend `Identity.Service`:** Add `Role` (`Patient`, `PharmacyBranch`, `Admin`) + `ApprovalStatus` into `Users` and JWT claims.
3. **Implement Core `.NET` Domain Services:** `Pharmacy.Service`, `Inventory.Service`, and `Ordering.Service` (including auto-matching to nearest branch with full stock and Schedule I prescription + National ID verification).
4. **Add API Gateway (`YARP`) + `docker-compose.yml`** once multiple `.NET` services are running.
