const express = require('express');
const { requireAuthContext } = require('../middlewares/authContext.middleware');
const { handlePrescriptionUpload } = require('../middlewares/upload.middleware');
const validate = require('../middlewares/validate.middleware');
const {
  scanPrescriptionSchema,
  getPrescriptionSchema,
  confirmPrescriptionSchema,
} = require('../validators/prescription.validator');
const controller = require('../controllers/prescription.controller');

const router = express.Router();

router.use(requireAuthContext);

router.post(
  '/scan',
  handlePrescriptionUpload,
  validate(scanPrescriptionSchema),
  controller.scanPrescription
);

router.get('/:id', validate(getPrescriptionSchema), controller.getPrescriptionById);

router.patch(
  '/:id/confirm',
  validate(confirmPrescriptionSchema),
  controller.confirmPrescription
);

module.exports = router;
