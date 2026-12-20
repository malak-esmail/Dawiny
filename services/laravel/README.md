## Laravel Core Service – Development Environment

### 1. Overview

The Laravel Core service is part of the Dawiny Medication Management System.

It is responsible for managing the core patient and medication-related data and acts as the source of truth for its domain.

### 2. Technology Stack

| Component | Version / Configuration |
|---|---|
| Laravel | 13.48.0 |
| PHP | 8.4.29 |
| Composer | 2.8.x |
| Database | PostgreSQL 19.0 |
| Database Driver | PostgreSQL (`pgsql`) |
| Operating System | Windows |
| Local PHP Environment | Laravel Herd |

### 3. Project Structure

The Laravel service is located inside the monorepo:

```text
Dawiny/
└── services/
    └── laravel/
```

### 4. PHP Configuration

The Laravel service currently uses PHP 8.4.29 from Laravel Herd.

PHP executable:

```text
C:\Users\<username>\.config\herd\bin\php84\php.exe
```

The PostgreSQL extensions are enabled, including:

- `pdo_pgsql`
- `pgsql`

**Important:** Use the PHP 8.4.29 executable when running Laravel and Composer commands to ensure that the PostgreSQL driver is available.

### 5. Composer Configuration

Composer is available through Laravel Herd.

To ensure Composer runs using PHP 8.4.29, use:

```powershell
& "$env:USERPROFILE\.config\herd\bin\php84\php.exe" "$env:USERPROFILE\.config\herd\bin\composer.phar" --version
```

### 6. PostgreSQL Database Configuration

PostgreSQL 19.0 is installed locally and running as a Windows service.

The Laravel Core database configuration:

| Setting | Value |
|---|---|
| DB_CONNECTION | pgsql |
| DB_HOST | 127.0.0.1 |
| DB_PORT | 5432 |
| DB_DATABASE | dawiny_core |
| DB_USERNAME | dawiny_app |
| DB_PASSWORD | Set locally in `.env` |

The database is owned by the dedicated application user `dawiny_app`.

### 7. Environment Variables

Configure the following values in the local `.env` file:

```env
DB_CONNECTION=pgsql
DB_HOST=127.0.0.1
DB_PORT=5432
DB_DATABASE=dawiny_core
DB_USERNAME=dawiny_app
DB_PASSWORD=your_local_database_password
```

Never commit the actual `.env` file or database credentials to GitHub.

Use `.env.example` as the shared configuration template.

### 8. Database Connection Verification

To verify the PostgreSQL connection:

```powershell
& "$env:USERPROFILE\.config\herd\bin\php84\php.exe" artisan db:show
```

Expected configuration:

- Database: `dawiny_core`
- Driver: `pgsql`
- PostgreSQL Version: `19.0`
- Host: `127.0.0.1`
- Port: `5432`

### 9. Dependency Security

Symfony dependencies were updated using:

```powershell
& "$env:USERPROFILE\.config\herd\bin\php84\php.exe" "$env:USERPROFILE\.config\herd\bin\composer.phar" update "symfony/*"
```

Security verification:

```powershell
composer audit
```

The latest audit completed successfully:

```text
No security vulnerability advisories found.
```

### 10. Current Database Migration Status

The PostgreSQL database is connected successfully.

Current status:

- Database connection: Verified
- Existing application tables: 0
- Laravel migration table: Not created yet
- Default Laravel migrations: Not executed

Application-specific migrations will be designed according to the Dawiny Core database architecture before execution.

### 11. Useful Commands

Check Laravel version:

```powershell
& "$env:USERPROFILE\.config\herd\bin\php84\php.exe" artisan --version
```

Check database connection:

```powershell
& "$env:USERPROFILE\.config\herd\bin\php84\php.exe" artisan db:show
```

Check migration status:

```powershell
& "$env:USERPROFILE\.config\herd\bin\php84\php.exe" artisan migrate:status
```

Run security audit:

```powershell
composer audit
```
