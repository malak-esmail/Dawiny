const express = require('express');
const { checkConnection } = require('../config/db');
const { sendSuccess } = require('../utils/response');
const caregiverRoutes = require('./caregiver.routes');
const notificationRoutes = require('./notification.routes');
const prescriptionRoutes = require('./prescription.routes');

const router = express.Router();

router.get('/health', async (req, res, next) => {
  try {
    const dbTime = await checkConnection();
    return sendSuccess(res, {
      message: 'Dawiny backend is healthy.',
      data: {
        status: 'ok',
        dbConnected: true,
        serverTime: dbTime,
      },
    });
  } catch (err) {
    return next(err);
  }
});

router.use('/caregivers', caregiverRoutes);
router.use('/notifications', notificationRoutes);
router.use('/prescriptions', prescriptionRoutes);

module.exports = router;
