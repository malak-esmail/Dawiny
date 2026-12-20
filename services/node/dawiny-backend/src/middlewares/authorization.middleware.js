const db = require('../config/db');
const AppError = require('../utils/apiError');

/**
 * Checks whether `actorUserId` is the target patient OR an Active (approved) caregiver
 * linked to that patient. Optionally enforces `FullManage` permission level.
 */
const hasPatientAccess = async (actorUserId, patientUserId, { requireFullManage = false } = {}) => {
  if (!actorUserId || !patientUserId) {
    return false;
  }

  if (actorUserId === patientUserId) {
    return true;
  }

  const sql = requireFullManage
    ? `
      SELECT id
      FROM caregiver_links
      WHERE patient_user_id = $1
        AND caregiver_user_id = $2
        AND status = 'Active'
        AND permission_level = 'FullManage'
      LIMIT 1
    `
    : `
      SELECT id
      FROM caregiver_links
      WHERE patient_user_id = $1
        AND caregiver_user_id = $2
        AND status = 'Active'
      LIMIT 1
    `;

  const result = await db.query(sql, [patientUserId, actorUserId]);
  return result.rowCount > 0;
};

const assertPatientAccess = async (actorUserId, patientUserId, options = {}) => {
  const allowed = await hasPatientAccess(actorUserId, patientUserId, options);
  if (!allowed) {
    throw new AppError(
      403,
      'FORBIDDEN',
      'You do not have permission to access this patient resource.'
    );
  }
};

module.exports = {
  hasPatientAccess,
  assertPatientAccess,
};
