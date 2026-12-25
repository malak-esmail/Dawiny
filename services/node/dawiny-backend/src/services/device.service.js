const defaultDb = require('../config/db');
const ApiError = require('../utils/apiError');

function createDeviceService({ db = defaultDb } = {}) {
  async function registerDevice(userId, payload) {
    const res = await db.query(
      `INSERT INTO notification_devices (user_id, platform, device_token, is_active, last_seen_at)
       VALUES ($1, $2, $3, TRUE, NOW())
       ON CONFLICT (device_token)
       DO UPDATE SET
         user_id = EXCLUDED.user_id,
         platform = EXCLUDED.platform,
         is_active = TRUE,
         last_seen_at = NOW()
       RETURNING *`,
      [userId, payload.platform, payload.device_token]
    );
    return res.rows[0];
  }

  async function deactivateDevice(deviceId, userId, role) {
    const existing = await db.query(
      `SELECT * FROM notification_devices WHERE id = $1`,
      [deviceId]
    );
    if (existing.rowCount === 0) {
      throw ApiError.notFound('Device not found.', 'DEVICE_NOT_FOUND');
    }

    const device = existing.rows[0];
    if (role !== 'admin' && device.user_id !== userId) {
      throw ApiError.forbidden('You do not have permission to deactivate this device.');
    }

    const res = await db.query(
      `UPDATE notification_devices
       SET is_active = FALSE
       WHERE id = $1
       RETURNING *`,
      [deviceId]
    );
    return res.rows[0];
  }

  return {
    registerDevice,
    deactivateDevice,
  };
}

module.exports = {
  createDeviceService,
  ...createDeviceService(),
};
