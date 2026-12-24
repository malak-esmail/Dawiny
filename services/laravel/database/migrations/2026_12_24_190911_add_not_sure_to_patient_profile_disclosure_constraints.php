<?php

use Illuminate\Database\Migrations\Migration;
use Illuminate\Support\Facades\DB;

return new class extends Migration
{
    public function up(): void
    {
        DB::statement("
            ALTER TABLE patient_profiles
            DROP CONSTRAINT chk_patient_profiles_conditions
        ");

        DB::statement("
            ALTER TABLE patient_profiles
            ADD CONSTRAINT chk_patient_profiles_conditions
            CHECK (
                conditions_disclosure IN (
                    'unknown',
                    'none',
                    'has_conditions',
                    'not_sure'
                )
            )
        ");

        DB::statement("
            ALTER TABLE patient_profiles
            DROP CONSTRAINT chk_patient_profiles_allergies
        ");

        DB::statement("
            ALTER TABLE patient_profiles
            ADD CONSTRAINT chk_patient_profiles_allergies
            CHECK (
                allergies_disclosure IN (
                    'unknown',
                    'none',
                    'has_allergies',
                    'not_sure'
                )
            )
        ");
    }

    public function down(): void
    {
        DB::statement("
            ALTER TABLE patient_profiles
            DROP CONSTRAINT chk_patient_profiles_conditions
        ");

        DB::statement("
            ALTER TABLE patient_profiles
            ADD CONSTRAINT chk_patient_profiles_conditions
            CHECK (
                conditions_disclosure IN (
                    'unknown',
                    'none',
                    'has_conditions'
                )
            )
        ");

        DB::statement("
            ALTER TABLE patient_profiles
            DROP CONSTRAINT chk_patient_profiles_allergies
        ");

        DB::statement("
            ALTER TABLE patient_profiles
            ADD CONSTRAINT chk_patient_profiles_allergies
            CHECK (
                allergies_disclosure IN (
                    'unknown',
                    'none',
                    'has_allergies'
                )
            )
        ");
    }
};
