# Dawiny Node.js Backend — API & Integration Documentation

Complete technical reference for the **Dawiny Node.js / Express.js / PostgreSQL** backend service  prepared for teammates **Flutter**, **Angular Caregiver Dashboard**, **AI/OCR**, **.NET Identity**, **Laravel Core**, and **Cybersecurity** .

---

## 1. Service Overview & Documentation Links

* **Owner:** Malak Ramadan (Node.js Backend & Angular Caregiver Dashboard)
* **Runtime & Stack:** Node.js 18+, Express.js, PostgreSQL 14+ (Neon-ready with `DB_SSL=true`), Zod validation, Multer uploads, Swagger UI
* **Local Base URL:** `http://localhost:4000`
* **Health Check:** `http://localhost:4000/api/health`
* **Interactive Swagger UI:** `http://localhost:4000/api-docs`
* **OpenAPI 3.0.3 Spec:** `docs/openapi.yaml`
* **Postman Collection (v2.1):** `docs/postman/postman_collection.json`
* **Hosted .NET Identity Service (team auth upstream):** `https://pharma-identity.runasp.net` (Swagger: `https://pharma-identity.runasp.net/swagger/index.html`)

> **Scope Split:** This service owns **Caregiver Dashboard APIs**, **Notifications & event orchestration**, and **app-facing AI integration endpoints** (starting with Prescription OCR scan → review → confirm).

---

## 2. Standard Response & Error Format

### Success Response

```json
{
  "success": true,
  "message": "Human-readable status message.",
  "data": {}
}
```

### Error Response

```json
{
  "success": false,
  "error": {
    "code": "ERROR_CODE",
    "message": "Clear description of what failed."
  }
}
```

Common HTTP status codes:

* `200 OK` — Successful read or update
* `201 Created` — Resource created (`link`, `notification`, `prescription`)
* `400 Bad Request` — Validation error (Zod) or invalid file type (`INVALID_FILE_TYPE`)
* `401 Unauthorized` — Missing or invalid caller identity (`MISSING_AUTH_CONTEXT`)
* `403 Forbidden` — Caller lacks object-level access (`FORBIDDEN`)
* `404 Not Found` — Record does not exist (e.g., `NOTIFICATION_NOT_FOUND`)
* `409 Conflict` — Duplicate/invalid state transition (e.g., `ALREADY_CONFIRMED`)
* `500 Internal Server Error` — Unhandled server or database error

---

## 3. Authentication & Authorization

### Current Mode: Temporary Dev Header

All routes under `/api/caregivers`, `/api/notifications`, and `/api/prescriptions` require caller identity via HTTP headers:

```http
x-user-id: <uuid>
x-user-role: Patient | Caregiver | Admin   (optional)
```

### Object-Level Authorization Rules

* **Patient** can access and modify only their own notifications and prescriptions.
* **Caregiver** can access a patient's notifications/prescriptions **only** when their `caregiver_links` row has `status = 'Active'`.
* A `Pending` or `Revoked` caregiver receives `403 FORBIDDEN`.
* Missing `x-user-id` returns `401 MISSING_AUTH_CONTEXT`.

### Planned Migration to .NET Identity JWT

Once the `.NET` Identity Service (`https://pharma-identity.runasp.net`) includes `Role` claims (including `Caregiver`), only `src/middlewares/authContext.middleware.js` needs to be replaced so it verifies the `Authorization: Bearer <jwt>` token and sets `req.auth = { userId, role }`.

---

## 4. API Endpoints Reference

### Run Automated Tests
Runs 21 unit and integration tests using Node's built-in `node:test` runner (no live database required):
```bash
npm test 
```
### 4.1 Health

#### `GET /api/health`

Public endpoint (no auth header required). Verifies Express server and PostgreSQL connectivity.

**Response `200`:**

```json
{
  "success": true,
  "message": "Dawiny backend is healthy.",
  "data": {
    "status": "ok",
    "dbConnected": true,
    "serverTime": "2026-12-20T07:30:51.544Z"
  }
}
```

---

### 4.2 Caregivers (`/api/caregivers`)

All endpoints require `x-user-id`.

#### `POST /api/caregivers/links`

Creates a caregiver-to-patient link request (starts as `Pending`).

**Body (JSON):**

| Field | Type | Required | Rules |
| :--- | :--- | :---: | :--- |
| `patientUserId` | UUID | Yes | Cannot equal `caregiverUserId` |
| `caregiverUserId` | UUID | Yes | Cannot equal `patientUserId` |
| `relationship` | string | Yes | 2–50 chars (e.g., `"Daughter"`, `"Son"`) |
| `permissionLevel` | enum | No | `ViewOnly` (default) \| `FullManage` |
| `canViewSchedule` | boolean | No | Optional scoped flag |
| `canOrder` | boolean | No | Optional scoped flag |
| `pairingCode` | string | No | 4–20 chars |

**Response:** `201 Created` with the created link object.

#### `GET /api/caregivers/:caregiverId/patients`

Lists patients linked to a caregiver.

**Path Params:** `caregiverId` (UUID)\
**Query Params:** `status` (optional): `Pending` | `Active` | `Revoked`

**Response:** `200 OK` with the list of linked patients and link metadata.

#### `PATCH /api/caregivers/links/:linkId`

Approves, revokes, or updates permissions on an existing caregiver link.

**Path Params:** `linkId` (UUID)\
**Body (JSON — provide at least one field):**

| Field | Type | Rules |
| :--- | :--- | :--- |
| `status` | enum | `Active` \| `Revoked` |
| `permissionLevel` | enum | `ViewOnly` \| `FullManage` |
| `canViewSchedule` | boolean | Optional |
| `canOrder` | boolean | Optional |

**Response:** `200 OK` with the updated link object.

---

### 4.3 Notifications (`/api/notifications`)

All endpoints require `x-user-id`.

Allowed `type` values: `Order`, `Approval`, `MedReminder`, `Rx`, `MissedDose`, `System`.

#### `GET /api/notifications`

Lists notifications for a patient (accessible by the patient or an `Active` caregiver).

**Query Params:**

| Param | Type | Default | Rules |
| :--- | :--- | :---: | :--- |
| `userId` | UUID | caller | Target patient UUID |
| `unread` | boolean string | — | `'true'` or `'false'` |
| `type` | enum | — | One of the 6 notification types |
| `limit` | integer | `25` | 1–100 |
| `offset` | integer | `0` | ≥ 0 |

**Response:** `200 OK` with matching notifications.

#### `POST /api/notifications`

Creates a notification triggered by a medication, order, or prescription event.

**Body (JSON):**

| Field | Type | Required | Rules |
| :--- | :--- | :---: | :--- |
| `userId` | UUID | Yes | Target recipient user |
| `title` | string | Yes | 2–150 chars |
| `body` | string | Yes | 2–1000 chars |
| `type` | enum | Yes | One of the 6 notification types |
| `referenceId` | UUID \| null | No | Related entity ID (e.g., prescription ID) |

**Response:** `201 Created`.

#### `PATCH /api/notifications/:id/read`

Marks a notification as read (enforces object-level authorization).

**Path Params:** `id` (UUID)

**Responses:** `200 OK`, `403 FORBIDDEN`, or `404 NOTIFICATION_NOT_FOUND`.

---

### 4.4 Prescriptions (`/api/prescriptions`)

All endpoints require `x-user-id`.

#### `POST /api/prescriptions/scan`

Uploads a prescription image/PDF (`multipart/form-data`), runs extraction (`mock` or `http`), and stores the result as a draft (`needs_review`) or `failed`.

**Allowed File Types:** `image/jpeg`, `image/png`, `image/webp`, `application/pdf` (field name: `image`). Unsupported MIME types return `400 INVALID_FILE_TYPE`.

**Form Fields:**

| Field | Type | Required | Rules |
| :--- | :--- | :---: | :--- |
| `image` | File | Yes | `.jpg`, `.png`, `.webp`, or `.pdf` |
| `patientUserId` | UUID | No | Defaults to caller `x-user-id` |
| `doctorName` | string | No | Max 150 chars |
| `issuedDate` | string | No | Format `YYYY-MM-DD` |
| `mockScenario` | enum | No | Mock mode only: `normal` \| `low_confidence` \| `timeout` \| `error` |

**Response:** `201 Created` containing `id`, `originalImageUrl`, `originalFilename`, `mimeType`, `fileSizeBytes`, `rawOcrText`, `status`, and extracted `items[]`.

#### `GET /api/prescriptions/:id`

Retrieves a single prescription and its extracted `items[]`.

**Path Params:** `id` (UUID)\
**Responses:** `200 OK`, `403 FORBIDDEN`, `404 Not Found`.

#### `PATCH /api/prescriptions/:id/confirm`

Transactionally confirms a `needs_review` prescription draft:

1. Updates prescription status to `confirmed`.
2. Creates corresponding `medication_plans` rows.
3. Generates initial `medication_dose_logs`.
4. Creates an `Rx` notification for the patient.

**Path Params:** `id` (UUID)\
**Body (JSON):**

| Field | Type | Required | Rules |
| :--- | :--- | :---: | :--- |
| `doctorName` | string \| null | No | Max 150 chars |
| `issuedDate` | string \| null | No | `YYYY-MM-DD` |
| `items` | array | Yes | Min 1 item (see below) |

Each object in `items[]`:

| Field | Type | Required | Rules |
| :--- | :--- | :---: | :--- |
| `itemId` | UUID | Yes | Existing `prescription_items.id` |
| `selectedCatalogId` | UUID | Yes | Verified medicine UUID |
| `medicineName` | string | Yes | 1–150 chars |
| `strength` | string \| null | No | Max 80 chars |
| `dose` | string | Yes | 1–100 chars |
| `frequencyHours` | integer | Yes | 1–168 |
| `durationType` | enum | No | `Days` (default) \| `Strips` \| `Ongoing` |
| `durationValue` | integer \| null | No | 1–365 |
| `firstDoseAt` | ISO-8601 datetime | No | Includes timezone offset |
| `isSelected` | boolean | No | Defaults to `true` |

**Responses:** `200 OK` on first confirmation; `409 ALREADY_CONFIRMED` if already confirmed.

---

## 5. AI Prescription OCR Adapter Contract

Implemented in `src/services/prescriptionExtractor.service.js`.

* **Mock Mode (default):** `AI_EXTRACTOR_MODE=mock` — does **not** read the uploaded image pixels; returns deterministic sample payloads so upload/review/confirm flows can be tested before the AI service is deployed.
* **HTTP Mode (live Python/OCR service):**

  ```env
  AI_EXTRACTOR_MODE=http
  AI_EXTRACTOR_URL=http://ai-service:8000/api/v1/extract-prescription
  AI_EXTRACTOR_API_KEY=<shared-secret>
  AI_EXTRACTOR_TIMEOUT_MS=8000
  ```

Expected JSON response from the Python/OCR service:

```json
{
  "rawOcrText": "Rx: Augmentin 1g - 1 tab every 12 hrs for 7 days",
  "doctorName": "Dr. ...",
  "issuedDate": "2026-12-20",
  "items": [
    {
      "medicine": "Augmentin 1g",
      "strength": "1000 mg",
      "dose": "1 tablet",
      "frequency": "Every 12 hours",
      "duration": "7 days",
      "candidates": [
        { "catalogId": "aaaa0001-aaaa-4aaa-8aaa-aaaaaaaa0001", "name": "Augmentin 1g", "confidenceScore": 0.94 }
      ],
      "uncertaintyFlags": []
    }
  ]
}
```

If the AI service times out or fails, the scan is saved with `status = "failed"` and a readable `failureReason`.

---

## 6. Seeded Test UUIDs (`db/seed/001_seed.sql`)

| Entity | UUID | Details |
| :--- | :--- | :--- |
| Patient 1 (Ahmed Hassan) | `11111111-1111-4111-8111-111111111111` | Standard patient |
| Patient 2 (Fatma Mahmoud) | `22222222-2222-4222-8222-222222222222` | ManagedPatient |
| Caregiver 1 (Mona Hassan) | `33333333-3333-4333-8333-333333333333` | **Active** (`FullManage`) → Ahmed |
| Caregiver 2 (Youssef Ali) | `44444444-4444-4444-8444-444444444444` | **Pending** (`ViewOnly`) → Fatma |
| Active Link (Mona ↔ Ahmed) | `bbbb0001-bbbb-4bbb-8bbb-bbbbbbbb0001` | `Active` |
| Pending Link (Youssef ↔ Fatma) | `bbbb0002-bbbb-4bbb-8bbb-bbbbbbbb0002` | `Pending` |
| Sample Prescription (`needs_review`) | `cccc0001-cccc-4ccc-8ccc-cccccccc0001` | Belongs to Ahmed |
| Sample Prescription Item | `dddd0001-dddd-4ddd-8ddd-dddddddd0001` | Augmentin 1g candidate |
| Sample Unread Notification | `99990001-9999-4999-8999-999999990001` | Belongs to Ahmed |
| Catalog: Augmentin 1g | `aaaa0001-aaaa-4aaa-8aaa-aaaaaaaa0001` | Trusted medicine |
| Catalog: Panadol Extra | `aaaa0003-aaaa-4aaa-8aaa-aaaaaaaa0003` | Trusted medicine |
| Catalog: Concor 5mg | `aaaa0005-aaaa-4aaa-8aaa-aaaaaaaa0005` | Trusted medicine |

---

## 7. Verification Matrix (Swagger UI & Postman)

The following checks have been verified against live Neon PostgreSQL:

* `GET /api/health` → `200 OK` (`dbConnected: true`)
* `GET /api/notifications` (missing `x-user-id`) → `401 MISSING_AUTH_CONTEXT`
* `GET /api/notifications` (Pending caregiver Youssef → Fatma) → `403 FORBIDDEN`
* `PATCH /api/notifications/:id/read` (nonexistent ID) → `404 NOTIFICATION_NOT_FOUND`
* `POST /api/prescriptions/scan` (`.txt` file) → `400 INVALID_FILE_TYPE`
* `POST /api/prescriptions/scan` (`.webp`, `mockScenario=low_confidence`) → `201 Created` (`needs_review`)
* `GET /api/prescriptions/:id` → `200 OK`
* `PATCH /api/prescriptions/:id/confirm` → `200 OK` (1st call), `409 ALREADY_CONFIRMED` (2nd call)

---

## 8. Planned Extensions (Next Sprints)

| Planned Endpoint / Module | Purpose | Dependency |
| :--- | :--- | :--- |
| `POST /api/notifications/devices` | Register FCM/APNs push device tokens | Flutter (Donia) |
| `GET /api/prescriptions` | Paginated prescription history list | Flutter / Dashboard |
| `POST /api/safety/interactions/explain` | Plain-language explanation of deterministic DDI results | AI (Rewan) + Laravel (Menna) |
| `POST /api/internal/events/dose-alert` | Internal webhook from Laravel for missed-dose alerts | Laravel (Menna) |
| `medicineCatalog.service.js` | Adapter for EDA / openFDA / RxNorm catalog sync | Shared DB ownership |
| `drugInteraction.service.js` | Adapter backed by `drug_interaction_cache` (DDInter 2.0 / DrugBank) | Shared DB ownership |
| JWT verification in `authContext.middleware.js` | Replace dev `x-user-id` header with Bearer JWT verification | .NET Identity (Malak Esmail) |

---

## 9. Environment Variables (`.env.example`)

| Variable | Description | Default / Example |
| :--- | :--- | :--- |
| `PORT` | HTTP server port | `4000` |
| `NODE_ENV` | Runtime environment | `development` |
| `DATABASE_URL` | PostgreSQL connection URI | `postgresql://...` (use `sslmode=verify-full` for Neon) |
| `DB_SSL` | Enable TLS for hosted Postgres | `true` (Neon) / `false` (local) |
| `AI_EXTRACTOR_MODE` | `mock` or `http` | `mock` |
| `AI_EXTRACTOR_URL` | Python/OCR service URL (when `http`) | `http://ai-service:8000/api/v1/extract-prescription` |
| `AI_EXTRACTOR_API_KEY` | Shared secret header for AI service | — |
| `AI_EXTRACTOR_TIMEOUT_MS` | AI request timeout in ms | `8000` |