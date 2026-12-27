<?php

use Illuminate\Support\Facades\Route;

Route::get('/', function () {
    return view('welcome');
});

Route::get('/openapi.yaml', function () {
    return response()->file(
        base_path('docs/openapi.yaml'),
        ['Content-Type' => 'application/yaml']
    );
});

Route::view('/docs', 'swagger');
