<?php

namespace Tests\Feature\Api\V1;

use App\Models\PatientProfile;
use App\Services\Auth\JwtVerifier;
use Illuminate\Foundation\Testing\RefreshDatabase;
use Mockery;
use Tests\TestCase;
use UnexpectedValueException;

class PatientAllergyTest extends TestCase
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

    public function test_patient_can_create_allergy(): void
    {
        $profile = $this->createProfile();
        $this->authenticateAs();

        $this->postJson('/api/v1/patient-allergies', [
            'allergen_type' => 'food',
            'allergen_name' => 'Peanuts',
            'reaction_details' => 'Skin rash',
            'severity' => 'moderate',
        ])
            ->assertCreated()
            ->assertJsonPath('success', true)
            ->assertJsonPath('message', 'Allergy created successfully.')
            ->assertJsonPath('data.allergen_name', 'Peanuts');

        $this->assertDatabaseHas('patient_allergies', [
            'patient_profile_id' => $profile->id,
            'allergen_type' => 'food',
            'allergen_name' => 'Peanuts',
            'severity' => 'moderate',
        ]);
    }

    public function test_patient_can_view_own_allergies(): void
    {
        $profile = $this->createProfile();

        $profile->allergies()->create([
            'allergen_type' => 'food',
            'allergen_name' => 'Milk',
        ]);

        $this->authenticateAs();

        $this->getJson('/api/v1/patient-allergies')
            ->assertOk()
            ->assertJsonPath('success', true)
            ->assertJsonCount(1, 'data')
            ->assertJsonPath('data.0.allergen_name', 'Milk');
    }

    public function test_patient_can_update_own_allergy(): void
    {
        $profile = $this->createProfile();

        $allergy = $profile->allergies()->create([
            'allergen_type' => 'food',
            'allergen_name' => 'Milk',
            'severity' => 'mild',
        ]);

        $this->authenticateAs();

        $this->patchJson(
            "/api/v1/patient-allergies/{$allergy->id}",
            [
                'allergen_name' => 'Cow Milk',
                'severity' => 'severe',
            ]
        )
            ->assertOk()
            ->assertJsonPath('success', true)
            ->assertJsonPath('data.allergen_name', 'Cow Milk')
            ->assertJsonPath('data.severity', 'severe');

        $this->assertDatabaseHas('patient_allergies', [
            'id' => $allergy->id,
            'allergen_name' => 'Cow Milk',
            'severity' => 'severe',
        ]);
    }

    public function test_patient_can_delete_own_allergy(): void
    {
        $profile = $this->createProfile();

        $allergy = $profile->allergies()->create([
            'allergen_type' => 'food',
            'allergen_name' => 'Milk',
        ]);

        $this->authenticateAs();

        $this->deleteJson(
            "/api/v1/patient-allergies/{$allergy->id}"
        )
            ->assertOk()
            ->assertJsonPath('success', true)
            ->assertJsonPath('message', 'Allergy deleted successfully.');

        $this->assertDatabaseMissing('patient_allergies', [
            'id' => $allergy->id,
        ]);
    }

    public function test_patient_cannot_create_duplicate_allergy(): void
    {
        $profile = $this->createProfile();

        $profile->allergies()->create([
            'allergen_type' => 'food',
            'allergen_name' => 'Peanuts',
        ]);

        $this->authenticateAs();

        $this->postJson('/api/v1/patient-allergies', [
            'allergen_type' => 'food',
            'allergen_name' => 'Peanuts',
        ])
            ->assertUnprocessable()
            ->assertJsonValidationErrors(['allergen_name']);

        $this->assertDatabaseCount('patient_allergies', 1);
    }

    public function test_same_name_with_different_type_is_allowed(): void
    {
        $profile = $this->createProfile();

        $profile->allergies()->create([
            'allergen_type' => 'food',
            'allergen_name' => 'Penicillin',
        ]);

        $this->authenticateAs();

        $this->postJson('/api/v1/patient-allergies', [
            'allergen_type' => 'medication',
            'allergen_name' => 'Penicillin',
        ])->assertCreated();

        $this->assertDatabaseCount('patient_allergies', 2);
    }

    public function test_different_patients_can_have_same_allergy(): void
    {
        $this->createProfile();

        $secondUserId = '22222222-2222-4222-8222-222222222222';
        $this->createProfile($secondUserId);

        $this->authenticateAs();

        $this->postJson('/api/v1/patient-allergies', [
            'allergen_type' => 'food',
            'allergen_name' => 'Peanuts',
        ])->assertCreated();

        $this->authenticateAs($secondUserId);

        $this->postJson('/api/v1/patient-allergies', [
            'allergen_type' => 'food',
            'allergen_name' => 'Peanuts',
        ])->assertCreated();

        $this->assertDatabaseCount('patient_allergies', 2);
    }

    public function test_patient_cannot_update_another_patients_allergy(): void
    {
        $firstProfile = $this->createProfile();

        $allergy = $firstProfile->allergies()->create([
            'allergen_type' => 'food',
            'allergen_name' => 'Peanuts',
        ]);

        $secondUserId = '22222222-2222-4222-8222-222222222222';
        $this->createProfile($secondUserId);

        $this->authenticateAs($secondUserId);

        $this->patchJson(
            "/api/v1/patient-allergies/{$allergy->id}",
            ['allergen_name' => 'Milk']
        )
            ->assertNotFound()
            ->assertJsonPath('message', 'Allergy not found.');

        $this->assertDatabaseHas('patient_allergies', [
            'id' => $allergy->id,
            'allergen_name' => 'Peanuts',
        ]);
    }

    public function test_patient_cannot_delete_another_patients_allergy(): void
    {
        $firstProfile = $this->createProfile();

        $allergy = $firstProfile->allergies()->create([
            'allergen_type' => 'food',
            'allergen_name' => 'Peanuts',
        ]);

        $secondUserId = '22222222-2222-4222-8222-222222222222';
        $this->createProfile($secondUserId);

        $this->authenticateAs($secondUserId);

        $this->deleteJson(
            "/api/v1/patient-allergies/{$allergy->id}"
        )
            ->assertNotFound()
            ->assertJsonPath('message', 'Allergy not found.');

        $this->assertDatabaseHas('patient_allergies', [
            'id' => $allergy->id,
        ]);
    }

    public function test_invalid_allergen_type_is_rejected(): void
    {
        $this->createProfile();
        $this->authenticateAs();

        $this->postJson('/api/v1/patient-allergies', [
            'allergen_type' => 'chemical',
            'allergen_name' => 'Test',
        ])
            ->assertUnprocessable()
            ->assertJsonValidationErrors(['allergen_type']);
    }

    public function test_invalid_severity_is_rejected(): void
    {
        $this->createProfile();
        $this->authenticateAs();

        $this->postJson('/api/v1/patient-allergies', [
            'allergen_type' => 'food',
            'allergen_name' => 'Peanuts',
            'severity' => 'critical',
        ])
            ->assertUnprocessable()
            ->assertJsonValidationErrors(['severity']);
    }

    public function test_allergen_name_is_required(): void
    {
        $this->createProfile();
        $this->authenticateAs();

        $this->postJson('/api/v1/patient-allergies', [
            'allergen_type' => 'food',
        ])
            ->assertUnprocessable()
            ->assertJsonValidationErrors(['allergen_name']);
    }

    public function test_allergen_name_cannot_exceed_200_characters(): void
    {
        $this->createProfile();
        $this->authenticateAs();

        $this->postJson('/api/v1/patient-allergies', [
            'allergen_type' => 'food',
            'allergen_name' => str_repeat('A', 201),
        ])
            ->assertUnprocessable()
            ->assertJsonValidationErrors(['allergen_name']);
    }

    public function test_patient_without_profile_cannot_create_allergy(): void
    {
        $this->authenticateAs();

        $this->postJson('/api/v1/patient-allergies', [
            'allergen_type' => 'food',
            'allergen_name' => 'Peanuts',
        ])
            ->assertNotFound()
            ->assertJsonPath('message', 'Patient profile not found.');
    }

    public function test_request_without_token_is_rejected(): void
    {
        $this->getJson('/api/v1/patient-allergies')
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
            ->getJson('/api/v1/patient-allergies')
            ->assertUnauthorized()
            ->assertJsonPath(
                'message',
                'Invalid or expired token.'
            );
    }

    public function test_changing_only_type_to_a_duplicate_is_rejected(): void
    {
        $profile = $this->createProfile();
        $profile->allergies()->create(['allergen_type' => 'food', 'allergen_name' => 'Milk']);
        $other = $profile->allergies()->create(['allergen_type' => 'other', 'allergen_name' => 'Milk']);
        $this->authenticateAs();

        $this->patchJson("/api/v1/patient-allergies/{$other->id}", ['allergen_type' => 'food'])
            ->assertUnprocessable()
            ->assertJsonValidationErrors(['allergen_type']);
    }

    public function test_non_uuid_id_returns_not_found(): void
    {
        $this->deleteJson('/api/v1/patient-allergies/abc')
            ->assertNotFound()
            ->assertJsonPath('success', false);
    }
}
