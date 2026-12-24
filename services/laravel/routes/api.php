<?php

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
});

