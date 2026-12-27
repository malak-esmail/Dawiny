const express = require('express');
const db = require('../config/db');
const aiJobRoutes = require('./aiJob.routes');
const deviceRoutes = require('./device.routes');
const notificationRoutes = require('./notification.routes');
const { sendSuccess } = require('../utils/response');

const router = express.Router();

router.get('/health', async (req, res) => {
  try {
    const dbNow = await db.ping();
    return sendSuccess(res, {
      service: 'dawiny-ai-notifications-backend',
      status: 'ok',
      db: 'connected',
      timestamp: dbNow,
    });
  } catch (err) {
    return res.status(503).json({
      success: false,
      error: {
        code: 'DB_UNAVAILABLE',
        message: 'Service is running but PostgreSQL connection failed.',
      },
    });
  }
});

router.use('/v1/ai/jobs', aiJobRoutes);
router.use('/v1/devices', deviceRoutes);
router.use('/v1/notifications', notificationRoutes);

module.exports = router;
