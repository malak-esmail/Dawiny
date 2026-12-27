const aiJobService = require('../services/aiJob.service');
const asyncHandler = require('../utils/asyncHandler');
const { sendSuccess } = require('../utils/response');

const createAiJob = asyncHandler(async (req, res) => {
  const job = await aiJobService.createAiJob(req.user.id, req.body);
  return sendSuccess(res, job, 201);
});

const getAiJobById = asyncHandler(async (req, res) => {
  const job = await aiJobService.getAiJobById(
    req.params.id,
    req.user.id,
    req.user.role
  );
  return sendSuccess(res, job, 200);
});

const confirmAiJob = asyncHandler(async (req, res) => {
  const job = await aiJobService.confirmAiJob(
    req.params.id,
    req.user.id,
    req.user.role,
    req.body
  );
  return sendSuccess(res, job, 200);
});

module.exports = {
  createAiJob,
  getAiJobById,
  confirmAiJob,
};
