<?php

use Illuminate\Database\Migrations\Migration;
use Illuminate\Database\Schema\Blueprint;
use Illuminate\Support\Facades\Schema;
use Illuminate\Support\Facades\DB;

return new class extends Migration
{
    public function up(): void
    {
        Schema::create(
            'patient_medical_history_events',
            function (Blueprint $table) {
                $table->uuid('id')->primary();

                $table->foreignUuid('patient_profile_id')
                    ->constrained('patient_profiles')
                    ->cascadeOnDelete();

                $table->string('event_type', 30);

                $table->text('description');

                $table->date('occurred_on')->nullable();

                $table->smallInteger('occurred_year')->nullable();

                $table->text('notes')->nullable();

                $table->timestampsTz();

                $table->index(
                    ['patient_profile_id', 'event_type'],
                    'medical_history_profile_type_index'
                );

                $table->index(
                    ['patient_profile_id', 'occurred_on'],
                    'medical_history_profile_date_index'
                );
            }
        );

        DB::statement("
            ALTER TABLE patient_medical_history_events
            ADD CONSTRAINT chk_medical_history_event_type
            CHECK (
                event_type IN (
                    'surgery',
                    'hospitalization',
                    'treatment'
                )
            )
        ");

        DB::statement("
            ALTER TABLE patient_medical_history_events
            ADD CONSTRAINT chk_medical_history_year
            CHECK (
                occurred_year IS NULL OR
                occurred_year BETWEEN 1900 AND 2100
            )
        ");

        DB::statement("
            ALTER TABLE patient_medical_history_events
            ADD CONSTRAINT chk_medical_history_date_precision
            CHECK (
                occurred_on IS NULL OR occurred_year IS NULL
            )
        ");
    }

    public function down(): void
    {
        Schema::dropIfExists('patient_medical_history_events');
    }
};

