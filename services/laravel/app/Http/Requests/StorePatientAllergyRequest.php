<?php

namespace App\Http\Requests;

use App\Models\PatientProfile;
use Illuminate\Foundation\Http\FormRequest;
use Illuminate\Validation\Rule;

class StorePatientAllergyRequest extends FormRequest
{
    public function authorize(): bool
    {
        return true;
    }

    public function rules(): array
    {
        $userId = $this->attributes->get('identity_user_id');
        $profileId = PatientProfile::where('user_id', $userId)->value('id');

        return [
            'allergen_type' => [
                'required',
                Rule::in(['medication', 'food', 'other']),
            ],

            'allergen_name' => [
                'required',
                'string',
                'max:200',
                Rule::unique('patient_allergies', 'allergen_name')
                    ->where('patient_profile_id', $profileId)
                    ->where('allergen_type', $this->input('allergen_type')),
            ],

            'reaction_details' => [
                'sometimes',
                'nullable',
                'string',
                'max:5000',
            ],

            'severity' => [
                'sometimes',
                'nullable',
                Rule::in(['mild', 'moderate', 'severe']),
            ],
        ];
    }
}
