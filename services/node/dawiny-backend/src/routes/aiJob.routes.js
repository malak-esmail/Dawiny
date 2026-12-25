const express = require('express');
const aiJobController = require('../controllers/aiJob.controller');
const { requireAuthContext } = require('../middlewares/authContext.middleware');
const validate = require('../middlewares/validate.middleware');
const {
  createAiJobSchema,
  jobIdParamSchema,
  confirmAiJobSchema,
} = require('../validators/aiJob.validator');

const router = express.Router();

router.use(requireAuthContext);

router.post('/', validate(createAiJobSchema, 'body'), aiJobController.createAiJob);
router.get('/:id', validate(jobIdParamSchema, 'params'), aiJobController.getAiJobById);
router.post(
  '/:id/confirm',
  validate(jobIdParamSchema, 'params'),
  validate(confirmAiJobSchema, 'body'),
  aiJobController.confirmAiJob
);

module.exports = router;
