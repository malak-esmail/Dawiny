<?php

use Illuminate\Database\Migrations\Migration;
use Illuminate\Database\Schema\Blueprint;
use Illuminate\Support\Facades\Schema;
use Illuminate\Support\Facades\DB;

return new class extends Migration
{
    public function up(): void
    {
        Schema::create('patient_conditions', function (Blueprint $table) {
            $table->uuid('id')->primary();

            $table->foreignUuid('patient_profile_id')
                ->constrained('patient_profiles')
                ->cascadeOnDelete();

            $table->string('condition_code', 50)->nullable();

            $table->string('condition_name', 150);

            $table->text('details')->nullable();

            $table->timestampsTz();

            $table->unique(
                ['patient_profile_id', 'condition_name'],
                'patient_conditions_profile_name_unique'
            );

            $table->index(
                'condition_code',
                'patient_conditions_code_index'
            );
        });
    }

    public function down(): void
    {
        Schema::dropIfExists('patient_conditions');
    }
};
