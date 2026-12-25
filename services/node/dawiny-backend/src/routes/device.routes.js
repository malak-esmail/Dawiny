const express = require('express');
const deviceController = require('../controllers/device.controller');
const { requireAuthContext } = require('../middlewares/authContext.middleware');
const validate = require('../middlewares/validate.middleware');
const {
  registerDeviceSchema,
  deviceIdParamSchema,
} = require('../validators/device.validator');

const router = express.Router();

router.use(requireAuthContext);

router.post(
  '/register',
  validate(registerDeviceSchema, 'body'),
  deviceController.registerDevice
);
router.delete(
  '/:id',
  validate(deviceIdParamSchema, 'params'),
  deviceController.deactivateDevice
);

module.exports = router;
