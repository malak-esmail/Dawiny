const deviceService = require('../services/device.service');
const asyncHandler = require('../utils/asyncHandler');
const { sendSuccess } = require('../utils/response');

const registerDevice = asyncHandler(async (req, res) => {
  const device = await deviceService.registerDevice(req.user.id, req.body);
  return sendSuccess(res, device, 201);
});

const deactivateDevice = asyncHandler(async (req, res) => {
  const device = await deviceService.deactivateDevice(
    req.params.id,
    req.user.id,
    req.user.role
  );
  return sendSuccess(res, device, 200);
});

module.exports = {
  registerDevice,
  deactivateDevice,
};
