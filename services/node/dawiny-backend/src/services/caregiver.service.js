const crypto = require('crypto');
const db = require('../config/db');
const AppError = require('../utils/apiError');

const generatePairingCode = () => {
  const token = crypto.randomBytes(3).toString('hex').toUpperCase();
  return `DWNY-${token}`;
};

const createLink = async (actorUserId, payload) => {
  const {
    patientUserId,
    caregiverUserId,
    relationship,
    permissionLevel,
    canViewSchedule,
    canOrder,
    pairingCode,
  } = payload;

  // Only the patient themselves or the requesting caregiver can initiate a link request
  if (actorUserId !== patientUserId && actorUserId !== caregiverUserId) {
    throw new AppError(
      403,
      'FORBIDDEN',
      'Only the patient or the caregiver involved may create this link request.'
    );
  }

  // Verify both users exist
  const usersCheck = await db.query(
    `SELECT id, role, full_name FROM users WHERE id = ANY($1::uuid[]) AND is_deleted = FALSE`,
    [[patientUserId, caregiverUserId]]
  );
  if (usersCheck.rowCount < 2) {
    throw new AppError(
      404,
      'USER_NOT_FOUND',
      'Both patientUserId and caregiverUserId must reference existing active users.'
    );
  }

  const resolvedCanView = canViewSchedule !== undefined ? canViewSchedule : true;
  const resolvedCanOrder =
    canOrder !== undefined ? canOrder : permissionLevel === 'FullManage';
  const code = pairingCode || generatePairingCode();

  // Links always start as Pending until approved by the patient
  const result = await db.query(
    `
    INSERT INTO caregiver_links (
      patient_user_id,
      caregiver_user_id,
      relationship,
      permission_level,
      pairing_code,
      can_view_schedule,
      can_order,
      status
    )
    VALUES ($1, $2, $3, $4, $5, $6, $7, 'Pending')
    RETURNING
      id,
      patient_user_id AS "patientUserId",
      caregiver_user_id AS "caregiverUserId",
      relationship,
      permission_level AS "permissionLevel",
      pairing_code AS "pairingCode",
      can_view_schedule AS "canViewSchedule",
      can_order AS "canOrder",
      status,
      approved_at AS "approvedAt",
      revoked_at AS "revokedAt",
      created_at AS "createdAt",
      updated_at AS "updatedAt"
    `,
    [
      patientUserId,
      caregiverUserId,
      relationship,
      permissionLevel,
      code,
      resolvedCanView,
      resolvedCanOrder,
    ]
  );

  return result.rows[0];
};

const listPatientsByCaregiver = async (actorUserId, caregiverId, { status } = {}) => {
  if (actorUserId !== caregiverId) {
    throw new AppError(
      403,
      'FORBIDDEN',
      'You can only view patients linked to your own caregiver account.'
    );
  }

  const params = [caregiverId];
  let statusFilter = '';
  if (status) {
    params.push(status);
    statusFilter = `AND cl.status = $${params.length}`;
  }

  const result = await db.query(
    `
    SELECT
      cl.id AS "linkId",
      cl.patient_user_id AS "patientUserId",
      u.full_name AS "patientName",
      u.email AS "patientEmail",
      u.phone_number AS "patientPhone",
      u.account_type AS "accountType",
      cl.relationship,
      cl.permission_level AS "permissionLevel",
      cl.can_view_schedule AS "canViewSchedule",
      cl.can_order AS "canOrder",
      cl.status,
      cl.approved_at AS "approvedAt",
      cl.revoked_at AS "revokedAt",
      cl.created_at AS "createdAt"
    FROM caregiver_links cl
    INNER JOIN users u ON u.id = cl.patient_user_id
    WHERE cl.caregiver_user_id = $1
      AND u.is_deleted = FALSE
      ${statusFilter}
    ORDER BY cl.created_at DESC
    `,
    params
  );

  return result.rows;
};

const updateLink = async (actorUserId, linkId, updates) => {
  const existingResult = await db.query(
    `
    SELECT id, patient_user_id, caregiver_user_id, status
    FROM caregiver_links
    WHERE id = $1
    LIMIT 1
    `,
    [linkId]
  );

  if (existingResult.rowCount === 0) {
    throw new AppError(404, 'LINK_NOT_FOUND', 'Caregiver link not found.');
  }

  const existing = existingResult.rows[0];
  const isPatient = actorUserId === existing.patient_user_id;
  const isCaregiver = actorUserId === existing.caregiver_user_id;

  // Patient can approve/revoke/change permissions. Caregiver may only revoke their own link.
  if (!isPatient) {
    const isSelfRevokeOnly =
      isCaregiver &&
      updates.status === 'Revoked' &&
      Object.keys(updates).length === 1;

    if (!isSelfRevokeOnly) {
      throw new AppError(
        403,
        'FORBIDDEN',
        'Only the patient can approve caregiver access or modify link permissions.'
      );
    }
  }

  const setClauses = [];
  const params = [];

  if (updates.status !== undefined) {
    params.push(updates.status);
    setClauses.push(`status = $${params.length}`);

    if (updates.status === 'Active') {
      setClauses.push('approved_at = NOW()');
      setClauses.push('revoked_at = NULL');
    } else if (updates.status === 'Revoked') {
      setClauses.push('revoked_at = NOW()');
    }
  }

  if (updates.permissionLevel !== undefined) {
    params.push(updates.permissionLevel);
    setClauses.push(`permission_level = $${params.length}`);
  }

  if (updates.canViewSchedule !== undefined) {
    params.push(updates.canViewSchedule);
    setClauses.push(`can_view_schedule = $${params.length}`);
  }

  if (updates.canOrder !== undefined) {
    params.push(updates.canOrder);
    setClauses.push(`can_order = $${params.length}`);
  }

  params.push(linkId);

  const result = await db.query(
    `
    UPDATE caregiver_links
    SET ${setClauses.join(', ')}
    WHERE id = $${params.length}
    RETURNING
      id,
      patient_user_id AS "patientUserId",
      caregiver_user_id AS "caregiverUserId",
      relationship,
      permission_level AS "permissionLevel",
      pairing_code AS "pairingCode",
      can_view_schedule AS "canViewSchedule",
      can_order AS "canOrder",
      status,
      approved_at AS "approvedAt",
      revoked_at AS "revokedAt",
      created_at AS "createdAt",
      updated_at AS "updatedAt"
    `,
    params
  );

  return result.rows[0];
};

module.exports = {
  createLink,
  listPatientsByCaregiver,
  updateLink,
};
