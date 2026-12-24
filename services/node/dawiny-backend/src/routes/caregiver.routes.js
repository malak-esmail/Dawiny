const express = require('express');
const { requireAuthContext } = require('../middlewares/authContext.middleware');
const validate = require('../middlewares/validate.middleware');
const {
  createLinkSchema,
  listPatientsSchema,
  updateLinkSchema,
} = require('../validators/caregiver.validator');
const controller = require('../controllers/caregiver.controller');

const router = express.Router();

router.use(requireAuthContext);

router.post('/links', validate(createLinkSchema), controller.createLink);
router.get(
  '/:caregiverId/patients',
  validate(listPatientsSchema),
  controller.listPatients
);
router.patch('/links/:linkId', validate(updateLinkSchema), controller.updateLink);

module.exports = router;
