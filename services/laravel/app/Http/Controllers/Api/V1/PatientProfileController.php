<?php

namespace App\Http\Controllers\Api\V1;

use App\Http\Controllers\Controller;
use App\Http\Requests\StorePatientProfileRequest;
use App\Http\Requests\UpdatePatientProfileRequest;
use App\Models\PatientProfile;
use Illuminate\Http\JsonResponse;
use Illuminate\Http\Request;

class PatientProfileController extends Controller
{
    public function show(Request $request): JsonResponse
    {
        $userId = $request->attributes->get('identity_user_id');

        $profile = PatientProfile::query()
            ->where('user_id', $userId)
            ->with(['conditions', 'allergies', 'medicalHistoryEvents'])
            ->first();

        if (!$profile) {
            return response()->json([
                'success' => false,
                'message' => 'Patient profile not found.',
            ], 404);
        }

        return response()->json([
            'success' => true,
            'data' => $profile,
        ]);
    }

    public function store(StorePatientProfileRequest $request): JsonResponse
    {
        $userId = $request->attributes->get('identity_user_id');

        $existingProfile = PatientProfile::where('user_id', $userId)->exists();

        if ($existingProfile) {
            return response()->json([
                'success' => false,
                'message' => 'Patient profile already exists.',
            ], 409);
        }

        $profile = new PatientProfile();
        $profile->fill($request->validated());

        // Always take the user ID from the verified Identity token.
        $profile->user_id = $userId;
        $profile->save();

        // Reload so database defaults and empty columns appear in the response.
        $profile->refresh()->load(['conditions', 'allergies', 'medicalHistoryEvents']);

        return response()->json([
            'success' => true,
            'message' => 'Patient profile created successfully.',
            'data' => $profile,
        ], 201);
    }

    public function update(UpdatePatientProfileRequest $request): JsonResponse
    {
        $userId = $request->attributes->get('identity_user_id');

        $profile = PatientProfile::where('user_id', $userId)->first();

        if (!$profile) {
            return response()->json([
                'success' => false,
                'message' => 'Patient profile not found.',
            ], 404);
        }

        $profile->fill($request->validated());
        $profile->save();

        $profile->load(['conditions', 'allergies', 'medicalHistoryEvents']);

        return response()->json([
            'success' => true,
            'message' => 'Patient profile updated successfully.',
            'data' => $profile,
        ]);
    }
}
