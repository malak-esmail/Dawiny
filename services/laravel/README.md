# Dawiny – Laravel Core Service

The Laravel Core Service is part of the **Dawiny Medication Management System**, a microservices-based graduation project.

It is responsible for managing the patient profile and medical information domain and serves as the source of truth for patient-related core data.

## 1. Responsibilities

The Laravel Core Service currently handles:

- Patient Profile
- Patient Medical Conditions
- Patient Allergies
- Patient Medical History Events
- Patient-related APIs and data validation
- Integration with the external Identity Service through JWT authentication

Other system responsibilities, such as pharmacy management, AI/OCR processing, and notifications, are handled by separate services.

## 2. Technology Stack

| Component | Version / Technology |
|---|---|
| Framework | Laravel 13.49.0 |
| Language | PHP 8.4.29 |
| Dependency Manager | Composer 2.11.4 |
| Database | PostgreSQL 19 |
| Database Driver | PDO PostgreSQL |
| Authentication | JWT (HS256) |
| Architecture | Microservices |
| Repository Structure | Monorepo |

## 3. Project Structure

```text
services/laravel/
├── app/
│   ├── Http/
│   │   ├── Controllers/
│   │   ├── Middleware/
│   │   └── Requests/
│   └── ...
├── bootstrap/
├── config/
├── database/
│   ├── migrations/
│   └── ...
├── docs/
│   ├── development-environment.md
│   ├── backend-documentation.md
│   ├── openapi.yaml
│   └── postman/
│       └── Dawiny Laravel Core API (v1).postman_collection.json
├── routes/
├── tests/
├── .env.example
├── artisan
├── composer.json
├── phpunit.xml
└── README.md
```

## 4. Local Development Setup

### Prerequisites

Make sure the following tools are installed:

- PHP 8.4 or compatible version
- Composer
- PostgreSQL
- Git

### Installation

From the Laravel service directory:

```bash
composer install
```

Create your local environment file:

```bash
cp .env.example .env
```

On Windows PowerShell, use:

```powershell
Copy-Item .env.example .env
```

Generate the application key:

```bash
php artisan key:generate
```

Configure your local PostgreSQL connection in `.env`.

Then run the database migrations:

```bash
php artisan migrate
```

Start the development server:

```bash
php artisan serve
```

The application will be available at:

```text
http://127.0.0.1:8000
```

For the exact local environment configuration and database setup, see:

`docs/development-environment.md`

## 5. Environment Configuration

The application uses environment variables for configuration.

Important variables include:

- `APP_ENV`
- `APP_DEBUG`
- `APP_KEY`
- `APP_URL`
- `DB_CONNECTION`
- `DB_HOST`
- `DB_PORT`
- `DB_DATABASE`
- `DB_USERNAME`
- `DB_PASSWORD`
- `IDENTITY_JWT_ISSUER`
- `IDENTITY_JWT_AUDIENCE`
- `IDENTITY_JWT_SECRET`

Use `.env.example` as the configuration template.

**Never commit the actual `.env` file or expose credentials and secrets.**

## 6. Database

The Laravel Core Service uses its own PostgreSQL database.

It does not share database tables or foreign-key relationships with the Pharmacy Service database.

Laravel owns and manages its patient-related data.

To check the database connection:

```bash
php artisan db:show
```

To check migration status:

```bash
php artisan migrate:status
```

## 7. Authentication

Authentication is handled by the external **Dawiny Identity Service**.

The Identity Service issues JWT access tokens. Laravel validates incoming tokens through its authentication middleware.

Protected API requests must include:

```http
Authorization: Bearer YOUR_ACCESS_TOKEN
```

The Laravel Core Service does not provide its own login endpoint.

## 8. API Documentation

The API documentation files are available in the `docs/` directory:

- `docs/backend-documentation.md` – Backend modules, database design, and API behavior.
- `docs/openapi.yaml` – OpenAPI specification.
- `docs/postman/Dawiny Laravel Core API (v1).postman_collection.json` – Postman collection for testing Core APIs.

### Production API

```text
https://dawiny-production.up.railway.app
```

Health check:

```text
https://dawiny-production.up.railway.app/api/v1/health
```

Swagger UI:

```text
https://dawiny-production.up.railway.app/docs
```

## 9. Testing

The project uses PHPUnit through Laravel's testing tools.

Run the test suite:

```bash
php artisan test
```

Tests use a separate test database configured in `phpunit.xml`.

Do not run destructive database commands against the development or production databases.

## 10. Deployment

The Laravel Core Service is deployed independently on Railway.

The production database is hosted separately as a PostgreSQL service within the Railway project.

Production environment variables and secrets are configured through Railway Variables.

Database migrations are executed in the production environment using:

```bash
php artisan migrate --force
```

## 11. Additional Documentation

For more details, refer to:

- [Development Environment](docs/development-environment.md)
- [Backend Documentation](docs/backend-documentation.md)
- [OpenAPI Specification](docs/openapi.yaml)
- [Postman Collection](docs/postman/Dawiny%20Laravel%20Core%20API%20(v1).postman_collection.json)
