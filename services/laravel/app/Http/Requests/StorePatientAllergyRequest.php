<?php

namespace App\Http\Requests;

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
        return [
            'allergen_type' => [
                'required',
                Rule::in(['medication', 'food', 'other']),
            ],

            'allergen_name' => [
                'required',
                'string',
                'max:200',
            ],

            'reaction_details' => [
                'sometimes',
                'nullable',
                'string',
            ],

            'severity' => [
                'sometimes',
                'nullable',
                Rule::in(['mild', 'moderate', 'severe']),
            ],
        ];
    }
}
