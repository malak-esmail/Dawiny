<?php

use Illuminate\Database\Migrations\Migration;
use Illuminate\Support\Facades\DB;

return new class extends Migration
{
    public function up(): void
    {
        DB::unprepared("
            CREATE OR REPLACE FUNCTION
            prevent_future_medical_history_events()
            RETURNS TRIGGER AS $$
            DECLARE
                cairo_today DATE;
                cairo_year INTEGER;
            BEGIN
                cairo_today :=
                    (CURRENT_TIMESTAMP AT TIME ZONE 'Africa/Cairo')::DATE;

                cairo_year :=
                    EXTRACT(YEAR FROM cairo_today)::INTEGER;

                IF NEW.occurred_on IS NOT NULL
                   AND NEW.occurred_on > cairo_today THEN
                    RAISE EXCEPTION
                        'Medical history event date cannot be in the future.'
                        USING ERRCODE = '23514';
                END IF;

                IF NEW.occurred_year IS NOT NULL
                   AND NEW.occurred_year > cairo_year THEN
                    RAISE EXCEPTION
                        'Medical history event year cannot be in the future.'
                        USING ERRCODE = '23514';
                END IF;

                RETURN NEW;
            END;
            $$ LANGUAGE plpgsql;
        ");

        DB::unprepared("
            CREATE TRIGGER
            trg_prevent_future_medical_history_events
            BEFORE INSERT OR UPDATE OF occurred_on, occurred_year
            ON patient_medical_history_events
            FOR EACH ROW
            EXECUTE FUNCTION prevent_future_medical_history_events();
        ");
    }

    public function down(): void
    {
        DB::unprepared("
            DROP TRIGGER IF EXISTS
            trg_prevent_future_medical_history_events
            ON patient_medical_history_events;
        ");

        DB::unprepared("
            DROP FUNCTION IF EXISTS
            prevent_future_medical_history_events();
        ");
    }
};
