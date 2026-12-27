# Dawiny Laravel Core API — Documentation

Technical reference for the implemented **Dawiny Patient Core** service.

## 1. Service overview

- Service: Dawiny Laravel Core API
- Framework: Laravel 13.49.0
- PHP: 8.4.29 (local development environment)
- Composer: 2.11.4
- Database: PostgreSQL 19
- API prefix: `/api/v1`
- Architecture: REST API, database-per-service

### Base URLs

| Environment | URL |
|---|---|
| Local | `http://127.0.0.1:8000` |
| Production | `https://dawiny-production.up.railway.app` |
| Core Swagger | `https://dawiny-production.up.railway.app/docs` |
| Identity API | `https://pharma-identity.runasp.net` |
| Identity Swagger | `https://pharma-identity.runasp.net/swagger/index.html` |

Health check: `GET /api/v1/health`

## 2. Service boundaries

Laravel Core owns patient profiles and patient clinical data: conditions, allergies, and medical history events. It does not own user credentials/login, pharmacy inventory, reservations, or orders.

| Domain | Owner |
|---|---|
| User credentials, login, access-token issuance | .NET Identity |
| Patient profile and patient medical records | Laravel Core |
| AI/OCR processing and notifications | Node.js |
| Pharmacy branches, inventory, reservations, orders | .NET Pharmacy |

Each microservice owns its own database. There are no cross-service database foreign keys. Cross-service identifiers are logical UUID references.

## 3. Authentication: how to use Core

**Core does not provide a login endpoint.** Login and token issuance belong to the external .NET Identity service.

### Get an access token
1. Register or log in through the Identity service:
   `https://pharma-identity.runasp.net/swagger/index.html`
2. Copy the access token from the response.

### Option A: Swagger UI
1. Open the Core Swagger UI:
   - Production: `https://dawiny-production.up.railway.app/docs`
   - Local: `http://127.0.0.1:8000/docs`
2. In **Servers**, choose the server that matches the page you opened.
3. Click **Authorize**, paste the token only (without the word `Bearer`), click **Authorize**, then **Close**.
4. Open an endpoint, click **Try it out**, edit the request if needed, then click **Execute**.

### Option B: Postman
1. Set the collection variable `accessToken` to your token (or set it in your Postman environment).
2. Protected requests send it as `Authorization: Bearer {{accessToken}}`.

### Notes
Laravel validates the JWT and derives the external user UUID from the token's `sub` claim. The client must not submit or choose `user_id` to select a patient.

Tokens without an expiry (`exp`) claim are rejected.

`GET /api/v1/health` is public. All other endpoints require a valid Identity-issued JWT. A `401` response means the token is missing, invalid, or expired.

## 4. Endpoints

Base path: `/api/v1`.

| Module | Method | Endpoint | Auth |
|---|---|---|---|
| Health | GET | `/api/v1/health` | Public |
| Identity diagnostic | GET | `/api/v1/test-identity` | Bearer |
| Patient Profile | GET | `/api/v1/patient-profile` | Bearer |
| Patient Profile | POST | `/api/v1/patient-profile` | Bearer |
| Patient Profile | PATCH | `/api/v1/patient-profile` | Bearer |
| Conditions | GET | `/api/v1/patient-conditions` | Bearer |
| Conditions | POST | `/api/v1/patient-conditions` | Bearer |
| Conditions | PATCH | `/api/v1/patient-conditions/{id}` | Bearer |
| Conditions | DELETE | `/api/v1/patient-conditions/{id}` | Bearer |
| Allergies | GET | `/api/v1/patient-allergies` | Bearer |
| Allergies | POST | `/api/v1/patient-allergies` | Bearer |
| Allergies | PATCH | `/api/v1/patient-allergies/{id}` | Bearer |
| Allergies | DELETE | `/api/v1/patient-allergies/{id}` | Bearer |
| Medical History | GET | `/api/v1/patient-medical-history-events` | Bearer |
| Medical History | POST | `/api/v1/patient-medical-history-events` | Bearer |
| Medical History | PATCH | `/api/v1/patient-medical-history-events/{id}` | Bearer |
| Medical History | DELETE | `/api/v1/patient-medical-history-events/{id}` | Bearer |

### Health

`GET /api/v1/health` is a public reachability check.

### Identity diagnostic

`GET /api/v1/test-identity` is a protected diagnostic endpoint for confirming that the Core API accepts an Identity-issued JWT. Review whether this diagnostic route should remain enabled in production.

### Patient Profile

- `GET` returns the authenticated patient's profile and related conditions, allergies, and medical history events.
- `POST` creates the authenticated patient's profile.
- `PATCH` partially updates that profile.

Current fields:
- `date_of_birth`: optional; future dates are rejected.
- `gender`: optional; allowed values are `female`, `male`, `prefer_not_to_say`.
- `height_cm`, `weight_kg`: optional; greater than 0, maximum 999.99 and 9999.99.
- `conditions_disclosure`: `unknown`, `none`, `has_conditions`, `not_sure`.
- `allergies_disclosure`: `unknown`, `none`, `has_allergies`, `not_sure`.
- `medical_notes`: optional.

A patient can create only one profile. A duplicate profile creation returns `409 Conflict`. The API rejects an invalid gender value and a future date of birth with `422 Unprocessable Entity`.

`user_id` is derived from the Identity token and is not a client-controlled field.

Example create body:
```json
{
  "date_of_birth": "2002-04-18",
  "gender": "prefer_not_to_say",
  "height_cm": 165,
  "weight_kg": 60,
  "conditions_disclosure": "none",
  "allergies_disclosure": "unknown",
  "medical_notes": null
}
```

### Patient Conditions

Fields:
- `condition_name`: required, maximum 150 characters.
- `condition_code`: optional, maximum 50 characters.
- `details`: optional, nullable text; maximum 5000 characters.

Example:
```json
{
  "condition_code": "HTN",
  "condition_name": "Hypertension",
  "details": "Patient-provided details"
}
```

Conditions are scoped to the authenticated patient's profile and unique per patient by condition name.

### Patient Allergies

Fields:
- `allergen_type`: `medication`, `food`, or `other`.
- `allergen_name`: required, maximum 200 characters.
- `reaction_details`: optional; maximum 5000 characters.
- `severity`: `mild`, `moderate`, `severe`, or `null`.

Example:
```json
{
  "allergen_type": "food",
  "allergen_name": "Peanuts",
  "reaction_details": "Skin rash",
  "severity": "moderate"
}
```

No Known Allergies is represented by `allergies_disclosure = none` in the patient profile, not by creating a placeholder allergy row.

### Patient Medical History Events

Fields:
- `event_type`: `surgery`, `hospitalization`, or `treatment`.
- `description`: required string; maximum 5000 characters.
- `occurred_on`: required when `occurred_year` is not provided; nullable; must use `YYYY-MM-DD` format and cannot be in the future.
- `occurred_year`: required when `occurred_on` is not provided; nullable integer from 1900 through the current calendar year. Future years are rejected.
- `notes`: optional, nullable string; maximum 5000 characters.

Provide exactly one non-empty value for `occurred_on` or `occurred_year`; they cannot both contain values. The other field may be sent as `null`. When a PATCH changes from date precision to year precision (or vice versa), explicitly clear the previous field with `null`. The same date/year exclusivity and future-date/year restrictions are enforced during updates.

- "Today" and the current year are evaluated in Africa/Cairo time.

Example:
```json
{
  "event_type": "surgery",
  "description": "Example procedure",
  "occurred_on": "2021-06-10",
  "occurred_year": null,
  "notes": null
}
```

## 5. Validation and response behavior

- Primary identifiers use UUIDs.
- Patient-owned resources are scoped through the authenticated patient's profile.
- Conditions are unique per patient by condition name; attempting to add a duplicate returns `422 Unprocessable Entity`.
- Condition `condition_name` is required (maximum 150 characters), `condition_code` is optional (maximum 50 characters), and `details` is optional/nullable (maximum 5000 characters).
- Allergies are unique per patient by allergen type and allergen name.
- Allergy type: `medication`, `food`, `other`.
- Allergy severity: nullable or `mild`, `moderate`, `severe`.
- Medical history event type: `surgery`, `hospitalization`, `treatment`.
- Medical history `description` is required (maximum 5000 characters); `notes` is optional/nullable (maximum 5000 characters).
- Exactly one non-empty value must be provided for `occurred_on` or `occurred_year`; both cannot contain values.
- `occurred_on` must use `YYYY-MM-DD`; `occurred_year` must be an integer from 1900 through the current calendar year.
- Medical history dates/years cannot be in the future.
- Deleting a patient profile cascades to its patient-owned medical data.

Response formats:
- `height_cm` and `weight_kg` are returned as strings, for example `"165.00"`.
- `date_of_birth` and `occurred_on` are returned as date-time strings, for example `2002-04-18T00:00:00.000000Z`.
- A non-UUID `{id}` returns `404 Not Found`.

Typical status codes:
- `200 OK`: successful read, update, or delete.
- `201 Created`: successful create.
- `401 Unauthorized`: missing, invalid, or expired token.
- `404 Not Found`: profile/resource not found for this patient.
- `409 Conflict`: duplicate patient profile.
- `422 Unprocessable Entity`: validation failure.

Most responses use a JSON envelope with `success`, optional `message`, and `data`.

## 6. Postman setup

1. Import `docs/postman/Dawiny Laravel Core API (v1).postman_collection.json`.
2. Set `baseUrl` to either the production URL above or `http://127.0.0.1:8000`.
3. Obtain an access token from the external Identity service and set `accessToken`.
4. Run `Health Check` first. Then run `Test Identity Authentication` to check the token.
5. Create/fetch the patient profile before managing conditions, allergies, or history.
6. For update/delete requests, set the matching `conditionId`, `allergyId`, or `eventId` collection variable to an existing resource UUID.

The collection includes only Laravel Core requests. It does not duplicate Identity login/register, password, OTP, or address endpoints.

## 7. Local development

Requirements: PHP 8.4.x, Composer 2.x, PostgreSQL, and Git.

From `services/laravel`:
```bash
composer install
cp .env.example .env
php artisan key:generate
php artisan migrate
php artisan serve
```

Configure local PostgreSQL and Identity JWT verification variables in `.env` using the project's actual variable names. Never commit `.env` or share secrets.

## 8. Automated tests

The reported test result for this implementation was **75 tests passed, 277 assertions**.

The PHPUnit configuration uses a dedicated `dawiny_core_test` database, separate from `dawiny_core`. Run:
```bash
php artisan test
```

Do not point automated tests at development or production data. Do not run destructive commands such as `migrate:fresh` against a database containing data you need.

## 9. Deployment

Production API base URL: `https://dawiny-production.up.railway.app`

Health check:
`https://dawiny-production.up.railway.app/api/v1/health`

The hosted API and health endpoint were verified during deployment. The Swagger UI is served at `/docs`, and the OpenAPI specification is served at `/openapi.yaml` when these routes are deployed. The OpenAPI source file is available in this package at `docs/openapi.yaml`.

## 10. Security notes

- Use HTTPS for deployed traffic.
- Never commit `.env`, JWT signing secrets, private keys, API keys, or access tokens.
- Derive patient ownership from the validated token, not request-body identifiers.
- Keep each microservice database isolated.
- Avoid logging access tokens or sensitive patient/medical information.
- Review diagnostic endpoints before production release.

## 11. Scope

This documentation covers the implemented Patient Core endpoints above. It does not claim that future medication, prescription, dose tracking, adherence, or safety-check modules are already implemented in this API. Document those modules when their routes, requests, responses, and tests are implemented and verified.
