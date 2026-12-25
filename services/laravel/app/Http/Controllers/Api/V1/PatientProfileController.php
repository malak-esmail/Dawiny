<?php

namespace App\Http\Controllers\Api\V1;

use App\Http\Controllers\Controller;
use App\Models\PatientProfile;
use Illuminate\Http\JsonResponse;
use Illuminate\Http\Request;
use Illuminate\Validation\Rule;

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

    public function store(Request $request): JsonResponse
    {
        $userId = $request->attributes->get('identity_user_id');

        $existingProfile = PatientProfile::where('user_id', $userId)->exists();

        if ($existingProfile) {
            return response()->json([
                'success' => false,
                'message' => 'Patient profile already exists.',
            ], 409);
        }

        $validated = $request->validate([
            'date_of_birth' => ['sometimes', 'nullable', 'date'],

            'gender' => [
                'sometimes',
                'nullable',
                Rule::in(['female', 'male', 'prefer_not_to_say']),
            ],

            'height_cm' => [
                'sometimes', 'nullable', 'numeric', 'gt:0', 'max:999.99',
            ],

            'weight_kg' => [
                'sometimes', 'nullable', 'numeric', 'gt:0', 'max:9999.99',
            ],

            'conditions_disclosure' => [
                'sometimes',
                Rule::in(['unknown', 'none', 'has_conditions']),
            ],

            'allergies_disclosure' => [
                'sometimes',
                Rule::in(['unknown', 'none', 'has_allergies']),
            ],

            'medical_notes' => ['sometimes', 'nullable', 'string'],
        ]);

        $profile = new PatientProfile();
        $profile->fill($validated);

        // Always take the user ID from the verified Identity token.
        $profile->user_id = $userId;
        $profile->save();

        $profile->load(['conditions', 'allergies', 'medicalHistoryEvents']);

        return response()->json([
            'success' => true,
            'message' => 'Patient profile created successfully.',
            'data' => $profile,
        ], 201);
    }

    public function update(Request $request): JsonResponse
    {
        $userId = $request->attributes->get('identity_user_id');

        $profile = PatientProfile::where('user_id', $userId)->first();

        if (!$profile) {
            return response()->json([
                'success' => false,
                'message' => 'Patient profile not found.',
            ], 404);
        }

        $validated = $request->validate([
            'date_of_birth' => ['sometimes', 'nullable', 'date'],

            'gender' => [
                'sometimes',
                'nullable',
                Rule::in(['female', 'male', 'prefer_not_to_say']),
            ],

            'height_cm' => [
                'sometimes', 'nullable', 'numeric', 'gt:0', 'max:999.99',
            ],

            'weight_kg' => [
                'sometimes', 'nullable', 'numeric', 'gt:0', 'max:9999.99',
            ],

            'conditions_disclosure' => [
                'sometimes',
                Rule::in(['unknown', 'none', 'has_conditions']),
            ],

            'allergies_disclosure' => [
                'sometimes',
                Rule::in(['unknown', 'none', 'has_allergies']),
            ],

            'medical_notes' => ['sometimes', 'nullable', 'string'],
        ]);

        $profile->fill($validated);
        $profile->save();

        $profile->load(['conditions', 'allergies', 'medicalHistoryEvents']);

        return response()->json([
            'success' => true,
            'message' => 'Patient profile updated successfully.',
            'data' => $profile,
        ]);
    }
}
