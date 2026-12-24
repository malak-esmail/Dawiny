
<?php

use Illuminate\Database\Migrations\Migration;
use Illuminate\Database\Schema\Blueprint;
use Illuminate\Support\Facades\DB;
use Illuminate\Support\Facades\Schema;

return new class extends Migration
{
    public function up(): void
    {
        Schema::create('patient_profiles', function (Blueprint $table) {
            $table->uuid('id')->primary();

            // External reference to Identity Service
            // No cross-database foreign key.
            $table->uuid('user_id')->unique();

            $table->date('date_of_birth')->nullable();

            $table->string('gender', 20)->nullable();

            $table->decimal('height_cm', 5, 2)->nullable();

            $table->decimal('weight_kg', 6, 2)->nullable();

            $table->string('conditions_disclosure', 20)
                ->default('unknown');

            $table->string('allergies_disclosure', 20)
                ->default('unknown');

            $table->text('medical_notes')->nullable();

            $table->timestampsTz();
        });

        DB::statement("
            ALTER TABLE patient_profiles
            ADD CONSTRAINT chk_patient_profiles_gender
            CHECK (
                gender IS NULL OR
                gender IN ('female', 'male', 'prefer_not_to_say')
            )
        ");

        DB::statement("
            ALTER TABLE patient_profiles
            ADD CONSTRAINT chk_patient_profiles_conditions
            CHECK (
                conditions_disclosure IN (
                    'unknown', 'none', 'has_conditions'
                )
            )
        ");

        DB::statement("
            ALTER TABLE patient_profiles
            ADD CONSTRAINT chk_patient_profiles_allergies
            CHECK (
                allergies_disclosure IN (
                    'unknown', 'none', 'has_allergies'
                )
            )
        ");

        DB::statement("
            ALTER TABLE patient_profiles
            ADD CONSTRAINT chk_patient_profiles_height
            CHECK (height_cm IS NULL OR height_cm > 0)
        ");

        DB::statement("
            ALTER TABLE patient_profiles
            ADD CONSTRAINT chk_patient_profiles_weight
            CHECK (weight_kg IS NULL OR weight_kg > 0)
        ");
    }

    public function down(): void
    {
        Schema::dropIfExists('patient_profiles');
    }
};
