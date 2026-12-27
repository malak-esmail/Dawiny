<?php

namespace Tests\Feature\Api\V1;

use App\Models\PatientProfile;
use App\Services\Auth\JwtVerifier;
use Illuminate\Foundation\Testing\RefreshDatabase;
use Mockery;
use Tests\TestCase;
use UnexpectedValueException;

class PatientMedicalHistoryEventTest extends TestCase
{
    use RefreshDatabase;

    private string $userId = '11111111-1111-4111-8111-111111111111';

    private function authenticateAs(?string $userId = null): void
    {
        $verifier = Mockery::mock(JwtVerifier::class);

        $verifier->shouldReceive('verify')
            ->once()
            ->with('test-token')
            ->andReturn((object) [
                'sub' => $userId ?? $this->userId,
            ]);

        $this->app->instance(JwtVerifier::class, $verifier);
        $this->withToken('test-token');
    }

    private function createProfile(?string $userId = null): PatientProfile
    {
        return PatientProfile::forceCreate([
            'user_id' => $userId ?? $this->userId,
            'gender' => 'female',
        ]);
    }

    private function validPayload(): array
    {
        return [
            'event_type' => 'surgery',
            'description' => 'Appendix surgery',
            'occurred_on' => '2020-05-15',
        ];
    }

    public function test_patient_can_create_event_with_exact_date(): void
    {
        $profile = $this->createProfile();
        $this->authenticateAs();

        $this->postJson(
            '/api/v1/patient-medical-history-events',
            $this->validPayload()
        )
            ->assertCreated()
            ->assertJsonPath('success', true)
            ->assertJsonPath(
                'message',
                'Medical history event created successfully.'
            )
            ->assertJsonPath('data.event_type', 'surgery');

        $this->assertDatabaseHas('patient_medical_history_events', [
            'patient_profile_id' => $profile->id,
            'event_type' => 'surgery',
            'occurred_on' => '2020-05-15',
        ]);
    }

    public function test_patient_can_create_event_with_year_only(): void
    {
        $profile = $this->createProfile();
        $this->authenticateAs();

        $this->postJson('/api/v1/patient-medical-history-events', [
            'event_type' => 'treatment',
            'description' => 'Long-term treatment',
            'occurred_year' => 2018,
        ])
            ->assertCreated()
            ->assertJsonPath('data.occurred_year', 2018);

        $this->assertDatabaseHas('patient_medical_history_events', [
            'patient_profile_id' => $profile->id,
            'occurred_year' => 2018,
            'occurred_on' => null,
        ]);
    }

    public function test_patient_can_view_own_events(): void
    {
        $profile = $this->createProfile();

        $profile->medicalHistoryEvents()->create(
            $this->validPayload()
        );

        $this->authenticateAs();

        $this->getJson('/api/v1/patient-medical-history-events')
            ->assertOk()
            ->assertJsonPath('success', true)
            ->assertJsonCount(1, 'data');
    }

    public function test_patient_can_update_own_event(): void
    {
        $profile = $this->createProfile();

        $event = $profile->medicalHistoryEvents()->create(
            $this->validPayload()
        );

        $this->authenticateAs();

        $this->patchJson(
            "/api/v1/patient-medical-history-events/{$event->id}",
            [
                'description' => 'Updated surgery description',
                'occurred_year' => 2020,
                'occurred_on' => null,
            ]
        )
            ->assertOk()
            ->assertJsonPath('success', true)
            ->assertJsonPath('data.description', 'Updated surgery description');

        $this->assertDatabaseHas('patient_medical_history_events', [
            'id' => $event->id,
            'description' => 'Updated surgery description',
            'occurred_year' => 2020,
            'occurred_on' => null,
        ]);
    }

    public function test_patient_can_update_description_without_changing_date(): void
    {
        $profile = $this->createProfile();

        $event = $profile->medicalHistoryEvents()->create(
            $this->validPayload()
        );

        $this->authenticateAs();

        $this->patchJson(
            "/api/v1/patient-medical-history-events/{$event->id}",
            ['description' => 'Updated description']
        )
            ->assertOk()
            ->assertJsonPath('data.description', 'Updated description');

        $this->assertDatabaseHas('patient_medical_history_events', [
            'id' => $event->id,
            'occurred_on' => '2020-05-15',
        ]);
    }

    public function test_patient_can_delete_own_event(): void
    {
        $profile = $this->createProfile();

        $event = $profile->medicalHistoryEvents()->create(
            $this->validPayload()
        );

        $this->authenticateAs();

        $this->deleteJson(
            "/api/v1/patient-medical-history-events/{$event->id}"
        )
            ->assertOk()
            ->assertJsonPath('success', true);

        $this->assertDatabaseMissing('patient_medical_history_events', [
            'id' => $event->id,
        ]);
    }

    public function test_event_type_is_required(): void
    {
        $this->createProfile();
        $this->authenticateAs();

        $this->postJson('/api/v1/patient-medical-history-events', [
            'description' => 'Medical event',
            'occurred_year' => 2020,
        ])
            ->assertUnprocessable()
            ->assertJsonValidationErrors(['event_type']);
    }

    public function test_invalid_event_type_is_rejected(): void
    {
        $this->createProfile();
        $this->authenticateAs();

        $this->postJson('/api/v1/patient-medical-history-events', [
            'event_type' => 'accident',
            'description' => 'Medical event',
            'occurred_year' => 2020,
        ])
            ->assertUnprocessable()
            ->assertJsonValidationErrors(['event_type']);
    }

    public function test_description_is_required(): void
    {
        $this->createProfile();
        $this->authenticateAs();

        $this->postJson('/api/v1/patient-medical-history-events', [
            'event_type' => 'surgery',
            'occurred_year' => 2020,
        ])
            ->assertUnprocessable()
            ->assertJsonValidationErrors(['description']);
    }

    public function test_event_requires_date_or_year(): void
    {
        $this->createProfile();
        $this->authenticateAs();

        $this->postJson('/api/v1/patient-medical-history-events', [
            'event_type' => 'surgery',
            'description' => 'Surgery',
        ])
            ->assertUnprocessable()
            ->assertJsonValidationErrors([
                'occurred_on',
                'occurred_year',
            ]);
    }

    public function test_date_and_year_cannot_be_provided_together(): void
    {
        $this->createProfile();
        $this->authenticateAs();

        $this->postJson('/api/v1/patient-medical-history-events', [
            'event_type' => 'surgery',
            'description' => 'Surgery',
            'occurred_on' => '2020-05-15',
            'occurred_year' => 2020,
        ])
            ->assertUnprocessable();
    }

    public function test_future_date_is_rejected(): void
    {
        $this->createProfile();
        $this->authenticateAs();

        $this->postJson('/api/v1/patient-medical-history-events', [
            'event_type' => 'surgery',
            'description' => 'Future surgery',
            'occurred_on' => now('Africa/Cairo')->addDay()->toDateString(),
        ])
            ->assertUnprocessable()
            ->assertJsonValidationErrors(['occurred_on']);
    }

    public function test_future_year_is_rejected(): void
    {
        $this->createProfile();
        $this->authenticateAs();

        $this->postJson('/api/v1/patient-medical-history-events', [
            'event_type' => 'surgery',
            'description' => 'Future surgery',
            'occurred_year' => now('Africa/Cairo')->year + 1,
        ])
            ->assertUnprocessable()
            ->assertJsonValidationErrors(['occurred_year']);
    }

    public function test_year_before_1900_is_rejected(): void
    {
        $this->createProfile();
        $this->authenticateAs();

        $this->postJson('/api/v1/patient-medical-history-events', [
            'event_type' => 'surgery',
            'description' => 'Old surgery',
            'occurred_year' => 1899,
        ])
            ->assertUnprocessable()
            ->assertJsonValidationErrors(['occurred_year']);
    }

    public function test_invalid_date_format_is_rejected(): void
    {
        $this->createProfile();
        $this->authenticateAs();

        $this->postJson('/api/v1/patient-medical-history-events', [
            'event_type' => 'surgery',
            'description' => 'Surgery',
            'occurred_on' => '15/05/2020',
        ])
            ->assertUnprocessable()
            ->assertJsonValidationErrors(['occurred_on']);
    }

    public function test_description_cannot_exceed_5000_characters(): void
    {
        $this->createProfile();
        $this->authenticateAs();

        $this->postJson('/api/v1/patient-medical-history-events', [
            'event_type' => 'surgery',
            'description' => str_repeat('A', 5001),
            'occurred_year' => 2020,
        ])
            ->assertUnprocessable()
            ->assertJsonValidationErrors(['description']);
    }

    public function test_patient_cannot_update_another_patients_event(): void
    {
        $firstProfile = $this->createProfile();

        $event = $firstProfile->medicalHistoryEvents()->create(
            $this->validPayload()
        );

        $secondUserId = '22222222-2222-4222-8222-222222222222';
        $this->createProfile($secondUserId);

        $this->authenticateAs($secondUserId);

        $this->patchJson(
            "/api/v1/patient-medical-history-events/{$event->id}",
            ['description' => 'Unauthorized update']
        )
            ->assertNotFound()
            ->assertJsonPath(
                'message',
                'Medical history event not found.'
            );

        $this->assertDatabaseHas('patient_medical_history_events', [
            'id' => $event->id,
            'description' => 'Appendix surgery',
        ]);
    }

    public function test_patient_cannot_delete_another_patients_event(): void
    {
        $firstProfile = $this->createProfile();

        $event = $firstProfile->medicalHistoryEvents()->create(
            $this->validPayload()
        );

        $secondUserId = '22222222-2222-4222-8222-222222222222';
        $this->createProfile($secondUserId);

        $this->authenticateAs($secondUserId);

        $this->deleteJson(
            "/api/v1/patient-medical-history-events/{$event->id}"
        )
            ->assertNotFound()
            ->assertJsonPath(
                'message',
                'Medical history event not found.'
            );

        $this->assertDatabaseHas('patient_medical_history_events', [
            'id' => $event->id,
        ]);
    }

    public function test_patient_without_profile_cannot_create_event(): void
    {
        $this->authenticateAs();

        $this->postJson('/api/v1/patient-medical-history-events', [
            'event_type' => 'surgery',
            'description' => 'Surgery',
            'occurred_year' => 2020,
        ])
            ->assertNotFound()
            ->assertJsonPath('message', 'Patient profile not found.');
    }

    public function test_request_without_token_is_rejected(): void
    {
        $this->getJson('/api/v1/patient-medical-history-events')
            ->assertUnauthorized()
            ->assertJsonPath('message', 'Unauthenticated.');
    }

    public function test_invalid_token_is_rejected(): void
    {
        $verifier = Mockery::mock(JwtVerifier::class);

        $verifier->shouldReceive('verify')
            ->once()
            ->with('invalid-token')
            ->andThrow(new UnexpectedValueException('Invalid token.'));

        $this->app->instance(JwtVerifier::class, $verifier);

        $this->withToken('invalid-token')
            ->getJson('/api/v1/patient-medical-history-events')
            ->assertUnauthorized()
            ->assertJsonPath(
                'message',
                'Invalid or expired token.'
            );
    }

    // Edge case: Ensure that a date that is today in Cairo timezone but after midnight UTC is accepted.
    public function test_today_in_cairo_is_accepted_after_midnight(): void
    {
        $this->travelTo(\Carbon\Carbon::parse('2026-06-01 22:30:00', 'UTC'));
        $this->createProfile();
        $this->authenticateAs();

        $this->postJson('/api/v1/patient-medical-history-events', [
            ...$this->validPayload(),
            'occurred_on' => '2026-06-02',
        ])->assertCreated();
    }
}
