const db = require('../config/db');
const AppError = require('../utils/apiError');
const { assertPatientAccess } = require('../middlewares/authorization.middleware');

const listNotifications = async (actorUserId, { userId, unread, type, limit, offset }) => {
  const targetUserId = userId || actorUserId;

  // Object-level authorization: only the patient themselves or an Active caregiver
  await assertPatientAccess(actorUserId, targetUserId);

  const conditions = ['user_id = $1'];
  const params = [targetUserId];

  if (unread === true) {
    conditions.push('is_read = FALSE');
  } else if (unread === false) {
    conditions.push('is_read = TRUE');
  }

  if (type) {
    params.push(type);
    conditions.push(`type = $${params.length}`);
  }

  const whereSql = conditions.join(' AND ');

  const countResult = await db.query(
    `SELECT COUNT(*)::int AS total FROM notifications WHERE ${whereSql}`,
    params
  );

  params.push(limit);
  const limitIdx = params.length;
  params.push(offset);
  const offsetIdx = params.length;

  const listResult = await db.query(
    `
    SELECT
      id,
      user_id AS "userId",
      title,
      body,
      type,
      reference_id AS "referenceId",
      is_read AS "isRead",
      read_at AS "readAt",
      created_at AS "createdAt"
    FROM notifications
    WHERE ${whereSql}
    ORDER BY created_at DESC
    LIMIT $${limitIdx} OFFSET $${offsetIdx}
    `,
    params
  );

  return {
    items: listResult.rows,
    meta: {
      total: countResult.rows[0].total,
      limit,
      offset,
      targetUserId,
    },
  };
};

const createNotification = async (actorUserId, payload, client = db) => {
  const { userId, title, body, type, referenceId = null } = payload;

  // When called from HTTP layer (actorUserId provided), verify access to target user
  if (actorUserId) {
    await assertPatientAccess(actorUserId, userId);
  }

  const result = await client.query(
    `
    INSERT INTO notifications (user_id, title, body, type, reference_id)
    VALUES ($1, $2, $3, $4, $5)
    RETURNING
      id,
      user_id AS "userId",
      title,
      body,
      type,
      reference_id AS "referenceId",
      is_read AS "isRead",
      read_at AS "readAt",
      created_at AS "createdAt"
    `,
    [userId, title, body, type, referenceId]
  );

  return result.rows[0];
};

const markAsRead = async (actorUserId, notificationId) => {
  const existingResult = await db.query(
    `SELECT id, user_id, is_read FROM notifications WHERE id = $1 LIMIT 1`,
    [notificationId]
  );

  if (existingResult.rowCount === 0) {
    throw new AppError(404, 'NOTIFICATION_NOT_FOUND', 'Notification not found.');
  }

  const notification = existingResult.rows[0];
  await assertPatientAccess(actorUserId, notification.user_id);

  const result = await db.query(
    `
    UPDATE notifications
    SET is_read = TRUE,
        read_at = COALESCE(read_at, NOW())
    WHERE id = $1
    RETURNING
      id,
      user_id AS "userId",
      title,
      body,
      type,
      reference_id AS "referenceId",
      is_read AS "isRead",
      read_at AS "readAt",
      created_at AS "createdAt"
    `,
    [notificationId]
  );

  return result.rows[0];
};

module.exports = {
  listNotifications,
  createNotification,
  markAsRead,
};
