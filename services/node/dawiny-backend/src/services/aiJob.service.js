const defaultDb = require('../config/db');
const defaultExtractor = require('./aiExtractor.service');
const ApiError = require('../utils/apiError');

function createAiJobService({ db = defaultDb, extractor = defaultExtractor } = {}) {
  async function createAiJob(userId, payload) {
    const patientUserId = payload.patient_user_id || userId;
    const maxAttempts = Math.min(Math.max(payload.max_attempts || 5, 1), 5);

    const insertRes = await db.query(
      `INSERT INTO ai_jobs (
         patient_user_id, prescription_id, status, input_storage_key,
         max_attempts, attempt_count, started_at
       )
       VALUES ($1, $2, 'processing', $3, $4, 1, NOW())
       RETURNING *`,
      [
        patientUserId,
        payload.prescription_id || null,
        payload.input_storage_key,
        maxAttempts,
      ]
    );
    const job = insertRes.rows[0];

    const attemptRes = await db.query(
      `INSERT INTO ai_job_attempts (job_id, attempt_number, status, started_at)
       VALUES ($1, 1, 'started', NOW())
       RETURNING *`,
      [job.id]
    );
    const attempt = attemptRes.rows[0];

    try {
      const extracted = await extractor.extractPrescription({
        inputStorageKey: payload.input_storage_key,
        sampleText: payload.sample_text || '',
      });

      await db.query(
        `UPDATE ai_job_attempts
         SET status = 'succeeded', model_name = $2, completed_at = NOW()
         WHERE id = $1`,
        [attempt.id, extracted.modelName]
      );

      const updatedRes = await db.query(
        `UPDATE ai_jobs
         SET status = 'review_required',
             result = $2::jsonb,
             confidence = $3,
             completed_at = NOW()
         WHERE id = $1
         RETURNING *`,
        [job.id, JSON.stringify(extracted.result), extracted.confidence]
      );

      const attemptsList = await db.query(
        `SELECT * FROM ai_job_attempts WHERE job_id = $1 ORDER BY attempt_number ASC`,
        [job.id]
      );

      return {
        ...updatedRes.rows[0],
        attempts: attemptsList.rows,
      };
    } catch (err) {
      const errorCode = err.code || 'AI_EXTRACTION_FAILED';
      const errorMessage = err.message || 'Extraction failed.';

      await db.query(
        `UPDATE ai_job_attempts
         SET status = 'failed', error_code = $2, error_message = $3, completed_at = NOW()
         WHERE id = $1`,
        [attempt.id, errorCode, errorMessage]
      );

      const failedRes = await db.query(
        `UPDATE ai_jobs
         SET status = 'failed',
             failure_code = $2,
             failure_reason = $3,
             completed_at = NOW()
         WHERE id = $1
         RETURNING *`,
        [job.id, errorCode, errorMessage]
      );

      const attemptsList = await db.query(
        `SELECT * FROM ai_job_attempts WHERE job_id = $1 ORDER BY attempt_number ASC`,
        [job.id]
      );

      return {
        ...failedRes.rows[0],
        attempts: attemptsList.rows,
      };
    }
  }

  async function getAiJobById(jobId, userId, role) {
    const jobRes = await db.query(`SELECT * FROM ai_jobs WHERE id = $1`, [jobId]);
    if (jobRes.rowCount === 0) {
      throw ApiError.notFound('AI job not found.', 'AI_JOB_NOT_FOUND');
    }
    const job = jobRes.rows[0];

    if (role !== 'admin' && job.patient_user_id !== userId) {
      throw ApiError.forbidden('You do not have access to this AI job.');
    }

    const attemptsRes = await db.query(
      `SELECT * FROM ai_job_attempts WHERE job_id = $1 ORDER BY attempt_number ASC`,
      [job.id]
    );

    return {
      ...job,
      attempts: attemptsRes.rows,
    };
  }

  async function confirmAiJob(jobId, userId, role, payload) {
    const jobRes = await db.query(`SELECT * FROM ai_jobs WHERE id = $1`, [jobId]);
    if (jobRes.rowCount === 0) {
      throw ApiError.notFound('AI job not found.', 'AI_JOB_NOT_FOUND');
    }
    const job = jobRes.rows[0];

    if (role !== 'admin' && job.patient_user_id !== userId) {
      throw ApiError.forbidden('You do not have access to confirm this AI job.');
    }

    if (job.status === 'confirmed') {
      throw ApiError.conflict('AI job is already confirmed.', 'AI_JOB_ALREADY_CONFIRMED');
    }

    if (job.status === 'cancelled' || job.status === 'failed') {
      throw ApiError.conflict(
        `Cannot confirm AI job in status "${job.status}".`,
        'INVALID_JOB_STATUS'
      );
    }

    const confirmedResult = {
      medications: payload.medications,
      unreadable_parts: payload.unreadable_parts || [],
      warnings: payload.warnings || [],
    };

    const updatedRes = await db.query(
      `UPDATE ai_jobs
       SET status = 'confirmed',
           prescription_id = COALESCE($2, prescription_id),
           result = $3::jsonb,
           completed_at = COALESCE(completed_at, NOW())
       WHERE id = $1
       RETURNING *`,
      [job.id, payload.prescription_id || null, JSON.stringify(confirmedResult)]
    );

    return updatedRes.rows[0];
  }

  return {
    createAiJob,
    getAiJobById,
    confirmAiJob,
  };
}

module.exports = {
  createAiJobService,
  ...createAiJobService(),
};
