const express = require('express');
const { requireAuthContext } = require('../middlewares/authContext.middleware');
const validate = require('../middlewares/validate.middleware');
const {
  listNotificationsSchema,
  createNotificationSchema,
  markReadSchema,
} = require('../validators/notification.validator');
const controller = require('../controllers/notification.controller');

const router = express.Router();

router.use(requireAuthContext);

router.get('/', validate(listNotificationsSchema), controller.listNotifications);
router.post('/', validate(createNotificationSchema), controller.createNotification);
router.patch('/:id/read', validate(markReadSchema), controller.markAsRead);

module.exports = router;
