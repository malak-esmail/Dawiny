<?php

namespace Tests\Feature\Api\V1;

use App\Models\PatientProfile;
use App\Services\Auth\JwtVerifier;
use Illuminate\Foundation\Testing\RefreshDatabase;
use Mockery;
use Tests\TestCase;
use UnexpectedValueException;

class PatientProfileTest extends TestCase
{
    use RefreshDatabase;

    private string $userId = '11111111-1111-4111-8111-111111111111';

    /**
     * Authenticate a request using a mocked Identity JWT.
     */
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

    public function test_patient_can_create_profile_successfully(): void
    {
        $this->authenticateAs();

        $response = $this->postJson('/api/v1/patient-profile', [
            'date_of_birth' => '2000-05-15',
            'gender' => 'female',
            'height_cm' => 165,
            'weight_kg' => 60,
            'conditions_disclosure' => 'none',
            'allergies_disclosure' => 'not_sure',
            'medical_notes' => 'Test medical notes',
        ]);

        $response
            ->assertStatus(201)
            ->assertJsonPath('success', true)
            ->assertJsonPath(
                'message',
                'Patient profile created successfully.'
            )
            ->assertJsonPath('data.user_id', $this->userId);

        $this->assertDatabaseHas('patient_profiles', [
            'user_id' => $this->userId,
            'gender' => 'female',
            'conditions_disclosure' => 'none',
            'allergies_disclosure' => 'not_sure',
        ]);
    }

    public function test_patient_can_view_existing_profile(): void
    {
        PatientProfile::forceCreate([
            'user_id' => $this->userId,
            'date_of_birth' => '2000-05-15',
            'gender' => 'female',
        ]);
        $this->authenticateAs();

        $this->getJson('/api/v1/patient-profile')
            ->assertOk()
            ->assertJsonPath('success', true)
            ->assertJsonPath('data.user_id', $this->userId);
    }

    public function test_patient_can_update_existing_profile(): void
    {
        PatientProfile::forceCreate([
            'user_id' => $this->userId,
            'gender' => 'female',
        ]);

        $this->authenticateAs();

        $response = $this->patchJson('/api/v1/patient-profile', [
            'height_cm' => 170,
            'weight_kg' => 65,
            'conditions_disclosure' => 'not_sure',
        ]);

        $response
            ->assertOk()
            ->assertJsonPath('success', true)
            ->assertJsonPath(
                'message',
                'Patient profile updated successfully.'
            );

        $this->assertDatabaseHas('patient_profiles', [
            'user_id' => $this->userId,
            'height_cm' => 170,
            'weight_kg' => 65,
            'conditions_disclosure' => 'not_sure',
        ]);
    }

    public function test_patient_cannot_create_duplicate_profile(): void
    {
        PatientProfile::forceCreate([
            'user_id' => $this->userId,
        ]);

        $this->authenticateAs();

        $this->postJson('/api/v1/patient-profile', [
            'gender' => 'male',
        ])
            ->assertStatus(409)
            ->assertJsonPath('success', false)
            ->assertJsonPath(
                'message',
                'Patient profile already exists.'
            );
    }

    public function test_patient_cannot_view_non_existing_profile(): void
    {
        $this->authenticateAs();

        $this->getJson('/api/v1/patient-profile')
            ->assertNotFound()
            ->assertJsonPath('success', false)
            ->assertJsonPath(
                'message',
                'Patient profile not found.'
            );
    }

    public function test_patient_cannot_update_non_existing_profile(): void
    {
        $this->authenticateAs();

        $this->patchJson('/api/v1/patient-profile', [
            'gender' => 'male',
        ])->assertNotFound();
    }

    public function test_future_date_of_birth_is_rejected(): void
    {
        $this->authenticateAs();

        $response = $this->postJson('/api/v1/patient-profile', [
            'date_of_birth' => now()->addDay()->toDateString(),
        ]);

        $response
            ->assertUnprocessable()
            ->assertJsonValidationErrors(['date_of_birth']);

        $this->assertDatabaseCount('patient_profiles', 0);
    }

    public function test_invalid_gender_is_rejected(): void
    {
        $this->authenticateAs();

        $this->postJson('/api/v1/patient-profile', [
            'gender' => 'invalid_gender',
        ])
            ->assertUnprocessable()
            ->assertJsonValidationErrors(['gender']);
    }

    public function test_user_cannot_spoof_another_identity_user_id(): void
    {
        $this->authenticateAs();

        $fakeUserId = '22222222-2222-4222-8222-222222222222';

        $this->postJson('/api/v1/patient-profile', [
            'user_id' => $fakeUserId,
            'gender' => 'female',
        ])->assertCreated();

        $this->assertDatabaseHas('patient_profiles', [
            'user_id' => $this->userId,
        ]);

        $this->assertDatabaseMissing('patient_profiles', [
            'user_id' => $fakeUserId,
        ]);
    }

    public function test_request_without_token_is_rejected(): void
    {
        $this->getJson('/api/v1/patient-profile')
            ->assertUnauthorized()
            ->assertJsonPath('success', false)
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
            ->getJson('/api/v1/patient-profile')
            ->assertUnauthorized()
            ->assertJsonPath('success', false)
            ->assertJsonPath(
                'message',
                'Invalid or expired token.'
            );
    }
}
