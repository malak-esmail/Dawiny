const express = require('express');
const internalEventController = require('../controllers/internalEvent.controller');
const { requireInternalApiKey } = require('../middlewares/internalAuth.middleware');
const validate = require('../middlewares/validate.middleware');
const { internalEventSchema } = require('../validators/internalEvent.validator');

const router = express.Router();

router.use(requireInternalApiKey);

router.post(
  '/events',
  validate(internalEventSchema, 'body'),
  internalEventController.ingestInternalEvent
);

module.exports = router;
