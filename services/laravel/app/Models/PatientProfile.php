<?php

namespace App\Models;

use Illuminate\Database\Eloquent\Concerns\HasUuids;
use Illuminate\Database\Eloquent\Model;
use Illuminate\Database\Eloquent\Relations\HasMany;

class PatientProfile extends Model
{
    use HasUuids;

    protected $table = 'patient_profiles';

    protected $fillable = [
        'date_of_birth',
        'gender',
        'height_cm',
        'weight_kg',
        'conditions_disclosure',
        'allergies_disclosure',
        'medical_notes',
    ];

    protected function casts(): array
    {
        return [
            'date_of_birth' => 'date',
            'height_cm' => 'decimal:2',
            'weight_kg' => 'decimal:2',
        ];
    }

    public function conditions(): HasMany
    {
        return $this->hasMany(PatientCondition::class);
    }

    public function allergies(): HasMany
    {
        return $this->hasMany(PatientAllergy::class);
    }

    public function medicalHistoryEvents(): HasMany
    {
        return $this->hasMany(PatientMedicalHistoryEvent::class);
    }
}
