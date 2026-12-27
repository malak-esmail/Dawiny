<?php

namespace App\Http\Requests;

use Illuminate\Foundation\Http\FormRequest;
use Illuminate\Validation\Rule;

class UpdatePatientProfileRequest extends FormRequest
{
    public function authorize(): bool
    {
        return true;
    }

    public function rules(): array
    {
        return [
            'date_of_birth' => [
                'sometimes',
                'nullable',
                'date',
                'before_or_equal:today',
            ],

            'gender' => [
                'sometimes',
                'nullable',
                Rule::in([
                    'female',
                    'male',
                    'prefer_not_to_say',
                ]),
            ],

            'height_cm' => [
                'sometimes',
                'nullable',
                'numeric',
                'gt:0',
                'max:999.99',
            ],

            'weight_kg' => [
                'sometimes',
                'nullable',
                'numeric',
                'gt:0',
                'max:9999.99',
            ],

            'conditions_disclosure' => [
                'sometimes',
                Rule::in([
                    'unknown',
                    'none',
                    'has_conditions',
                    'not_sure',
                ]),
            ],

            'allergies_disclosure' => [
                'sometimes',
                Rule::in([
                    'unknown',
                    'none',
                    'has_allergies',
                    'not_sure',
                ]),
            ],

            'medical_notes' => [
                'sometimes',
                'nullable',
                'string',
            ],
        ];
    }
}
