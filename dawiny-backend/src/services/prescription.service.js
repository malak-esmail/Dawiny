const path = require('path');
const db = require('../config/db');
const AppError = require('../utils/apiError');
const { assertPatientAccess } = require('../middlewares/authorization.middleware');
const { extractPrescription } = require('./prescriptionExtractor.service');
const notificationService = require('./notification.service');

const parseFrequencyHours = (frequencyText) => {
  if (!frequencyText) return null;
  const text = String(frequencyText).toLowerCase();
  const everyMatch = text.match(/every\s+(\d+)\s*h/);
  if (everyMatch) return Number.parseInt(everyMatch[1], 10);
  if (text.includes('once daily') || text.includes('1x daily')) return 24;
  if (text.includes('twice daily') || text.includes('2x daily')) return 12;
  if (text.includes('three times') || text.includes('3x daily')) return 8;
  return null;
};

const parseDuration = (durationText) => {
  if (!durationText) return { durationType: null, durationValue: null };
  const text = String(durationText).toLowerCase();
  if (text.includes('ongoing') || text.includes('chronic')) {
    return { durationType: 'Ongoing', durationValue: null };
  }
  const daysMatch = text.match(/(\d+)\s*day/);
  if (daysMatch) {
    return { durationType: 'Days', durationValue: Number.parseInt(daysMatch[1], 10) };
  }
  const stripsMatch = text.match(/(\d+)\s*strip/);
  if (stripsMatch) {
    return { durationType: 'Strips', durationValue: Number.parseInt(stripsMatch[1], 10) };
  }
  return { durationType: null, durationValue: null };
};

const mapPrescriptionRow = (row) => ({
  id: row.id,
  patientUserId: row.user_id,
  uploadedByUserId: row.uploaded_by_user_id,
  originalImageUrl: row.original_image_url,
  originalFilename: row.original_filename,
  mimeType: row.mime_type,
  fileSizeBytes: row.file_size_bytes,
  rawOcrText: row.raw_ocr_text,
  doctorName: row.doctor_name,
  issuedDate: row.issued_date,
  status: row.status,
  failureReason: row.failure_reason,
  confirmedAt: row.confirmed_at,
  createdAt: row.created_at,
  updatedAt: row.updated_at,
});

const mapItemRow = (row) => ({
  id: row.id,
  prescriptionId: row.prescription_id,
  selectedCatalogId: row.product_id,
  medicine: row.extracted_name,
  productNameSnapshot: row.product_name_snapshot,
  strength: row.strength,
  dose: row.dose,
  frequency: row.frequency,
  frequencyHours: row.frequency_hours,
  duration: row.duration_text,
  durationType: row.duration_type,
  durationValue: row.duration_value,
  candidates: row.candidates || [],
  uncertaintyFlags: row.uncertainty_flags || [],
  confidenceScore: row.confidence_score !== null ? Number(row.confidence_score) : null,
  needsReview: row.needs_review,
  isConfirmed: row.is_confirmed,
  isSelected: row.is_selected,
});

const scanPrescription = async (actorUserId, file, body) => {
  if (!file) {
    throw new AppError(
      400,
      'FILE_REQUIRED',
      'Prescription image is required under form-data field "image".'
    );
  }

  const patientUserId = body.patientUserId || actorUserId;
  await assertPatientAccess(actorUserId, patientUserId);

  const relativePath = path.relative(process.cwd(), file.path).replace(/\\/g, '/');

  // Step 1: Create prescription record in `uploaded` status
  const insertRes = await db.query(
    `
    INSERT INTO prescriptions (
      user_id,
      uploaded_by_user_id,
      original_image_url,
      original_filename,
      mime_type,
      file_size_bytes,
      doctor_name,
      issued_date,
      status
    )
    VALUES ($1, $2, $3, $4, $5, $6, $7, $8, 'uploaded')
    RETURNING *
    `,
    [
      patientUserId,
      actorUserId,
      relativePath,
      file.originalname,
      file.mimetype,
      file.size,
      body.doctorName || null,
      body.issuedDate || null,
    ]
  );

  const prescription = insertRes.rows[0];

  // Step 2: Transition to `processing`
  await db.query(
    `UPDATE prescriptions SET status = 'processing' WHERE id = $1`,
    [prescription.id]
  );

  // Step 3: Call mockable AI Extraction Service (with fallback to `failed`)
  let extraction;
  try {
    extraction = await extractPrescription({
      filePath: file.path,
      originalFilename: file.originalname,
      mimeType: file.mimetype,
      mockScenario: body.mockScenario,
    });
  } catch (err) {
    const failureReason = err.message || 'AI prescription extraction failed.';
    const failedRes = await db.query(
      `
      UPDATE prescriptions
      SET status = 'failed',
          failure_reason = $2
      WHERE id = $1
      RETURNING *
      `,
      [prescription.id, failureReason]
    );

    return {
      ...mapPrescriptionRow(failedRes.rows[0]),
      items: [],
    };
  }

  // Step 4: Persist draft items and mark prescription as `needs_review`
  // Never auto-create MedicationPlans from unverified OCR output!
  return db.withTransaction(async (client) => {
    const updatedRx = await client.query(
      `
      UPDATE prescriptions
      SET status = 'needs_review',
          raw_ocr_text = $2,
          doctor_name = COALESCE(doctor_name, $3),
          issued_date = COALESCE(issued_date, $4),
          failure_reason = NULL
      WHERE id = $1
      RETURNING *
      `,
      [
        prescription.id,
        extraction.rawOcrText || null,
        extraction.doctorName || null,
        extraction.issuedDate || null,
      ]
    );

    const savedItems = [];
    for (const item of extraction.items) {
      const topCandidate = item.candidates && item.candidates[0] ? item.candidates[0] : null;
      const topScore =
        topCandidate && typeof topCandidate.confidenceScore === 'number'
          ? topCandidate.confidenceScore
          : null;
      const { durationType, durationValue } = parseDuration(item.duration);
      const frequencyHours = parseFrequencyHours(item.frequency);

      const itemRes = await client.query(
        `
        INSERT INTO prescription_items (
          prescription_id,
          product_id,
          extracted_name,
          product_name_snapshot,
          strength,
          dose,
          frequency,
          frequency_hours,
          duration_text,
          duration_type,
          duration_value,
          candidates,
          uncertainty_flags,
          confidence_score,
          needs_review,
          is_confirmed,
          is_selected
        )
        VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12::jsonb, $13::jsonb, $14, TRUE, FALSE, TRUE)
        RETURNING *
        `,
        [
          prescription.id,
          null, // Keep product_id NULL until patient explicitly confirms candidate
          item.medicine,
          topCandidate ? topCandidate.name : null,
          item.strength,
          item.dose,
          item.frequency,
          frequencyHours,
          item.duration,
          durationType,
          durationValue,
          JSON.stringify(item.candidates || []),
          JSON.stringify(item.uncertaintyFlags || []),
          topScore,
        ]
      );
      savedItems.push(mapItemRow(itemRes.rows[0]));
    }

    await notificationService.createNotification(
      null,
      {
        userId: patientUserId,
        title: 'Prescription Ready for Review',
        body: `Your scan extracted ${savedItems.length} item(s). Please verify before starting reminders.`,
        type: 'Rx',
        referenceId: prescription.id,
      },
      client
    );

    return {
      ...mapPrescriptionRow(updatedRx.rows[0]),
      items: savedItems,
    };
  });
};

const getPrescriptionById = async (actorUserId, prescriptionId) => {
  const rxResult = await db.query(
    `SELECT * FROM prescriptions WHERE id = $1 LIMIT 1`,
    [prescriptionId]
  );

  if (rxResult.rowCount === 0) {
    throw new AppError(404, 'PRESCRIPTION_NOT_FOUND', 'Prescription not found.');
  }

  const rx = rxResult.rows[0];
  await assertPatientAccess(actorUserId, rx.user_id);

  const itemsResult = await db.query(
    `
    SELECT *
    FROM prescription_items
    WHERE prescription_id = $1
    ORDER BY created_at ASC
    `,
    [prescriptionId]
  );

  return {
    ...mapPrescriptionRow(rx),
    items: itemsResult.rows.map(mapItemRow),
  };
};

const confirmPrescription = async (actorUserId, prescriptionId, payload) => {
  return db.withTransaction(async (client) => {
    const rxResult = await client.query(
      `SELECT * FROM prescriptions WHERE id = $1 FOR UPDATE`,
      [prescriptionId]
    );

    if (rxResult.rowCount === 0) {
      throw new AppError(404, 'PRESCRIPTION_NOT_FOUND', 'Prescription not found.');
    }

    const rx = rxResult.rows[0];
    await assertPatientAccess(actorUserId, rx.user_id, { requireFullManage: true });

    if (rx.status === 'confirmed') {
      throw new AppError(
        409,
        'ALREADY_CONFIRMED',
        'This prescription has already been confirmed.'
      );
    }

    if (rx.status === 'failed') {
      throw new AppError(
        409,
        'PRESCRIPTION_FAILED',
        'Failed prescription scans cannot be confirmed. Please re-upload a clearer image.'
      );
    }

    const createdMedications = [];
    const confirmedItems = [];

    for (const item of payload.items) {
      // Ensure selected trusted catalog entry exists
      const productRes = await client.query(
        `SELECT id, name FROM products WHERE id = $1 AND is_deleted = FALSE LIMIT 1`,
        [item.selectedCatalogId]
      );
      if (productRes.rowCount === 0) {
        throw new AppError(
          400,
          'CATALOG_MEDICINE_NOT_FOUND',
          `Trusted medicine catalogId "${item.selectedCatalogId}" was not found.`
        );
      }
      const catalogProduct = productRes.rows[0];

      const updatedItemRes = await client.query(
        `
        UPDATE prescription_items
        SET product_id = $1,
            product_name_snapshot = $2,
            extracted_name = $3,
            strength = $4,
            dose = $5,
            frequency_hours = $6,
            duration_type = $7,
            duration_value = $8,
            is_selected = $9,
            is_confirmed = TRUE,
            needs_review = FALSE
        WHERE id = $10 AND prescription_id = $11
        RETURNING *
        `,
        [
          catalogProduct.id,
          catalogProduct.name,
          item.medicineName,
          item.strength || null,
          item.dose,
          item.frequencyHours,
          item.durationType,
          item.durationValue || null,
          item.isSelected,
          item.itemId,
          prescriptionId,
        ]
      );

      if (updatedItemRes.rowCount === 0) {
        throw new AppError(
          404,
          'PRESCRIPTION_ITEM_NOT_FOUND',
          `Prescription item "${item.itemId}" does not belong to prescription "${prescriptionId}".`
        );
      }

      confirmedItems.push(mapItemRow(updatedItemRes.rows[0]));

      if (item.isSelected) {
        const startDate = item.firstDoseAt ? new Date(item.firstDoseAt) : new Date();
        const calculatedEndDate =
          item.durationType === 'Days' && item.durationValue
            ? new Date(startDate.getTime() + item.durationValue * 24 * 60 * 60 * 1000)
            : null;

        const medRes = await client.query(
          `
          INSERT INTO medication_plans (
            user_id,
            prescription_id,
            product_id,
            medication_name,
            dosage,
            dose_instruction,
            frequency_hours,
            first_dose_at,
            duration_type,
            duration_value,
            start_date,
            calculated_end_date,
            is_confirmed_by_patient,
            status
          )
          VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12, TRUE, 'Active')
          RETURNING
            id,
            user_id AS "userId",
            prescription_id AS "prescriptionId",
            product_id AS "productId",
            medication_name AS "medicationName",
            dosage,
            dose_instruction AS "doseInstruction",
            frequency_hours AS "frequencyHours",
            first_dose_at AS "firstDoseAt",
            duration_type AS "durationType",
            duration_value AS "durationValue",
            calculated_end_date AS "calculatedEndDate",
            status
          `,
          [
            rx.user_id,
            prescriptionId,
            catalogProduct.id,
            catalogProduct.name,
            item.strength || null,
            item.dose,
            item.frequencyHours,
            startDate.toISOString(),
            item.durationType,
            item.durationValue || null,
            startDate.toISOString(),
            calculatedEndDate ? calculatedEndDate.toISOString() : null,
          ]
        );

        const medPlan = medRes.rows[0];
        createdMedications.push(medPlan);

        // Seed initial Pending dose log linked to this medication plan
        await client.query(
          `
          INSERT INTO medication_dose_logs (
            medication_plan_id,
            logged_by_user_id,
            scheduled_at,
            next_reminder_at,
            status
          )
          VALUES ($1, $2, $3, $3, 'Pending')
          `,
          [medPlan.id, actorUserId, startDate.toISOString()]
        );
      }
    }

    const updatedRxRes = await client.query(
      `
      UPDATE prescriptions
      SET status = 'confirmed',
          confirmed_at = NOW(),
          doctor_name = COALESCE($2, doctor_name),
          issued_date = COALESCE($3, issued_date)
      WHERE id = $1
      RETURNING *
      `,
      [prescriptionId, payload.doctorName || null, payload.issuedDate || null]
    );

    const notification = await notificationService.createNotification(
      null,
      {
        userId: rx.user_id,
        title: 'Prescription Confirmed',
        body: `Confirmed ${createdMedications.length} medication(s) and activated your dose reminders.`,
        type: 'Rx',
        referenceId: prescriptionId,
      },
      client
    );

    return {
      prescription: mapPrescriptionRow(updatedRxRes.rows[0]),
      items: confirmedItems,
      createdMedications,
      notification,
    };
  });
};

module.exports = {
  scanPrescription,
  getPrescriptionById,
  confirmPrescription,
};
