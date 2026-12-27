<?php

namespace App\Http\Requests;

use App\Models\PatientProfile;
use Illuminate\Foundation\Http\FormRequest;
use Illuminate\Validation\Rule;
use Illuminate\Support\Facades\DB;

class UpdatePatientAllergyRequest extends FormRequest
{
    public function authorize(): bool
    {
        return true;
    }

    public function rules(): array
    {
        $userId = $this->attributes->get('identity_user_id');
        $profileId = PatientProfile::where('user_id', $userId)->value('id');
        $allergyId = $this->route('id');

        $existingAllergy = DB::table('patient_allergies')->where('id', $allergyId)->where('patient_profile_id', $profileId)->first();

        $allergenType = $this->input(
            'allergen_type',
            $existingAllergy?->allergen_type
        );

        return [
            'allergen_type' => [
                'sometimes',
                'required',
                Rule::in(['medication', 'food', 'other']),
            ],

            'allergen_name' => [
                'sometimes',
                'required',
                'string',
                'max:200',
                Rule::unique('patient_allergies', 'allergen_name')
                    ->where('patient_profile_id', $profileId)
                    ->where('allergen_type', $allergenType)
                    ->ignore($allergyId),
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

    public function after(): array
    {
        return [
            function ($validator) {
                // The unique rule on allergen_name is skipped when only the type changes.
                if ($validator->errors()->isNotEmpty()
                    || ! $this->exists('allergen_type')
                    || $this->exists('allergen_name')) {
                    return;
                }

                $userId = $this->attributes->get('identity_user_id');
                $allergies = PatientProfile::where('user_id', $userId)->first()?->allergies();
                $current = $allergies?->find($this->route('id'));

                if (! $current) {
                    return;
                }

                $duplicate = PatientProfile::where('user_id', $userId)->first()
                    ->allergies()
                    ->where('allergen_type', $this->input('allergen_type'))
                    ->where('allergen_name', $current->allergen_name)
                    ->whereKeyNot($current->id)
                    ->exists();

                if ($duplicate) {
                    $validator->errors()->add('allergen_type', 'This allergy already exists.');
                }
            },
        ];
    }
}
