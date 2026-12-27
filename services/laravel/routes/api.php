<?php

use Illuminate\Http\Request;
use Illuminate\Support\Facades\Route;

Route::prefix('v1')->group(function () {
   // Health Check Route
    Route::get('/health', function () {
        return response()->json([
            'success' => true,
            'service' => 'Dawiny Laravel Core API',
            'version' => '1.0.0',
            'message' => 'API is running successfully.',
        ]);
    });

    // Test route to check if the identity middleware is working
    Route::middleware('identity')->get('/test-identity', function (Request $request) {
        return response()->json([
            'success' => true,
            'identity_user_id' => $request->attributes->get('identity_user_id'),
        ]);
    });

    Route::middleware('identity')->group(function () {

       // Patient Profile Routes
        Route::get('/patient-profile', [
            \App\Http\Controllers\Api\V1\PatientProfileController::class,
            'show',
        ]);

        Route::post('/patient-profile', [
            \App\Http\Controllers\Api\V1\PatientProfileController::class,
            'store',
        ]);

        Route::patch('/patient-profile', [
            \App\Http\Controllers\Api\V1\PatientProfileController::class,
            'update',
        ]);


        // Patient Conditions Routes
        Route::get('/patient-conditions', [
            \App\Http\Controllers\Api\V1\PatientConditionController::class,
            'index',
        ]);

        Route::post('/patient-conditions', [
            \App\Http\Controllers\Api\V1\PatientConditionController::class,
            'store',
        ]);

        Route::patch('/patient-conditions/{id}', [
            \App\Http\Controllers\Api\V1\PatientConditionController::class,
            'update',
        ])->whereUuid('id');

        Route::delete('/patient-conditions/{id}', [
            \App\Http\Controllers\Api\V1\PatientConditionController::class,
            'destroy',
        ])->whereUuid('id');


        // Patient Allergies Routes
        Route::get('/patient-allergies', [
            \App\Http\Controllers\Api\V1\PatientAllergyController::class,
            'index',
        ]);

        Route::post('/patient-allergies', [
            \App\Http\Controllers\Api\V1\PatientAllergyController::class,
            'store',
        ]);

        Route::patch('/patient-allergies/{id}', [
            \App\Http\Controllers\Api\V1\PatientAllergyController::class,
            'update',
        ])->whereUuid('id');

        Route::delete('/patient-allergies/{id}', [
            \App\Http\Controllers\Api\V1\PatientAllergyController::class,
            'destroy',
        ])->whereUuid('id');


       // Patient Medical History Events Routes
        Route::get('/patient-medical-history-events', [
            \App\Http\Controllers\Api\V1\PatientMedicalHistoryEventController::class,
            'index',
        ]);

        Route::post('/patient-medical-history-events', [
            \App\Http\Controllers\Api\V1\PatientMedicalHistoryEventController::class,
            'store',
        ]);

        Route::patch('/patient-medical-history-events/{id}', [
            \App\Http\Controllers\Api\V1\PatientMedicalHistoryEventController::class,
            'update',
        ])->whereUuid('id');

        Route::delete('/patient-medical-history-events/{id}', [
            \App\Http\Controllers\Api\V1\PatientMedicalHistoryEventController::class,
            'destroy',
        ])->whereUuid('id');

    });

});


