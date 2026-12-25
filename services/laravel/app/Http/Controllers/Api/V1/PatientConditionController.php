<?php

namespace App\Http\Controllers\Api\V1;

use App\Http\Controllers\Controller;
use App\Http\Requests\StorePatientConditionRequest;
use App\Http\Requests\UpdatePatientConditionRequest;
use App\Models\PatientProfile;
use Illuminate\Http\JsonResponse;
use Illuminate\Http\Request;

class PatientConditionController extends Controller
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
            'data' => $profile->conditions()->get(),
        ]);
    }

    public function store(StorePatientConditionRequest $request): JsonResponse
    {
        $profile = $this->getPatientProfile($request);

        if (!$profile) {
            return response()->json([
                'success' => false,
                'message' => 'Patient profile not found.',
            ], 404);
        }

        $condition = $profile->conditions()->create(
            $request->validated()
        );

        return response()->json([
            'success' => true,
            'message' => 'Condition created successfully.',
            'data' => $condition,
        ], 201);
    }

    public function update(
        UpdatePatientConditionRequest $request,
        string $id
    ): JsonResponse {
        $profile = $this->getPatientProfile($request);

        if (!$profile) {
            return response()->json([
                'success' => false,
                'message' => 'Patient profile not found.',
            ], 404);
        }

        $condition = $profile->conditions()
            ->where('id', $id)
            ->first();

        if (!$condition) {
            return response()->json([
                'success' => false,
                'message' => 'Condition not found.',
            ], 404);
        }

        $condition->update($request->validated());

        return response()->json([
            'success' => true,
            'message' => 'Condition updated successfully.',
            'data' => $condition,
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

        $condition = $profile->conditions()
            ->where('id', $id)
            ->first();

        if (!$condition) {
            return response()->json([
                'success' => false,
                'message' => 'Condition not found.',
            ], 404);
        }

        $condition->delete();

        return response()->json([
            'success' => true,
            'message' => 'Condition deleted successfully.',
        ]);
    }
}
