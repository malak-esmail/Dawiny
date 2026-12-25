<?php

namespace App\Http\Requests;

use Illuminate\Foundation\Http\FormRequest;
use Illuminate\Validation\Rule;

class UpdatePatientMedicalHistoryEventRequest extends FormRequest
{
    public function authorize(): bool
    {
        return true;
    }


    public function rules(): array
    {
        return [
            'event_type' => [
                'sometimes',
                'required',
                Rule::in(['surgery', 'hospitalization', 'treatment']),
            ],

            'description' => ['sometimes', 'required', 'string'],
            'occurred_on' => [
                'sometimes',
                'nullable',
                'date_format:Y-m-d',
                'before_or_equal:today',
                Rule::prohibitedIf(
                    fn () => $this->filled('occurred_year')
                ),
            ],

            'occurred_year' => [
                'sometimes',
                'nullable',
                'integer',
                'between:1900,' . now()->year,
                Rule::prohibitedIf(
                    fn () => $this->filled('occurred_on')
                ),
            ],
         'notes' => ['sometimes', 'nullable', 'string'],
        ];
    }

}
