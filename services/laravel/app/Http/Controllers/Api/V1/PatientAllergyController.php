<?php

namespace App\Http\Controllers\Api\V1;

use App\Http\Controllers\Controller;
use App\Http\Requests\StorePatientAllergyRequest;
use App\Http\Requests\UpdatePatientAllergyRequest;
use App\Models\PatientProfile;
use Illuminate\Http\JsonResponse;
use Illuminate\Http\Request;

class PatientAllergyController extends Controller
{
    private function getPatientProfile(Request $request): ?PatientProfile
    {
        $userId = $request->attributes->get('identity_user_id');

        return PatientProfile::where('user_id', $userId)->first();
    }

    public function index(Request $request): JsonResponse
    {
        $profile = $this->getPatientProfile($request);

        if (!$profile) {
            return response()->json([
                'success' => false,
                'message' => 'Patient profile not found.',
            ], 404);
        }

        return response()->json([
            'success' => true,
            'data' => $profile->allergies()->get(),
        ]);
    }

    public function store(StorePatientAllergyRequest $request): JsonResponse
    {
        $profile = $this->getPatientProfile($request);

        if (!$profile) {
            return response()->json([
                'success' => false,
                'message' => 'Patient profile not found.',
            ], 404);
        }

        $allergy = $profile->allergies()->create(
            $request->validated()
        );

        return response()->json([
            'success' => true,
            'message' => 'Allergy created successfully.',
            'data' => $allergy,
        ], 201);
    }

    public function update(
        UpdatePatientAllergyRequest $request,
        string $id
    ): JsonResponse {
        $profile = $this->getPatientProfile($request);

        if (!$profile) {
            return response()->json([
                'success' => false,
                'message' => 'Patient profile not found.',
            ], 404);
        }

        $allergy = $profile->allergies()
            ->where('id', $id)
            ->first();

        if (!$allergy) {
            return response()->json([
                'success' => false,
                'message' => 'Allergy not found.',
            ], 404);
        }

        $allergy->update($request->validated());

        return response()->json([
            'success' => true,
            'message' => 'Allergy updated successfully.',
            'data' => $allergy,
        ]);
    }

    public function destroy(Request $request, string $id): JsonResponse
    {
        $profile = $this->getPatientProfile($request);

        if (!$profile) {
            return response()->json([
                'success' => false,
                'message' => 'Patient profile not found.',
            ], 404);
        }

        $allergy = $profile->allergies()
            ->where('id', $id)
            ->first();

        if (!$allergy) {
            return response()->json([
                'success' => false,
                'message' => 'Allergy not found.',
            ], 404);
        }

        $allergy->delete();

        return response()->json([
            'success' => true,
            'message' => 'Allergy deleted successfully.',
        ]);
    }
}

