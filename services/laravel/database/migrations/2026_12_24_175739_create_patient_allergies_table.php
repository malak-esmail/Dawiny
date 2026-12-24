<?php

use Illuminate\Database\Migrations\Migration;
use Illuminate\Database\Schema\Blueprint;
use Illuminate\Support\Facades\Schema;
use Illuminate\Support\Facades\DB;

return new class extends Migration
{
    public function up(): void
    {
        Schema::create('patient_allergies', function (Blueprint $table) {
            $table->uuid('id')->primary();

            $table->foreignUuid('patient_profile_id')
                ->constrained('patient_profiles')
                ->cascadeOnDelete();

            $table->string('allergen_type', 30);

            $table->string('allergen_name', 200);

            $table->text('reaction_details')->nullable();

            $table->string('severity', 20)->nullable();

            $table->timestampsTz();

            $table->unique(
                [
                    'patient_profile_id',
                    'allergen_type',
                    'allergen_name'
                ],
                'patient_allergies_profile_type_name_unique'
            );
        });

        DB::statement("
            ALTER TABLE patient_allergies
            ADD CONSTRAINT chk_patient_allergies_type
            CHECK (
                allergen_type IN ('medication', 'food', 'other')
            )
        ");

        DB::statement("
            ALTER TABLE patient_allergies
            ADD CONSTRAINT chk_patient_allergies_severity
            CHECK (
                severity IS NULL OR
                severity IN ('mild', 'moderate', 'severe')
            )
        ");
    }

    public function down(): void
    {
        Schema::dropIfExists('patient_allergies');
    }
};

