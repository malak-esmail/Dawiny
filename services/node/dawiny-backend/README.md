# Dawiny — Node.js AI Orchestration & Notifications Service (`v2`)

Implements the **final locked schema** from `AI_Notifications_DB_Design.docx`:
- **4 PostgreSQL tables** (logical ownership separation, UUID cross-service refs — no duplicate `users`, `caregivers`, `medications`, or `schedules` tables):
  1. `ai_jobs`
  2. `ai_job_attempts`
  3. `notifications` (idempotent via `UNIQUE (source_event_id, recipient_user_id)`)
  4. `notification_devices`
- **8 API endpoints + Health check + Swagger UI (`/api-docs`)**.

## Quick Start

```bash
cp .env.example .env
# Edit .env with your DATABASE_URL, DB_SSL=true (for Neon/Render), and INTERNAL_API_KEY

npm install
npm run db:migrate
npm run db:seed
npm run dev
```

Swagger UI: `http://localhost:4000/api-docs`

## Endpoints

| Method | Path | Auth | Purpose |
|---|---|---|---|
| `GET` | `/api/health` | Public | Health + PostgreSQL check |
| `POST` | `/api/v1/ai/jobs` | `x-user-id` | Create & run prescription OCR job (logs attempt 1 in `ai_job_attempts`) |
| `GET` | `/api/v1/ai/jobs/:id` | `x-user-id` | Fetch AI job + attempt history |
| `POST` | `/api/v1/ai/jobs/:id/confirm` | `x-user-id` | Confirm reviewed medications (`status = 'confirmed'`) |
| `POST` | `/api/v1/devices/register` | `x-user-id` | Register or refresh FCM device token |
| `DELETE` | `/api/v1/devices/:id` | `x-user-id` | Deactivate device (`is_active = false`) |
| `GET` | `/api/v1/notifications` | `x-user-id` | List recipient notifications (paginated + filtered) |
| `PATCH` | `/api/v1/notifications/:id/read` | `x-user-id` | Mark notification as read |
| `POST` | `/internal/events` | `x-internal-api-key` | Idempotent event ingestion from Core / Pharmacy services |

## Seeded Dev UUIDs

- **Patient 1:** `11111111-1111-4111-8111-111111111111`
- **Caregiver 1:** `33333333-3333-4333-8333-333333333333`
- **Sample AI Job (`review_required`):** `aaaa1001-aaaa-4aaa-8aaa-aaaaaaaa1001`
- **Sample Notification:** `99990001-9999-4999-8999-999999990001`
- **Sample Device:** `cccc1001-cccc-4ccc-8ccc-cccccccc1001`

## AI OCR Integration

`src/services/aiExtractor.service.js` matches Rewan's OCR response format:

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

Use `AI_EXTRACTOR_MODE=mock` locally; switch to `AI_EXTRACTOR_MODE=http` and set `AI_EXTRACTOR_URL` when the Python OCR endpoint is deployed.

## Tests

```bash
npm test
# or separately:
npm run test:unit
npm run test:integration
```

Uses Node.js built-in `node:test` and `node:assert/strict` with directory paths (Windows `cmd.exe` and Linux CI safe).

## Team Auth Note

Authentication currently uses `x-user-id` (and optional `x-user-role`) in `AUTH_MODE=header_dev` until central JWT verification from `.NET Identity.API` (`https://pharma-identity.runasp.net`) is wired up. Passwords are managed strictly inside `.NET Identity.API` (recommended invite/OTP flow for caregiver linking in production).
