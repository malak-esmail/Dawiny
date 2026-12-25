<?php

namespace App\Http\Controllers\Api\V1;

use App\Http\Controllers\Controller;
use App\Http\Requests\StorePatientMedicalHistoryEventRequest;
use App\Http\Requests\UpdatePatientMedicalHistoryEventRequest;
use App\Models\PatientProfile;
use Illuminate\Http\JsonResponse;
use Illuminate\Http\Request;

class PatientMedicalHistoryEventController extends Controller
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
            'data' => $profile->medicalHistoryEvents()
                ->orderByDesc('occurred_on')
                ->orderByDesc('occurred_year')
                ->get(),
        ]);
    }

    public function store(
        StorePatientMedicalHistoryEventRequest $request
    ): JsonResponse {
        $profile = $this->getPatientProfile($request);

        if (!$profile) {
            return response()->json([
                'success' => false,
                'message' => 'Patient profile not found.',
            ], 404);
        }

        $event = $profile->medicalHistoryEvents()->create(
            $request->validated()
        );

        return response()->json([
            'success' => true,
            'message' => 'Medical history event created successfully.',
            'data' => $event,
        ], 201);
    }

    public function update(
        UpdatePatientMedicalHistoryEventRequest $request,
        string $id
    ): JsonResponse {
        $profile = $this->getPatientProfile($request);

        if (!$profile) {
            return response()->json([
                'success' => false,
                'message' => 'Patient profile not found.',
            ], 404);
        }

        $event = $profile->medicalHistoryEvents()
            ->where('id', $id)
            ->first();

        if (!$event) {
            return response()->json([
                'success' => false,
                'message' => 'Medical history event not found.',
            ], 404);
        }

        $event->fill($request->validated());
        $event->save();

        return response()->json([
            'success' => true,
            'message' => 'Medical history event updated successfully.',
            'data' => $event,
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

        $event = $profile->medicalHistoryEvents()
            ->where('id', $id)
            ->first();

        if (!$event) {
            return response()->json([
                'success' => false,
                'message' => 'Medical history event not found.',
            ], 404);
        }

        $event->delete();

        return response()->json([
            'success' => true,
            'message' => 'Medical history event deleted successfully.',
        ]);
    }
}

