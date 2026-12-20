const asyncHandler = require('../utils/asyncHandler');
const { sendSuccess } = require('../utils/response');
const prescriptionService = require('../services/prescription.service');

const scanPrescription = asyncHandler(async (req, res) => {
  const result = await prescriptionService.scanPrescription(
    req.auth.userId,
    req.file,
    req.body
  );

  if (result.status === 'failed') {
    return res.status(502).json({
      success: false,
      error: {
        code: 'PRESCRIPTION_EXTRACTION_FAILED',
        message: result.failureReason || 'Prescription extraction failed.',
      },
      data: result,
    });
  }

  return sendSuccess(res, {
    statusCode: 201,
    message: 'Prescription scanned and saved as draft for review.',
    data: result,
  });
});

const getPrescriptionById = asyncHandler(async (req, res) => {
  const prescription = await prescriptionService.getPrescriptionById(
    req.auth.userId,
    req.params.id
  );
  return sendSuccess(res, {
    message: 'Prescription retrieved.',
    data: prescription,
  });
});

const confirmPrescription = asyncHandler(async (req, res) => {
  const result = await prescriptionService.confirmPrescription(
    req.auth.userId,
    req.params.id,
    req.body
  );
  return sendSuccess(res, {
    message: 'Prescription confirmed and medication plan(s) created.',
    data: result,
  });
});

module.exports = {
  scanPrescription,
  getPrescriptionById,
  confirmPrescription,
};
