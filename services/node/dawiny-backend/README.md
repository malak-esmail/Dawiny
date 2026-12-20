# Dawiny Node.js Backend Foundation

Node.js, Express.js, and PostgreSQL backend foundation for **Dawiny**, covering:

* **CaregiverLinks** — link patients and caregivers, consent approval/revocation, scoped permissions (`ViewOnly` / `FullManage`).
* **Notifications** — reminders, alerts, read status, filtering (`unread` / `type`), and object-level authorization checks.
* **Prescriptions & PrescriptionItems** — `multipart/form-data` image upload via `multer` (MIME + size validation), mockable AI extraction service layer (`uploaded` → `processing` → `needs_review` / `failed`), and transactional confirmation into `medication_plans`, `medication_dose_logs`, and an `Rx` notification.

Aligned with the **Dawiny v2 relational schema** (`Dawiny_Updated.drawio.xml`) and the team ownership split: Node.js owns Caregiver Dashboard APIs, notification/event orchestration, and app-facing AI integration endpoints.

---

## Project Structure

```text
dawiny-backend/
├── db/
│   ├── migrations/
│   │   └── 001_initial_schema.sql
│   ├── seed/
│   │   └── 001_seed.sql
│   ├── migrate.js
│   └── seed.js
├── docs/
│   ├── openapi.yaml                        # OpenAPI 3.0 spec served by Swagger UI
│   └── postman/
│       └── postman_collection.json         # Importable Postman v2.1 collection
├── src/
│   ├── config/                             # env.js, db.js
│   ├── controllers/                        # HTTP handlers
│   ├── middlewares/                        # auth context, object-level authz, multer upload, zod validation, error handler
│   ├── routes/                             # /api/health, /api/caregivers, /api/notifications, /api/prescriptions
│   ├── services/                           # Business logic + mockable prescriptionExtractor.service.js
│   ├── utils/                              # AppError, response helpers, asyncHandler
│   ├── validators/                         # Zod request schemas
│   ├── app.js                              # Express app + Swagger UI (/api-docs)
│   └── server.js                           # Server bootstrap + graceful shutdown
├── .env.example
├── .gitignore
├── package.json
└── README.md
```

---

## Setup Steps

1. **Install dependencies** (Node.js 18+ and PostgreSQL 14+ or a hosted Postgres DB such as Neon):

   ```bash
   npm install
   ```

2. **Create `.env` from `.env.example`:**

   ```bash
   cp .env.example .env
   ```

   * **Hosted PostgreSQL (e.g., Neon — recommended):** Paste your connection string into `DATABASE_URL` and set `DB_SSL=true`. To silence `pg` SSL alias warnings, use `sslmode=verify-full` in the query string.
   * **Local PostgreSQL:** Create a database named `dawiny_db`, set `DATABASE_URL=postgresql://postgres:YOUR_PASSWORD@localhost:5432/dawiny_db`, and keep `DB_SSL=false`.

3. **Run database migration & seed** (both scripts are idempotent):

   ```bash
   npm run db:migrate
   npm run db:seed
   ```

4. **Start the server:**

   ```bash
   npm run dev
   ```

   * **Health check:** `http://localhost:4000/api/health`
   * **Interactive Swagger UI:** `http://localhost:4000/api-docs`

---

## Auth Mode (Temporary Dev Header)

> **Caregiver Onboarding Note (MVP):** Caregiver account credentials are managed strictly by the `.NET` Identity Service (never stored in Node.js). For MVP, patients may provision an initial caregiver login; replacing this with an invite/OTP password-setup flow is recommended for production.


Until central JWT claims (`Role` including `Caregiver`) are finalized in the **.NET Identity Service** (`https://pharma-identity.runasp.net`), protected routes read caller identity from:

```http
x-user-id: <uuid>
x-user-role: Patient | Caregiver | Admin   (optional)
```

To switch to production JWT verification later, update only `src/middlewares/authContext.middleware.js` so it verifies the Bearer token and sets `req.auth = { userId, role }`.

### Seeded Test UUIDs

| Entity | UUID | Notes |
| :--- | :--- | :--- |
| Patient 1 (Ahmed Hassan) | `11111111-1111-4111-8111-111111111111` | Standard patient |
| Patient 2 (Fatma Mahmoud) | `22222222-2222-4222-8222-222222222222` | ManagedPatient |
| Caregiver 1 (Mona Hassan) | `33333333-3333-4333-8333-333333333333` | **Active** (`FullManage`) link to Ahmed |
| Caregiver 2 (Youssef Ali) | `44444444-4444-4444-8444-444444444444` | **Pending** (`ViewOnly`) link to Fatma |
| Active Link (Mona ↔ Ahmed) | `bbbb0001-bbbb-4bbb-8bbb-bbbbbbbb0001` | `Active` |
| Pending Link (Youssef ↔ Fatma) | `bbbb0002-bbbb-4bbb-8bbb-bbbbbbbb0002` | `Pending` |
| Sample Prescription (`needs_review`) | `cccc0001-cccc-4ccc-8ccc-cccccccc0001` | Belongs to Ahmed |
| Sample Prescription Item | `dddd0001-dddd-4ddd-8ddd-dddddddd0001` | Augmentin 1g candidate |
| Sample Unread Notification | `99990001-9999-4999-8999-999999990001` | Belongs to Ahmed |
| Catalog: Augmentin 1g | `aaaa0001-aaaa-4aaa-8aaa-aaaaaaaa0001` | Trusted medicine |
| Catalog: Panadol Extra | `aaaa0003-aaaa-4aaa-8aaa-aaaaaaaa0003` | Trusted medicine |
| Catalog: Concor 5mg | `aaaa0005-aaaa-4aaa-8aaa-aaaaaaaa0005` | Trusted medicine |

---

## Testing With Swagger UI or Postman

* **Swagger UI:** Open `http://localhost:4000/api-docs`, click **Authorize**, enter a seeded UUID under `DevUserIdHeader`, and run any endpoint directly in the browser.
* **Postman:** Import `docs/postman/postman_collection.json` (all UUIDs are pre-configured as collection variables).
  * For `POST /api/prescriptions/scan`, select **Body → form-data**, hover the `image` field, choose **File**, and pick any `.jpg`/`.png`/`.webp`/`.pdf` (or a `.txt` file to test the `400 INVALID_FILE_TYPE` rejection).
  * Use `mockScenario` values `normal`, `low_confidence`, `timeout`, or `error` while `AI_EXTRACTOR_MODE=mock`.
  * Confirming the same prescription twice returns `409 ALREADY_CONFIRMED`—scan a new image to test a fresh `200` confirmation.

---

## Plugging in External Services Later

### 1. AI Prescription OCR Service (`prescriptionExtractor.service.js`)

Returns a normalized JSON contract:

```json
{
  "rawOcrText": "...",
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
        { "catalogId": "uuid", "name": "Augmentin 1g", "confidenceScore": 0.94 }
      ],
      "uncertaintyFlags": []
    }
  ]
}
```

Switch to the live Python/OCR service via `.env`:

```env
AI_EXTRACTOR_MODE=http
AI_EXTRACTOR_URL=http://ai-service:8000/api/v1/extract-prescription
AI_EXTRACTOR_API_KEY=<shared-secret>
AI_EXTRACTOR_TIMEOUT_MS=8000
```

If the AI service times out or errors, the scan is saved with `status = "failed"` and a readable `failureReason`.

### 2. Trusted Medicine & Drug Interaction APIs (Planned)

Follow the same mockable adapter pattern inside `src/services/` (`medicineCatalog.service.js` and `drugInteraction.service.js`) once the team assigns final ownership between Laravel and Node.js:

* **Catalog:** Seed local `products` with Egyptian brand names + active ingredients, optionally normalizing with **openFDA** / **RxNorm**.
* **Interactions:** Load **DDInter 2.0** (or verified **DrugBank Academic** data) into `drug_interaction_cache` for deterministic clinical checks; use AI strictly for plain-language explanations without altering severity.