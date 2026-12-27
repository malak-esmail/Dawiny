<?php

namespace App\Http\Requests;

use Illuminate\Foundation\Http\FormRequest;
use Illuminate\Validation\Rule;

class StorePatientMedicalHistoryEventRequest extends FormRequest
{
    public function authorize(): bool
    {
        return true;
    }

    public function rules(): array
    {
        return [
            'event_type' => [
                'required',
                Rule::in(['surgery', 'hospitalization', 'treatment']),
            ],

            'description' => [
                'required',
                'string',
                'max:5000',
            ],

            'occurred_on' => [
                'required_without:occurred_year',
                'nullable',
                'date_format:Y-m-d',
              'before_or_equal:' . now('Africa/Cairo')->toDateString(),
                Rule::prohibitedIf(fn () => $this->filled('occurred_year')),
            ],

            'occurred_year' => [
                'required_without:occurred_on',
                'nullable',
                'integer',
                'between:1900,' . now('Africa/Cairo')->year,
                Rule::prohibitedIf(fn () => $this->filled('occurred_on')),
            ],

            'notes' => [
                'sometimes',
                'nullable',
                'string',
                'max:5000',
            ],
        ];
    }
}
