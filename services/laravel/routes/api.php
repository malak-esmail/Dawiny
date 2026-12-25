<?php

use Illuminate\Http\Request;
use Illuminate\Support\Facades\Route;

Route::prefix('v1')->group(function () {

    Route::get('/health', function () {
        return response()->json([
            'success' => true,
            'service' => 'Dawiny Laravel Core API',
            'version' => '1.0.0',
            'message' => 'API is running successfully.',
        ]);
    });

    Route::middleware('identity')->get('/test-identity', function (Request $request) {
        return response()->json([
            'success' => true,
            'identity_user_id' => $request->attributes->get('identity_user_id'),
        ]);
    });

});


