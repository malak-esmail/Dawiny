const defaultDb = require('../config/db');
const ApiError = require('../utils/apiError');

function createNotificationService({ db = defaultDb } = {}) {
  async function listNotifications(recipientUserId, filters) {
    const conditions = ['recipient_user_id = $1'];
    const params = [recipientUserId];
    let idx = 2;

    if (filters.status) {
      conditions.push(`status = $${idx++}`);
      params.push(filters.status);
    }
    if (filters.patient_user_id) {
      conditions.push(`patient_user_id = $${idx++}`);
      params.push(filters.patient_user_id);
    }
    if (filters.event_type) {
      conditions.push(`event_type = $${idx++}`);
      params.push(filters.event_type);
    }

    const whereClause = conditions.join(' AND ');
    const limit = filters.limit || 20;
    const offset = filters.offset || 0;

    const listRes = await db.query(
      `SELECT *
       FROM notifications
       WHERE ${whereClause}
       ORDER BY created_at DESC
       LIMIT $${idx++} OFFSET $${idx++}`,
      [...params, limit, offset]
    );

    const countRes = await db.query(
      `SELECT COUNT(*)::int AS total
       FROM notifications
       WHERE ${whereClause}`,
      params
    );

    return {
      items: listRes.rows,
      meta: {
        total: countRes.rows[0].total,
        limit,
        offset,
      },
    };
  }

  async function markNotificationRead(notificationId, userId, role) {
    const existing = await db.query(
      `SELECT * FROM notifications WHERE id = $1`,
      [notificationId]
    );
    if (existing.rowCount === 0) {
      throw ApiError.notFound('Notification not found.', 'NOTIFICATION_NOT_FOUND');
    }

    const notification = existing.rows[0];
    if (role !== 'admin' && notification.recipient_user_id !== userId) {
      throw ApiError.forbidden('You do not have permission to update this notification.');
    }

    if (notification.status === 'read') {
      return notification;
    }

    const res = await db.query(
      `UPDATE notifications
       SET status = 'read',
           read_at = COALESCE(read_at, NOW())
       WHERE id = $1
       RETURNING *`,
      [notificationId]
    );
    return res.rows[0];
  }

  /**
   * Idempotent ingestion of internal events from Core / Pharmacy services.
   * Deduplicates using UNIQUE (source_event_id, recipient_user_id).
   */
  async function ingestInternalEvent(payload) {
    const insertRes = await db.query(
      `INSERT INTO notifications (
         recipient_user_id,
         patient_user_id,
         source_event_id,
         event_type,
         channel,
         title,
         body,
         related_entity_type,
         related_entity_id,
         status,
         scheduled_at
       )
       VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, 'pending', $10)
       ON CONFLICT (source_event_id, recipient_user_id) DO NOTHING
       RETURNING *`,
      [
        payload.recipient_user_id,
        payload.patient_user_id || null,
        payload.source_event_id,
        payload.event_type,
        payload.channel || 'both',
        payload.title,
        payload.body,
        payload.related_entity_type || null,
        payload.related_entity_id || null,
        payload.scheduled_at || null,
      ]
    );

    if (insertRes.rowCount > 0) {
      return {
        notification: insertRes.rows[0],
        deduplicated: false,
      };
    }

    const existingRes = await db.query(
      `SELECT *
       FROM notifications
       WHERE source_event_id = $1 AND recipient_user_id = $2`,
      [payload.source_event_id, payload.recipient_user_id]
    );

    return {
      notification: existingRes.rows[0],
      deduplicated: true,
    };
  }

  return {
    listNotifications,
    markNotificationRead,
    ingestInternalEvent,
  };
}

module.exports = {
  createNotificationService,
  ...createNotificationService(),
};
