# Dawiny Node.js Backend (`v2`) — API & Integration Documentation

Complete technical reference for the **Dawiny Node.js / Express.js / PostgreSQL** service aligned with the **final locked schema (`AI_Notifications_DB_Design.docx`)**, prepared for teammates on **Flutter**, **Angular Caregiver Dashboard**, **AI/OCR**, **.NET Identity**, **Laravel Core**, and **Cybersecurity**.

> **Important:** This document replaces the previous `v1` documentation (`CaregiverLinks`, `Prescriptions`, `medication_plans`, `medication_dose_logs`). Core clinical records now live strictly in **Laravel Core**, identity/passwords in **.NET Identity**, and pharmacy/orders in **.NET Pharmacy**.

---

## 1. Service Overview & Documentation Links

## Live Deployment (Node.js AI & Notifications v2)
- **Base URL:** `https://blissful-nature-production-8cb87cf0.up.railway.app`
- **Swagger UI:** `https://blissful-nature-production-8cb87cf0.up.railway.app/api-docs`
- **Health Check:** `https://blissful-nature-production-8cb87cf0.up.railway.app/api/health`


* **Owner:** Malak Ramadan (Node.js Backend & Angular Caregiver Dashboard)
* **Runtime & Stack:** Node.js 18+, Express.js, PostgreSQL 14+ (Neon-ready with `DB_SSL=true`), Zod validation, Swagger UI
* **Local Base URL:** `http://localhost:4000`
* **Health Check:** `http://localhost:4000/api/health`
* **Interactive Swagger UI:** `http://localhost:4000/api-docs`
* **OpenAPI 3.0.3 Spec:** `docs/openapi.yaml`
* **OpenAPI JSON:** `http://localhost:4000/api-docs.json`
* **Postman Collection (v2.1):** `docs/postman/postman_collection.json`
* **Hosted .NET Identity Service (team auth upstream):** `https://pharma-identity.runasp.net` (Swagger: `https://pharma-identity.runasp.net/swagger/index.html`)

### Service Ownership Boundary

This service owns **exactly 4 PostgreSQL tables** (using UUID cross-service references with no cross-DB foreign keys):

1. `ai_jobs` — Prescription OCR processing jobs (`pending`, `processing`, `review_required`, `confirmed`, `failed`, `cancelled`).
2. `ai_job_attempts` — Execution attempts (`1..5`) per job (`started`, `succeeded`, `failed`).
3. `notifications` — Recipient notifications with idempotency via `UNIQUE (source_event_id, recipient_user_id)`.
4. `notification_devices` — Active FCM push registration tokens per user (`android`, `ios`, `web`).

---

## 2. Standard Response & Error Format

### Success Response

```json
{
  "success": true,
  "data": {}
}
```

Paginated endpoints (e.g., `GET /api/v1/notifications`) also include a `meta` object:

```json
{
  "success": true,
  "data": [],
  "meta": {
    "total": 1,
    "limit": 20,
    "offset": 0
  }
}
```

### Error Response

```json
{
  "success": false,
  "error": {
    "code": "ERROR_CODE",
    "message": "Clear description of what failed.",
    "details": []
  }
}
```

### Error Codes Reference

* `400 Bad Request` — `VALIDATION_ERROR`, `INVALID_INPUT`, `CHECK_VIOLATION`
* `401 Unauthorized` — `INVALID_AUTH_CONTEXT` (missing/invalid `x-user-id`), `INVALID_INTERNAL_API_KEY` (missing/invalid `x-internal-api-key`)
* `403 Forbidden` — `FORBIDDEN` (caller does not own the resource and is not `admin`)
* `404 Not Found` — `NOT_FOUND`, `AI_JOB_NOT_FOUND`, `DEVICE_NOT_FOUND`, `NOTIFICATION_NOT_FOUND`
* `409 Conflict` — `DUPLICATE_RECORD`, `AI_JOB_ALREADY_CONFIRMED`, `INVALID_JOB_STATUS`
* `500 Internal Server Error` — `INTERNAL_SERVER_ERROR`
* `503 Service Unavailable` — `DB_UNAVAILABLE` (health check cannot reach PostgreSQL)

---

## 3. Authentication & Authorization

### User-Facing Routes (`/api/v1/*`) — Temporary Dev Header

Until central JWT verification from `.NET Identity.API` (`https://pharma-identity.runasp.net`) is wired in (`AUTH_MODE=header_dev`), pass:

```http
x-user-id: <uuid>
x-user-role: patient | caregiver | admin   (optional, defaults to patient)
```

* Users can read/confirm only their own AI jobs, deactivate only their own devices, and list/mark read only their own notifications (`admin` bypasses ownership checks).
* When JWT auth is finalized, only `src/middlewares/authContext.middleware.js` needs to be updated to verify `Authorization: Bearer <jwt>` and populate `req.user = { id, role }`.

### Service-to-Service Routes (`/internal/*`)

Internal endpoints (used by **Laravel Core** / **.NET Pharmacy**) require the shared secret header:

```http
x-internal-api-key: <INTERNAL_API_KEY>
```

---

## 4. API Endpoints Reference

### 4.1 Health

#### `GET /api/health`

Public endpoint (no auth header required). Verifies Express server and PostgreSQL connectivity.

* **`200 OK`:** `{ "success": true, "data": { "service": "dawiny-ai-notifications-backend", "status": "ok", "db": "connected", "timestamp": "..." } }`
* **`503 Service Unavailable`:** `{ "success": false, "error": { "code": "DB_UNAVAILABLE", "message": "..." } }`

---

### 4.2 AI Jobs (`/api/v1/ai/jobs`)

Requires `x-user-id`.

#### `POST /api/v1/ai/jobs`

Creates a prescription OCR job, records attempt `1` in `ai_job_attempts`, calls the AI extractor adapter (`mock` or `http`), and transitions the job to `review_required` (or `failed` on timeout/error).

**Body (JSON):**

| Field | Type | Required | Rules |
| :--- | :--- | :---: | :--- |
| `input_storage_key` | string | Yes | 3–500 chars (object storage key; never raw image bytes) |
| `patient_user_id` | UUID | No | Defaults to caller `x-user-id` |
| `prescription_id` | UUID \| null | No | Optional link to Laravel Core prescription |
| `max_attempts` | integer | No | `1..5` (default `5`) |
| `sample_text` | string | No | Max 4000 chars (used only in `mock` mode) |

**Response:** `201 Created` with the job object and `attempts[]`.

#### `GET /api/v1/ai/jobs/:id`

Retrieves an AI job and its ordered `attempts[]` history.

* **Path Params:** `id` (UUID)
* **Responses:** `200 OK`, `403 FORBIDDEN`, `404 AI_JOB_NOT_FOUND`.

#### `POST /api/v1/ai/jobs/:id/confirm`

Saves reviewed medication results and marks the job `confirmed`.

**Body (JSON):**

| Field | Type | Required | Rules |
| :--- | :--- | :---: | :--- |
| `prescription_id` | UUID \| null | No | Optional Core prescription UUID |
| `medications` | array | Yes | Min 1 item (`name` required; optional `strength`, `dose`, `frequency`, `duration`, `instructions`, `confidence`, `raw_text`) |
| `unreadable_parts` | string\[\] | No | Defaults to `[]` |
| `warnings` | string\[\] | No | Defaults to `[]` |

**Responses:** `200 OK` on confirmation; `409 AI_JOB_ALREADY_CONFIRMED` if already confirmed; `409 INVALID_JOB_STATUS` if `cancelled` or `failed`.

---

### 4.3 Push Devices (`/api/v1/devices`)

Requires `x-user-id`.

#### `POST /api/v1/devices/register`

Registers a new FCM device token or refreshes/reassigns an existing one (`ON CONFLICT (device_token)` upsert, sets `is_active = true` and `last_seen_at = NOW()`).

**Body (JSON):**

| Field | Type | Required | Rules |
| :--- | :--- | :---: | :--- |
| `platform` | enum | Yes | `android` \| `ios` \| `web` |
| `device_token` | string | Yes | 8–1024 chars |

**Response:** `201 Created` with the device row.

#### `DELETE /api/v1/devices/:id`

Soft-deactivates a registered push device (`is_active = false`).

* **Path Params:** `id` (UUID)
* **Responses:** `200 OK`, `403 FORBIDDEN`, `404 DEVICE_NOT_FOUND`.

---

### 4.4 Notifications (`/api/v1/notifications`)

Requires `x-user-id`.

#### `GET /api/v1/notifications`

Lists notifications for the authenticated `recipient_user_id` ordered by `created_at DESC`.

**Query Params:**

| Param | Type | Default | Rules |
| :--- | :--- | :---: | :--- |
| `status` | enum | — | `pending` \| `sent` \| `failed` \| `read` \| `cancelled` |
| `patient_user_id` | UUID | — | Optional filter by patient |
| `event_type` | string | — | Max 60 chars (e.g., `missed_dose_alert`, `order_status_update`) |
| `limit` | integer | `20` | `1..100` |
| `offset` | integer | `0` | `>= 0` |

**Response:** `200 OK` with `data: [...]` and `meta: { total, limit, offset }`.

#### `PATCH /api/v1/notifications/:id/read`

Marks a notification as `read` and sets `read_at` (safe to call repeatedly).

* **Path Params:** `id` (UUID)
* **Responses:** `200 OK`, `403 FORBIDDEN`, `404 NOTIFICATION_NOT_FOUND`.

---

### 4.5 Internal Event Ingestion (`/internal/events`)

Requires `x-internal-api-key`.

#### `POST /internal/events`

Idempotent ingestion endpoint for **Laravel Core** and **.NET Pharmacy** services. Deduplicates using `UNIQUE (source_event_id, recipient_user_id)`.

**Body (JSON):**

| Field | Type | Required | Rules |
| :--- | :--- | :---: | :--- |
| `source_event_id` | UUID | Yes | Unique ID of the originating event |
| `event_type` | string | Yes | 2–60 chars (e.g., `dose_reminder`, `missed_dose_alert`, `order_status_update`) |
| `recipient_user_id` | UUID | Yes | Target recipient UUID |
| `patient_user_id` | UUID \| null | No | Optional related patient UUID |
| `channel` | enum | No | `in_app` \| `push` \| `both` (default `both`) |
| `title` | string | Yes | 1–160 chars (generic, non-sensitive) |
| `body` | string | Yes | 1–2000 chars (generic, non-sensitive) |
| `related_entity_type` | string \| null | No | Max 40 chars (e.g., `dose_log`, `order`) |
| `related_entity_id` | UUID \| null | No | Related entity UUID |
| `scheduled_at` | ISO-8601 datetime \| null | No | Must include timezone offset |

**Responses:**

* **`201 Created`:** New notification inserted (`data.deduplicated: false`).
* **`200 OK`:** Duplicate event safely ignored (`data.deduplicated: true`, returns existing notification).

---

## 5. AI OCR Adapter Contract

Implemented in `src/services/aiExtractor.service.js`.

* **Mock Mode (default):** `AI_EXTRACTOR_MODE=mock` — returns deterministic sample output (supports `sample_text` for quick testing).
* **HTTP Mode (live Python/OCR service):**

  ```env
  AI_EXTRACTOR_MODE=http
  AI_EXTRACTOR_URL=<Rewan's deployed endpoint URL>
  AI_EXTRACTOR_API_KEY=<shared-secret-if-required>
  AI_EXTRACTOR_TIMEOUT_MS=8000
  ```

Expected JSON format matching Rewan's OCR output:

```json
{
  "medications": [
    {
      "name": "Vit C now",
      "dose": "",
      "frequency": "",
      "duration": "",
      "confidence": "medium",
      "raw_text": "Vit C now"
    }
  ],
  "unreadable_parts": [],
  "warnings": []
}
```

String confidence levels are normalized to numeric scores (`high` → `0.92`, `medium` → `0.72`, `low` → `0.45`). Non-empty `unreadable_parts` automatically appends a warning for human review.

---

## 6. Seeded Test UUIDs (`db/seed/001_seed.sql`)

| Entity | UUID | Notes |
| :--- | :--- | :--- |
| Patient 1 | `11111111-1111-4111-8111-111111111111` | Owner of sample AI job & device |
| Caregiver 1 | `33333333-3333-4333-8333-333333333333` | Recipient of sample notification |
| Sample AI Job | `aaaa1001-aaaa-4aaa-8aaa-aaaaaaaa1001` | Status: `review_required` |
| Sample AI Attempt | `bbbb1001-bbbb-4bbb-8bbb-bbbbbbbb1001` | Attempt #1: `succeeded` |
| Sample Notification | `99990001-9999-4999-8999-999999990001` | Event: `eeee0001-eeee-4eee-8eee-eeeeeeee0001` |
| Sample Device | `cccc1001-cccc-4ccc-8ccc-cccccccc1001` | Platform: `android` |

---

## 7. Automated Tests

Runs unit and stubbed-DB integration tests via Node's built-in `node:test` runner (Windows `cmd.exe` and Linux CI safe):

```bash
npm test
# or separately:
npm run test:unit
npm run test:integration
```

---

## 8. Environment Variables (`.env.example`)

| Variable | Description | Default / Example |
| :--- | :--- | :--- |
| `NODE_ENV` | Runtime environment | `development` |
| `PORT` | HTTP server port | `4000` |
| `CORS_ORIGIN` | Allowed origins (`*` or comma-separated) | `*` |
| `DATABASE_URL` | PostgreSQL URI (use `sslmode=verify-full` for Neon) | `postgresql://postgres:postgres@localhost:5432/dawiny_db` |
| `DB_SSL` | Enable TLS (`true` for Neon/Render) | `false` |
| `DB_POOL_MAX` | Max pool connections | `10` |
| `INTERNAL_API_KEY` | Shared secret for `/internal/events` | `replace_with_shared_internal_key` |
| `AI_EXTRACTOR_MODE` | `mock` or `http` | `mock` |
| `AI_EXTRACTOR_URL` | Python/OCR endpoint URL (when `http`) | `http://localhost:8000/api/v1/extract-prescription` |
| `AI_EXTRACTOR_API_KEY` | Optional Bearer token for AI service | `replace_with_shared_ai_key` |
| `AI_EXTRACTOR_TIMEOUT_MS` | AI request timeout in ms | `8000` |
| `AI_DEFAULT_MODEL` | Fallback model name recorded in `ai_job_attempts` | `gemini-3.8-flash` |
| `AUTH_MODE` | Auth mode (`header_dev`) | `header_dev` |