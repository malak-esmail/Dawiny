const express = require('express');
const notificationController = require('../controllers/notification.controller');
const { requireAuthContext } = require('../middlewares/authContext.middleware');
const validate = require('../middlewares/validate.middleware');
const {
  listNotificationsQuerySchema,
  notificationIdParamSchema,
} = require('../validators/notification.validator');

const router = express.Router();

router.use(requireAuthContext);

router.get(
  '/',
  validate(listNotificationsQuerySchema, 'query'),
  notificationController.listNotifications
);
router.patch(
  '/:id/read',
  validate(notificationIdParamSchema, 'params'),
  notificationController.markNotificationRead
);

module.exports = router;
