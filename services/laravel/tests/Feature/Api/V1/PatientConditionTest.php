<?php

namespace Tests\Feature\Api\V1;

use App\Models\PatientProfile;
use App\Services\Auth\JwtVerifier;
use Illuminate\Foundation\Testing\RefreshDatabase;
use Mockery;
use Tests\TestCase;
use UnexpectedValueException;

class PatientConditionTest extends TestCase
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

    public function test_patient_can_create_condition(): void
    {
        $this->createProfile();
        $this->authenticateAs();

        $this->postJson('/api/v1/patient-conditions', [
            'condition_name' => 'Hypertension',
            'condition_code' => 'HTN',
            'details' => 'Blood pressure condition.',
        ])
            ->assertCreated()
            ->assertJsonPath('success', true)
            ->assertJsonPath(
                'message',
                'Condition created successfully.'
            )
            ->assertJsonPath('data.condition_name', 'Hypertension');

        $this->assertDatabaseHas('patient_conditions', [
            'condition_name' => 'Hypertension',
            'condition_code' => 'HTN',
        ]);
    }

    public function test_patient_can_view_own_conditions(): void
    {
        $profile = $this->createProfile();

        $profile->conditions()->create([
            'condition_name' => 'Asthma',
        ]);

        $this->authenticateAs();

        $this->getJson('/api/v1/patient-conditions')
            ->assertOk()
            ->assertJsonPath('success', true)
            ->assertJsonCount(1, 'data')
            ->assertJsonPath('data.0.condition_name', 'Asthma');
    }

    public function test_patient_can_update_own_condition(): void
    {
        $profile = $this->createProfile();

        $condition = $profile->conditions()->create([
            'condition_name' => 'Asthma',
        ]);

        $this->authenticateAs();

        $this->patchJson(
            "/api/v1/patient-conditions/{$condition->id}",
            [
                'condition_name' => 'Chronic Asthma',
                'details' => 'Updated details.',
            ]
        )
            ->assertOk()
            ->assertJsonPath('success', true)
            ->assertJsonPath(
                'message',
                'Condition updated successfully.'
            )
            ->assertJsonPath('data.condition_name', 'Chronic Asthma');

        $this->assertDatabaseHas('patient_conditions', [
            'id' => $condition->id,
            'condition_name' => 'Chronic Asthma',
        ]);
    }

    public function test_patient_can_delete_own_condition(): void
    {
        $profile = $this->createProfile();

        $condition = $profile->conditions()->create([
            'condition_name' => 'Asthma',
        ]);

        $this->authenticateAs();

        $this->deleteJson(
            "/api/v1/patient-conditions/{$condition->id}"
        )
            ->assertOk()
            ->assertJsonPath('success', true)
            ->assertJsonPath(
                'message',
                'Condition deleted successfully.'
            );

        $this->assertDatabaseMissing('patient_conditions', [
            'id' => $condition->id,
        ]);
    }

    public function test_patient_cannot_create_duplicate_condition(): void
    {
        $profile = $this->createProfile();

        $profile->conditions()->create([
            'condition_name' => 'Hypertension',
        ]);

        $this->authenticateAs();

        $this->postJson('/api/v1/patient-conditions', [
            'condition_name' => 'Hypertension',
        ])
            ->assertUnprocessable()
            ->assertJsonValidationErrors(['condition_name']);

        $this->assertDatabaseCount('patient_conditions', 1);
    }

    public function test_different_patients_can_have_same_condition(): void
    {
        $this->createProfile();

        $secondUserId = '22222222-2222-4222-8222-222222222222';
        $this->createProfile($secondUserId);

        $this->authenticateAs();

        $this->postJson('/api/v1/patient-conditions', [
            'condition_name' => 'Hypertension',
        ])->assertCreated();

        $this->authenticateAs($secondUserId);

        $this->postJson('/api/v1/patient-conditions', [
            'condition_name' => 'Hypertension',
        ])->assertCreated();

        $this->assertDatabaseCount('patient_conditions', 2);
    }

    public function test_patient_cannot_update_another_patients_condition(): void
    {
        $firstProfile = $this->createProfile();

        $condition = $firstProfile->conditions()->create([
            'condition_name' => 'Asthma',
        ]);

        $secondUserId = '22222222-2222-4222-8222-222222222222';
        $this->createProfile($secondUserId);

        $this->authenticateAs($secondUserId);

        $this->patchJson(
            "/api/v1/patient-conditions/{$condition->id}",
            ['condition_name' => 'Updated Asthma']
        )
            ->assertNotFound()
            ->assertJsonPath('message', 'Condition not found.');

        $this->assertDatabaseHas('patient_conditions', [
            'id' => $condition->id,
            'condition_name' => 'Asthma',
        ]);
    }

    public function test_patient_cannot_delete_another_patients_condition(): void
    {
        $firstProfile = $this->createProfile();

        $condition = $firstProfile->conditions()->create([
            'condition_name' => 'Asthma',
        ]);

        $secondUserId = '22222222-2222-4222-8222-222222222222';
        $this->createProfile($secondUserId);

        $this->authenticateAs($secondUserId);

        $this->deleteJson(
            "/api/v1/patient-conditions/{$condition->id}"
        )
            ->assertNotFound()
            ->assertJsonPath('message', 'Condition not found.');

        $this->assertDatabaseHas('patient_conditions', [
            'id' => $condition->id,
        ]);
    }

    public function test_condition_name_is_required(): void
    {
        $this->createProfile();
        $this->authenticateAs();

        $this->postJson('/api/v1/patient-conditions', [
            'details' => 'Some details.',
        ])
            ->assertUnprocessable()
            ->assertJsonValidationErrors(['condition_name']);
    }

    public function test_condition_name_cannot_exceed_150_characters(): void
    {
        $this->createProfile();
        $this->authenticateAs();

        $this->postJson('/api/v1/patient-conditions', [
            'condition_name' => str_repeat('A', 151),
        ])
            ->assertUnprocessable()
            ->assertJsonValidationErrors(['condition_name']);
    }

    public function test_condition_code_cannot_exceed_50_characters(): void
    {
        $this->createProfile();
        $this->authenticateAs();

        $this->postJson('/api/v1/patient-conditions', [
            'condition_name' => 'Asthma',
            'condition_code' => str_repeat('A', 51),
        ])
            ->assertUnprocessable()
            ->assertJsonValidationErrors(['condition_code']);
    }

    public function test_details_cannot_exceed_5000_characters(): void
    {
        $this->createProfile();
        $this->authenticateAs();

        $this->postJson('/api/v1/patient-conditions', [
            'condition_name' => 'Asthma',
            'details' => str_repeat('A', 5001),
        ])
            ->assertUnprocessable()
            ->assertJsonValidationErrors(['details']);
    }

    public function test_patient_without_profile_cannot_create_condition(): void
    {
        $this->authenticateAs();

        $this->postJson('/api/v1/patient-conditions', [
            'condition_name' => 'Asthma',
        ])
            ->assertNotFound()
            ->assertJsonPath('message', 'Patient profile not found.');
    }

    public function test_request_without_token_is_rejected(): void
    {
        $this->getJson('/api/v1/patient-conditions')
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
            ->getJson('/api/v1/patient-conditions')
            ->assertUnauthorized()
            ->assertJsonPath(
                'message',
                'Invalid or expired token.'
            );
    }
}
