const asyncHandler = require('../utils/asyncHandler');
const { sendSuccess } = require('../utils/response');
const caregiverService = require('../services/caregiver.service');

const createLink = asyncHandler(async (req, res) => {
  const link = await caregiverService.createLink(req.auth.userId, req.body);
  return sendSuccess(res, {
    statusCode: 201,
    message: 'Caregiver link request created.',
    data: link,
  });
});

const listPatients = asyncHandler(async (req, res) => {
  const patients = await caregiverService.listPatientsByCaregiver(
    req.auth.userId,
    req.params.caregiverId,
    { status: req.query.status }
  );
  return sendSuccess(res, {
    message: 'Linked patients retrieved.',
    data: patients,
    meta: { count: patients.length },
  });
});

const updateLink = asyncHandler(async (req, res) => {
  const updated = await caregiverService.updateLink(
    req.auth.userId,
    req.params.linkId,
    req.body
  );
  return sendSuccess(res, {
    message: 'Caregiver link updated.',
    data: updated,
  });
});

module.exports = {
  createLink,
  listPatients,
  updateLink,
};
