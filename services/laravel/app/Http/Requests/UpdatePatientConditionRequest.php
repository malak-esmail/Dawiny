<?php

namespace App\Http\Requests;

use Illuminate\Foundation\Http\FormRequest;

class UpdatePatientConditionRequest extends FormRequest
{
    public function authorize(): bool
    {
        return true;
    }

    public function rules(): array
    {
        return [
            'condition_code' => [
                'sometimes',
                'nullable',
                'string',
                'max:50',
            ],

            'condition_name' => [
                'sometimes',
                'required',
                'string',
                'max:150',
            ],

            'details' => [
                'sometimes',
                'nullable',
                'string',
            ],
        ];
    }
}
