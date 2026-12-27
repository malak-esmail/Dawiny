# Laravel Core Service – Development Environment

This document describes the local development environment used for the Dawiny Laravel Core Service.

It covers the development tools, runtime versions, PostgreSQL configuration, environment variables, and commands required to run and verify the service locally.

## 1. Development Environment Overview

| Component | Configuration |
|---|---|
| Operating System | Windows |
| Local PHP Environment | Laravel Herd |
| PHP Version | 8.4.29 |
| Laravel Version | 13.49.0 |
| Composer Version | 2.11.4 |
| Database | PostgreSQL 19.0 |
| Database Driver | PostgreSQL (`pgsql`) |
| Repository Structure | Monorepo |

## 2. PHP Configuration

The Laravel Core Service uses PHP 8.4.29 provided by Laravel Herd.

### PHP Executable

The PHP executable is located at:

```text
C:\Users\<username>\.config\herd\bin\php84\php.exe
```

To verify the active PHP version:

```powershell
php -v
```

To ensure the Herd PHP 8.4 executable is used in the current PowerShell session:

```powershell
$env:Path = "C:\Users\<username>\.config\herd\bin\php84;$env:Path"
```

Replace `<username>` with your Windows username.

### Required PHP Extensions

The PostgreSQL extensions must be enabled:

- `pdo_pgsql`
- `pgsql`

Verify enabled extensions:

```powershell
php -m
```

## 3. Composer Configuration

The project uses Composer for PHP dependency management.

| Component | Version |
|---|---|
| Composer | 2.11.4 |
| PHP Runtime | 8.4.29 |

Verify Composer:

```powershell
composer --version
```

Install project dependencies:

```powershell
composer install
```

Check installed dependency versions:

```powershell
composer show
```

Check package security advisories:

```powershell
composer audit
```

## 4. PostgreSQL Configuration

The Laravel Core Service uses PostgreSQL as its primary relational database.

### Database Server

| Setting | Value |
|---|---|
| Database Engine | PostgreSQL |
| Version | 19.0 |
| Host | `127.0.0.1` |
| Port | `5432` |
| Database Name | `dawiny_core` |
| Database Username | `dawiny_app` |
| Laravel Connection | `pgsql` |

The local PostgreSQL service is managed through Windows Services.

### Required PHP Database Driver

Laravel connects to PostgreSQL through PDO.

The following extensions must be available:

```text
pdo_pgsql
pgsql
```

## 5. Environment Variables

The local environment configuration is stored in the `.env` file.

The `.env` file must not be committed to GitHub because it contains local configuration and sensitive credentials.

Use `.env.example` as the shared configuration template.

### Database Configuration

Configure the following variables in the local `.env` file:

```dotenv
DB_CONNECTION=pgsql
DB_HOST=127.0.0.1
DB_PORT=5432
DB_DATABASE=dawiny_core
DB_USERNAME=dawiny_app
DB_PASSWORD=your_local_database_password
```

### Application Configuration

```dotenv
APP_ENV=local
APP_DEBUG=true
APP_URL=http://127.0.0.1:8000
```

The application key should be generated locally:

```powershell
php artisan key:generate
```

### Identity JWT Configuration

Laravel validates access tokens issued by the external Identity Service.

The following configuration values are required:

```dotenv
IDENTITY_JWT_ISSUER=Dawiny.Identity
IDENTITY_JWT_AUDIENCE=Dawiny.Clients
IDENTITY_JWT_SECRET=your_identity_jwt_secret
```

The JWT secret must match the signing secret configured by the Identity Service.

Never commit the actual secret to the repository.

## 6. Database Connection Verification

To verify that Laravel can connect to PostgreSQL, run:

```powershell
php artisan db:show
```

To check the applied migrations:

```powershell
php artisan migrate:status
```

The local development database is:

```text
dawiny_core
```

The test database is configured separately in `phpunit.xml`:

```text
dawiny_core_test
```

Tests should use the dedicated test database rather than the development database.

## 7. Database Migrations

Database schema changes are managed through Laravel migrations.

Run pending migrations locally:

```powershell
php artisan migrate
```

Check migration status:

```powershell
php artisan migrate:status
```

Create a new migration:

```powershell
php artisan make:migration create_example_table
```

Do not use destructive migration commands against databases containing data.

In particular, avoid running `migrate:fresh` against the development or production database.

## 8. Running the Application

From the Laravel service directory:

```powershell
php artisan serve
```

The local application URL is:

```text
http://127.0.0.1:8000
```

The API routes use the `/api/v1` prefix.

## 9. Running Tests

The project uses Laravel's testing framework with PHPUnit.

Run all tests:

```powershell
php artisan test
```

The test environment uses the separate `dawiny_core_test` database configured in `phpunit.xml`.

The latest recorded local test run completed with:

- 66 tests passed
- 263 assertions

## 10. Useful Development Commands

| Purpose | Command |
|---|---|
| Check PHP version | `php -v` |
| Check Composer version | `composer --version` |
| List PHP extensions | `php -m` |
| Install dependencies | `composer install` |
| Check dependency security | `composer audit` |
| Check database connection | `php artisan db:show` |
| Check migration status | `php artisan migrate:status` |
| Run migrations | `php artisan migrate` |
| Start Laravel server | `php artisan serve` |
| Run tests | `php artisan test` |
| List API routes | `php artisan route:list --path=api/v1 -v` |
| Clear configuration cache | `php artisan config:clear` |

## 11. Important Notes

- Use PHP 8.4 for local development.
- Ensure Composer runs with the intended PHP executable.
- PostgreSQL must be running before executing database operations.
- Keep `.env` out of version control.
- Never commit database passwords, JWT secrets, or application keys.
- Keep the test database separate from the development database.
- Run migrations only after reviewing the migration files.
- Production environment variables are configured separately through Railway and must not be copied into local configuration.

---

**Related Documentation**

- [Main Project README](../README.md)
- [Backend Documentation](backend-documentation.md)
- [OpenAPI Specification](openapi.yaml)
- [Postman Collection](docs/postman/Dawiny%20Laravel%20Core%20API%20(v1).postman_collection.json)
